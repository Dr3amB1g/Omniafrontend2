using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using OMNIA.Models;

namespace OMNIA.Services
{
    /// <summary>
    /// Core service for communicating with Supabase backend
    /// </summary>
    public class SupabaseService : IDisposable
    {
        private readonly HttpClient _httpClient;
        private AuthSession? _currentSession;
        private UserProfile? _currentProfile;
        private int? _currentSessionId;
        private DateTime? _sessionStartTime;
        private bool _isDisposed;

        public event EventHandler<AuthSession?>? SessionChanged;
        public event EventHandler<UserProfile?>? ProfileChanged;

        public bool IsAuthenticated => _currentSession != null && !_currentSession.IsExpired;
        public AuthSession? CurrentSession => _currentSession;
        public UserProfile? CurrentProfile => _currentProfile;
        public AuthUser? CurrentUser => _currentSession?.User;

        // Constants for timeouts
        private const int HttpTimeoutSeconds = 30;
        private const int OAuthTimeoutMinutes = 5;
        private const int OAuthRedirectTimeoutSeconds = 30;

        public SupabaseService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(HttpTimeoutSeconds);
            _httpClient.DefaultRequestHeaders.Add("apikey", SupabaseConfig.AnonKey);
            LoadSessionFromStorage();
        }

        #region Authentication

        /// <summary>
        /// Sign up a new user with email and password
        /// </summary>
        public async Task<AuthResponse> SignUpAsync(string email, string password)
        {
            try
            {
                var content = new StringContent(
                    JsonConvert.SerializeObject(new { email, password }),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.PostAsync(
                    $"{SupabaseConfig.AuthUrl}/signup",
                    content);

                var json = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var session = JsonConvert.DeserializeObject<AuthSession>(json);
                    if (session?.AccessToken != null)
                    {
                        await SetSessionAsync(session);
                        return new AuthResponse { Success = true, Session = session, User = session.User };
                    }
                    // Email confirmation required
                    return new AuthResponse
                    {
                        Success = true,
                        ErrorMessage = "Please check your email to confirm your account."
                    };
                }
                else
                {
                    var error = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
                    var message = error?.ContainsKey("msg") == true ? error["msg"]?.ToString() :
                                  error?.ContainsKey("error_description") == true ? error["error_description"]?.ToString() :
                                  "Sign up failed";
                    return new AuthResponse { Success = false, ErrorMessage = message };
                }
            }
            catch (Exception ex)
            {
                return new AuthResponse { Success = false, ErrorMessage = ex.Message };
            }
        }

        /// <summary>
        /// Sign in with email and password
        /// </summary>
        public async Task<AuthResponse> SignInAsync(string email, string password)
        {
            try
            {
                var content = new StringContent(
                    JsonConvert.SerializeObject(new { email, password }),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.PostAsync(
                    $"{SupabaseConfig.AuthUrl}/token?grant_type=password",
                    content);

                var json = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var session = JsonConvert.DeserializeObject<AuthSession>(json);
                    if (session != null)
                    {
                        await SetSessionAsync(session);
                        return new AuthResponse { Success = true, Session = session, User = session.User };
                    }
                    return new AuthResponse { Success = false, ErrorMessage = "Invalid response from server" };
                }
                else
                {
                    var error = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
                    var message = error?.ContainsKey("error_description") == true
                        ? error["error_description"]?.ToString()
                        : "Invalid email or password";
                    return new AuthResponse { Success = false, ErrorMessage = message };
                }
            }
            catch (Exception ex)
            {
                return new AuthResponse { Success = false, ErrorMessage = ex.Message };
            }
        }

        /// <summary>
        /// Sign out the current user
        /// </summary>
        public async Task SignOutAsync()
        {
            try
            {
                if (_currentSession != null)
                {
                    using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.AuthUrl}/logout");
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                    await _httpClient.SendAsync(request);
                }
            }
            catch { }
            finally
            {
                await SetSessionAsync(null);
            }
        }

        /// <summary>
        /// Send password reset email
        /// </summary>
        public async Task<AuthResponse> ResetPasswordAsync(string email)
        {
            try
            {
                var content = new StringContent(
                    JsonConvert.SerializeObject(new { email }),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.PostAsync(
                    $"{SupabaseConfig.AuthUrl}/recover",
                    content);

                if (response.IsSuccessStatusCode)
                {
                    return new AuthResponse
                    {
                        Success = true,
                        ErrorMessage = "Password reset email sent. Check your inbox."
                    };
                }
                return new AuthResponse { Success = false, ErrorMessage = "Failed to send reset email" };
            }
            catch (Exception ex)
            {
                return new AuthResponse { Success = false, ErrorMessage = ex.Message };
            }
        }

        /// <summary>
        /// Update user email address
        /// </summary>
        public async Task<AuthResponse> UpdateEmailAsync(string newEmail)
        {
            if (_currentSession?.AccessToken == null)
                return new AuthResponse { Success = false, ErrorMessage = "Not authenticated" };

            try
            {
                var content = new StringContent(
                    JsonConvert.SerializeObject(new { email = newEmail }),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Put, $"{SupabaseConfig.AuthUrl}/user");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                if (response.IsSuccessStatusCode)
                {
                    return new AuthResponse
                    {
                        Success = true,
                        ErrorMessage = "Email update initiated. Check your new email for confirmation."
                    };
                }

                var json = await response.Content.ReadAsStringAsync();
                var error = JsonConvert.DeserializeObject<dynamic>(json);
                return new AuthResponse
                {
                    Success = false,
                    ErrorMessage = error?.message ?? error?.error_description ?? "Failed to update email"
                };
            }
            catch (Exception ex)
            {
                return new AuthResponse { Success = false, ErrorMessage = ex.Message };
            }
        }

        /// <summary>
        /// Sign in with Google OAuth - opens browser for authentication
        /// </summary>
        public Task<AuthResponse> SignInWithGoogleAsync() => SignInWithOAuthAsync("google");

        /// <summary>
        /// Sign in with any OAuth provider (google, discord, github, etc.)
        /// </summary>
        public async Task<AuthResponse> SignInWithOAuthAsync(string provider)
        {
            try
            {
                // Use a fixed port for OAuth callback - must match Google Cloud Console authorized redirect URI
                const int port = 8642;
                var listener = new HttpListener();
                var redirectUri = $"http://localhost:{port}/callback";

                listener.Prefixes.Add($"http://localhost:{port}/");
                listener.Start();

                // Build the OAuth URL
                var authUrl = $"{SupabaseConfig.AuthUrl}/authorize?" +
                    $"provider={provider}&" +
                    $"redirect_to={Uri.EscapeDataString(redirectUri)}";

                // Open browser for Google authentication
                Process.Start(new ProcessStartInfo
                {
                    FileName = authUrl,
                    UseShellExecute = true
                });

                // Wait for the callback (with timeout)
                var contextTask = listener.GetContextAsync();
                var timeoutTask = Task.Delay(TimeSpan.FromMinutes(OAuthTimeoutMinutes));

                var completedTask = await Task.WhenAny(contextTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    listener.Stop();
                    return new AuthResponse { Success = false, ErrorMessage = "Google sign-in timed out" };
                }

                var context = await contextTask;
                var request = context.Request;
                var response = context.Response;

                // IMPORTANT: Extract all data from request BEFORE closing response/listener
                var rawUrl = request.RawUrl ?? "";
                var requestUrl = request.Url;
                var code = request.QueryString["code"];
                var error = request.QueryString["error"] ?? request.QueryString["error_description"];

                // Check if this is the initial callback (might have fragment) or the token POST
                var hasTokensInQuery = rawUrl.Contains("access_token=");
                System.Diagnostics.Debug.WriteLine($"OAuth: Initial request - rawUrl: {rawUrl}, hasTokens: {hasTokensInQuery}, code: {code}, error: {error}");

                // If no tokens yet, serve a page that extracts the hash fragment and redirects
                if (!hasTokensInQuery && string.IsNullOrEmpty(code) && string.IsNullOrEmpty(error))
                {
                    var extractorHtml = @"
                    <html>
                    <head>
                        <style>
                            body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
                                   display: flex; justify-content: center; align-items: center; height: 100vh;
                                   margin: 0; background: linear-gradient(135deg, #1a1a2e 0%, #16213e 100%); color: white; }
                            .container { text-align: center; }
                            h1 { color: #FF6B35; margin-bottom: 16px; }
                            p { color: #a0a0a0; }
                        </style>
                    </head>
                    <body>
                        <div class='container'>
                            <h1>Completing authentication...</h1>
                            <p>Please wait...</p>
                        </div>
                        <script>
                            // Extract hash fragment and redirect with it as query params
                            if (window.location.hash) {
                                var hash = window.location.hash.substring(1);
                                window.location.href = window.location.pathname + '?' + hash;
                            } else if (!window.location.search) {
                                document.querySelector('h1').textContent = 'Authentication Failed';
                                document.querySelector('p').textContent = 'No authentication data received. Please try again.';
                            }
                        </script>
                    </body>
                    </html>";

                    var extractorBuffer = System.Text.Encoding.UTF8.GetBytes(extractorHtml);
                    response.ContentLength64 = extractorBuffer.Length;
                    response.ContentType = "text/html";
                    await response.OutputStream.WriteAsync(extractorBuffer, 0, extractorBuffer.Length);
                    response.Close();

                    System.Diagnostics.Debug.WriteLine("OAuth: Waiting for second request with tokens...");

                    // Wait for the second request with tokens in query string (with timeout)
                    var secondContextTask = listener.GetContextAsync();
                    var secondTimeoutTask = Task.Delay(TimeSpan.FromSeconds(OAuthRedirectTimeoutSeconds));
                    var secondCompleted = await Task.WhenAny(secondContextTask, secondTimeoutTask);

                    if (secondCompleted == secondTimeoutTask)
                    {
                        listener.Stop();
                        return new AuthResponse { Success = false, ErrorMessage = "Authentication timed out - browser did not redirect" };
                    }

                    var secondContext = await secondContextTask;
                    var secondRequest = secondContext.Request;
                    var secondResponse = secondContext.Response;

                    // Extract data from second request
                    rawUrl = secondRequest.RawUrl ?? "";
                    requestUrl = secondRequest.Url;
                    code = secondRequest.QueryString["code"];
                    error = secondRequest.QueryString["error"] ?? secondRequest.QueryString["error_description"];
                    System.Diagnostics.Debug.WriteLine($"OAuth: Second request - rawUrl: {rawUrl}");

                    request = secondRequest;
                    response = secondResponse;
                }

                // Send success response to the browser
                var responseHtml = @"
                    <html>
                    <head>
                        <style>
                            body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
                                   display: flex; justify-content: center; align-items: center; height: 100vh;
                                   margin: 0; background: linear-gradient(135deg, #1a1a2e 0%, #16213e 100%); color: white; }
                            .container { text-align: center; }
                            h1 { color: #FF6B35; margin-bottom: 16px; }
                            p { color: #a0a0a0; }
                        </style>
                    </head>
                    <body>
                        <div class='container'>
                            <h1>Authentication Successful!</h1>
                            <p>You can close this window and return to OMNIA.</p>
                        </div>
                    </body>
                    </html>";

                var buffer = System.Text.Encoding.UTF8.GetBytes(responseHtml);
                response.ContentLength64 = buffer.Length;
                response.ContentType = "text/html";
                await response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                response.Close();
                listener.Stop();

                // Now process the extracted data (after listener is closed)

                // Check if we have the tokens in the URL (implicit flow)
                if (rawUrl.Contains("access_token=") || requestUrl?.Fragment?.Contains("access_token=") == true)
                {
                    // Extract the query string properly - use the Uri.Query property which correctly parses it
                    string queryString;
                    if (requestUrl?.Query?.Length > 1)
                    {
                        // Query property includes the '?' so trim it
                        queryString = requestUrl.Query.TrimStart('?');
                    }
                    else if (rawUrl.Contains("?"))
                    {
                        // Extract everything after the '?'
                        queryString = rawUrl.Substring(rawUrl.IndexOf('?') + 1);
                    }
                    else if (rawUrl.Contains("#"))
                    {
                        // Fragment case (shouldn't happen but handle it)
                        queryString = rawUrl.Substring(rawUrl.IndexOf('#') + 1);
                    }
                    else
                    {
                        queryString = "";
                    }

                    System.Diagnostics.Debug.WriteLine($"OAuth: Parsing query string: {queryString}");
                    var parameters = ParseQueryString(queryString);

                    if (parameters.TryGetValue("access_token", out var accessToken))
                    {
                        var session = new AuthSession
                        {
                            AccessToken = accessToken,
                            RefreshToken = parameters.GetValueOrDefault("refresh_token") ?? string.Empty,
                            ExpiresIn = int.TryParse(parameters.GetValueOrDefault("expires_in"), out var exp) ? exp : 3600,
                            TokenType = parameters.GetValueOrDefault("token_type", "bearer")
                        };

                        await SetSessionAsync(session);
                        await GetUserInfoAsync();

                        return new AuthResponse { Success = true, Session = _currentSession, User = _currentSession?.User };
                    }
                }

                // If we got a code, exchange it for tokens (authorization code flow)
                if (!string.IsNullOrEmpty(code))
                {
                    return await ExchangeCodeForSessionAsync(code, redirectUri);
                }

                // Check for error
                if (!string.IsNullOrEmpty(error))
                {
                    return new AuthResponse { Success = false, ErrorMessage = error };
                }

                return new AuthResponse { Success = false, ErrorMessage = "No authentication data received" };
            }
            catch (Exception ex)
            {
                return new AuthResponse { Success = false, ErrorMessage = $"Google sign-in failed: {ex.Message}" };
            }
        }

        private async Task<AuthResponse> ExchangeCodeForSessionAsync(string code, string redirectUri)
        {
            try
            {
                // Use form-encoded content for authorization_code grant
                var formContent = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("grant_type", "authorization_code"),
                    new KeyValuePair<string, string>("code", code),
                    new KeyValuePair<string, string>("redirect_uri", redirectUri)
                });

                var response = await _httpClient.PostAsync(
                    $"{SupabaseConfig.AuthUrl}/token",
                    formContent);

                var json = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var session = JsonConvert.DeserializeObject<AuthSession>(json);
                    if (session != null)
                    {
                        await SetSessionAsync(session);
                        return new AuthResponse { Success = true, Session = session, User = session.User };
                    }
                }

                // Log error for debugging
                System.Diagnostics.Debug.WriteLine($"Token exchange failed: {json}");
                return new AuthResponse { Success = false, ErrorMessage = $"Failed to exchange code: {json}" };
            }
            catch (Exception ex)
            {
                return new AuthResponse { Success = false, ErrorMessage = ex.Message };
            }
        }

        private async Task GetUserInfoAsync()
        {
            if (_currentSession?.AccessToken == null) return;

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"{SupabaseConfig.AuthUrl}/user");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var user = JsonConvert.DeserializeObject<AuthUser>(json);
                    if (user != null && _currentSession != null)
                    {
                        _currentSession.User = user;
                        SaveSessionToStorage();
                    }
                }
            }
            catch { }
        }

        private static int FindAvailablePort()
        {
            var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        private static Dictionary<string, string> ParseQueryString(string query)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(query)) return result;

            foreach (var part in query.Split('&'))
            {
                var keyValue = part.Split('=');
                if (keyValue.Length == 2)
                {
                    result[Uri.UnescapeDataString(keyValue[0])] = Uri.UnescapeDataString(keyValue[1]);
                }
            }
            return result;
        }

        /// <summary>
        /// Refresh the current session
        /// </summary>
        public async Task<bool> RefreshSessionAsync()
        {
            if (_currentSession?.RefreshToken == null)
            {
                LogToFile("RefreshSession: No refresh token available");
                return false;
            }

            LogToFile("RefreshSession: Attempting token refresh...");

            try
            {
                var content = new StringContent(
                    JsonConvert.SerializeObject(new { refresh_token = _currentSession.RefreshToken }),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.PostAsync(
                    $"{SupabaseConfig.AuthUrl}/token?grant_type=refresh_token",
                    content);

                var responseBody = await response.Content.ReadAsStringAsync();
                LogToFile($"RefreshSession: Status {(int)response.StatusCode} {response.StatusCode}");
                LogToFile($"RefreshSession: Response: {responseBody}");

                if (response.IsSuccessStatusCode)
                {
                    var session = JsonConvert.DeserializeObject<AuthSession>(responseBody);
                    if (session != null)
                    {
                        LogToFile("RefreshSession: Success - new token received");
                        await SetSessionAsync(session);
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                LogToFile($"RefreshSession: Exception - {ex.Message}");
            }

            LogToFile("RefreshSession: Failed - clearing session");
            await SetSessionAsync(null);
            return false;
        }

        /// <summary>
        /// Ensures the access token is valid, refreshing if expired
        /// </summary>
        private async Task<bool> EnsureValidTokenAsync()
        {
            if (_currentSession == null)
            {
                LogToFile("EnsureValidToken: No session");
                return false;
            }

            var expiresAtInfo = _currentSession.ExpiresAt.HasValue
                ? $"expires at {DateTimeOffset.FromUnixTimeSeconds(_currentSession.ExpiresAt.Value):u}"
                : "ExpiresAt is NULL";
            LogToFile($"EnsureValidToken: {expiresAtInfo}, IsExpired={_currentSession.IsExpired}");

            if (_currentSession.IsExpired)
            {
                LogToFile("EnsureValidToken: Token expired, attempting refresh...");
                var refreshed = await RefreshSessionAsync();
                LogToFile($"EnsureValidToken: Refresh result: {refreshed}");
                return refreshed;
            }

            LogToFile("EnsureValidToken: Token is valid");
            return true;
        }

        private async Task SetSessionAsync(AuthSession? session)
        {
            // End previous session if signing out
            if (session == null && _currentSessionId != null)
            {
                await EndSessionAsync();
            }

            _currentSession = session;
            SaveSessionToStorage();

            if (session != null)
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", session.AccessToken);
                await LoadProfileAsync();

                // Start tracking new session
                await StartSessionAsync();
            }
            else
            {
                _httpClient.DefaultRequestHeaders.Authorization = null;
                _currentProfile = null;
                ProfileChanged?.Invoke(this, null);
            }

            SessionChanged?.Invoke(this, session);
        }

        #endregion

        #region Profile

        /// <summary>
        /// Load the current user's profile
        /// </summary>
        public async Task<UserProfile?> LoadProfileAsync()
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"{SupabaseConfig.RestUrl}/profiles?id=eq.{_currentSession.User.Id}&select=*");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var profiles = JsonConvert.DeserializeObject<List<UserProfile>>(json);
                    _currentProfile = profiles?.Count > 0 ? profiles[0] : null;
                    ProfileChanged?.Invoke(this, _currentProfile);
                    return _currentProfile;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"LoadProfile error: {response.StatusCode} - {error}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadProfile exception: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Refresh the current user's profile from the database
        /// </summary>
        public async Task RefreshProfileAsync()
        {
            await LoadProfileAsync();
        }

        /// <summary>
        /// Update the current user's profile
        /// </summary>
        public async Task<bool> UpdateProfileAsync(string? username = null, string? displayName = null)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var updates = new Dictionary<string, object>
                {
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                if (username != null) updates["username"] = username;
                if (displayName != null) updates["display_name"] = displayName;

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/profiles?id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;
                request.Headers.Add("Prefer", "return=representation");

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    await LoadProfileAsync();
                    return true;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"UpdateProfile error: {response.StatusCode} - {error}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateProfile exception: {ex.Message}");
            }

            return false;
        }

        #endregion

        #region Session Tracking

        /// <summary>
        /// Start a new user session (call on app startup when authenticated)
        /// </summary>
        public async Task<bool> StartSessionAsync()
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                _sessionStartTime = DateTime.UtcNow;

                var sessionData = new Dictionary<string, object>
                {
                    ["user_id"] = _currentSession.User.Id,
                    ["app_version"] = SupabaseConfig.CurrentAppVersion,
                    ["platform"] = "desktop",
                    ["os_info"] = Environment.OSVersion.ToString()
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(sessionData),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/user_sessions");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;
                request.Headers.Add("Prefer", "return=representation");

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var sessions = JsonConvert.DeserializeObject<List<UserSession>>(json);
                    if (sessions?.Count > 0)
                    {
                        _currentSessionId = sessions[0].Id;
                    }

                    // Update last_active_at and increment total_sessions
                    await UpdateLastActiveAsync(incrementSessions: true);
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"StartSession error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// End the current session (call on app close or sign out)
        /// </summary>
        public async Task EndSessionAsync()
        {
            if (_currentSessionId == null || _sessionStartTime == null) return;

            try
            {
                var duration = (int)(DateTime.UtcNow - _sessionStartTime.Value).TotalMinutes;

                var updateData = new Dictionary<string, object>
                {
                    ["ended_at"] = DateTime.UtcNow.ToString("o"),
                    ["duration_minutes"] = duration
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updateData),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/user_sessions?id=eq.{_currentSessionId}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession?.AccessToken);
                request.Content = content;

                await _httpClient.SendAsync(request);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EndSession error: {ex.Message}");
            }
            finally
            {
                _currentSessionId = null;
                _sessionStartTime = null;
            }
        }

        /// <summary>
        /// Update last_active_at timestamp (call periodically or on activity)
        /// </summary>
        public async Task UpdateLastActiveAsync(bool incrementSessions = false)
        {
            if (_currentSession?.User?.Id == null) return;

            try
            {
                var updates = new Dictionary<string, object>
                {
                    ["last_active_at"] = DateTime.UtcNow.ToString("o"),
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/profiles?id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                await _httpClient.SendAsync(request);

                // Increment total_sessions separately using RPC or a second call
                if (incrementSessions)
                {
                    await IncrementTotalSessionsAsync();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UpdateLastActive error: {ex.Message}");
            }
        }

        /// <summary>
        /// Increment total_sessions counter using atomic server-side function
        /// </summary>
        private async Task IncrementTotalSessionsAsync()
        {
            if (_currentSession?.User?.Id == null) return;

            try
            {
                // Use atomic RPC call to prevent race conditions
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    $"{SupabaseConfig.RestUrl}/rpc/increment_total_sessions");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

                await _httpClient.SendAsync(request);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"IncrementTotalSessions error: {ex.Message}");
            }
        }

        /// <summary>
        /// Get user's session history
        /// </summary>
        public async Task<List<UserSession>> GetUserSessionsAsync(int limit = 10)
        {
            if (_currentSession?.User?.Id == null) return new List<UserSession>();

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/user_sessions?user_id=eq.{_currentSession.User.Id}&order=started_at.desc&limit={limit}");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<UserSession>>(json) ?? new List<UserSession>();
                }
            }
            catch { }

            return new List<UserSession>();
        }

        #endregion

        #region Subscriptions & Payments

        /// <summary>
        /// Check the user's current subscription status via Edge Function
        /// </summary>
        public async Task<SubscriptionStatus?> CheckSubscriptionAsync()
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"{SupabaseConfig.FunctionsUrl}/check-subscription");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<SubscriptionStatus>(json);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CheckSubscription error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Create a Stripe checkout session for a subscription
        /// </summary>
        public async Task<CheckoutResult?> CreateCheckoutSessionAsync(string priceId, string? successUrl = null, string? cancelUrl = null)
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                var payload = new Dictionary<string, string>
                {
                    ["price_id"] = priceId
                };
                if (successUrl != null) payload["success_url"] = successUrl;
                if (cancelUrl != null) payload["cancel_url"] = cancelUrl;

                var content = new StringContent(
                    JsonConvert.SerializeObject(payload),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.FunctionsUrl}/create-checkout");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                var json = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return JsonConvert.DeserializeObject<CheckoutResult>(json);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"CreateCheckout error: {json}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CreateCheckout error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Open Stripe checkout in the user's browser
        /// </summary>
        public async Task<bool> OpenCheckoutAsync(string priceId)
        {
            var result = await CreateCheckoutSessionAsync(priceId);
            if (result?.Url != null)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = result.Url,
                    UseShellExecute = true
                });
                return true;
            }
            return false;
        }

        /// <summary>
        /// Manage subscription (cancel, pause, resume, change plan)
        /// </summary>
        public async Task<ManageSubscriptionResult?> ManageSubscriptionAsync(string action, string? newPriceId = null)
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                var payload = new Dictionary<string, object>
                {
                    ["action"] = action
                };
                if (newPriceId != null) payload["new_price_id"] = newPriceId;

                var content = new StringContent(
                    JsonConvert.SerializeObject(payload),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.FunctionsUrl}/manage-subscription");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                var json = await response.Content.ReadAsStringAsync();

                return JsonConvert.DeserializeObject<ManageSubscriptionResult>(json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ManageSubscription error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Cancel the user's subscription
        /// </summary>
        public Task<ManageSubscriptionResult?> CancelSubscriptionAsync() => ManageSubscriptionAsync("cancel");

        /// <summary>
        /// Pause the user's subscription
        /// </summary>
        public Task<ManageSubscriptionResult?> PauseSubscriptionAsync() => ManageSubscriptionAsync("pause");

        /// <summary>
        /// Resume the user's subscription
        /// </summary>
        public Task<ManageSubscriptionResult?> ResumeSubscriptionAsync() => ManageSubscriptionAsync("resume");

        /// <summary>
        /// Open Stripe customer portal for billing management
        /// </summary>
        public async Task<bool> OpenCustomerPortalAsync()
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.FunctionsUrl}/customer-portal");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
                    if (result?.TryGetValue("url", out var url) == true && !string.IsNullOrEmpty(url))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = url,
                            UseShellExecute = true
                        });
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"OpenCustomerPortal error: {ex.Message}");
            }

            return false;
        }

        #endregion

        #region Feature Flags

        /// <summary>
        /// Check if the user has access to a specific feature
        /// </summary>
        public async Task<bool> CheckFeatureAccessAsync(string featureKey)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var content = new StringContent(
                    JsonConvert.SerializeObject(new { p_feature_key = featureKey }),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/check_feature_access");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<bool>(json);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CheckFeatureAccess error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Get all feature flags with their access status for the current user
        /// </summary>
        public async Task<Dictionary<string, bool>> GetAllFeatureFlagsAsync()
        {
            var result = new Dictionary<string, bool>();
            if (_currentSession?.User?.Id == null) return result;

            try
            {
                var content = new StringContent("{}", Encoding.UTF8, "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/get_user_features");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var features = JsonConvert.DeserializeObject<List<UserFeature>>(json);
                    if (features != null)
                    {
                        foreach (var f in features)
                        {
                            result[f.FeatureKey] = f.HasAccess;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetAllFeatureFlags error: {ex.Message}");
            }

            return result;
        }

        #endregion

        #region Analytics

        /// <summary>
        /// Track an analytics event
        /// </summary>
        public async Task TrackEventAsync(string eventType, string? eventCategory = null, Dictionary<string, object>? properties = null)
        {
            if (_currentSession?.User?.Id == null) return;

            try
            {
                var eventData = new Dictionary<string, object?>
                {
                    ["p_event_type"] = eventType,
                    ["p_event_category"] = eventCategory,
                    ["p_properties"] = properties != null ? JsonConvert.SerializeObject(properties) : null,
                    ["p_app_version"] = SupabaseConfig.CurrentAppVersion,
                    ["p_platform"] = "desktop"
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(eventData),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/track_event");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                await _httpClient.SendAsync(request);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"TrackEvent error: {ex.Message}");
            }
        }

        /// <summary>
        /// Track a funnel event for conversion tracking
        /// </summary>
        public async Task TrackFunnelEventAsync(string funnelName, string stepName, int stepNumber, string? sessionIdentifier = null)
        {
            if (_currentSession?.User?.Id == null) return;

            try
            {
                var eventData = new Dictionary<string, object?>
                {
                    ["p_funnel_name"] = funnelName,
                    ["p_step_name"] = stepName,
                    ["p_step_number"] = stepNumber,
                    ["p_session_identifier"] = sessionIdentifier ?? _currentSessionId?.ToString()
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(eventData),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/track_funnel_event");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                await _httpClient.SendAsync(request);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"TrackFunnelEvent error: {ex.Message}");
            }
        }

        #endregion

        #region Data Queries

        /// <summary>
        /// Get the latest app version
        /// </summary>
        public async Task<AppVersion?> GetLatestVersionAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/app_versions?order=released_at.desc&limit=1");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var versions = JsonConvert.DeserializeObject<List<AppVersion>>(json);
                    return versions?.Count > 0 ? versions[0] : null;
                }
            }
            catch { }

            return null;
        }

        /// <summary>
        /// Get all available products
        /// </summary>
        public async Task<List<StoreProduct>> GetProductsAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/products?is_active=eq.true&order=created_at.desc");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<StoreProduct>>(json) ?? new List<StoreProduct>();
                }
            }
            catch { }

            return new List<StoreProduct>();
        }

        /// <summary>
        /// Get user's purchases
        /// </summary>
        public async Task<List<Purchase>> GetUserPurchasesAsync()
        {
            if (_currentSession?.User?.Id == null) return new List<Purchase>();

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"{SupabaseConfig.RestUrl}/purchases?user_id=eq.{_currentSession.User.Id}&order=purchased_at.desc");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<Purchase>>(json) ?? new List<Purchase>();
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"GetUserPurchases error: {response.StatusCode} - {error}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetUserPurchases exception: {ex.Message}");
            }

            return new List<Purchase>();
        }

        /// <summary>
        /// Get user's owned theme IDs from user_inventory table
        /// </summary>
        private async Task<HashSet<string>> GetUserOwnedThemeIdsAsync()
        {
            if (_currentSession?.User?.Id == null) return new HashSet<string>();

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"{SupabaseConfig.RestUrl}/user_inventory?user_id=eq.{_currentSession.User.Id}&item_type=eq.theme&select=item_id");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var items = JsonConvert.DeserializeObject<List<UserInventoryItem>>(json) ?? new List<UserInventoryItem>();
                    return items.Select(i => i.ItemId).ToHashSet();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetUserOwnedThemeIds error: {ex.Message}");
            }

            return new HashSet<string>();
        }

        /// <summary>
        /// Get user's owned frame IDs from user_frames table
        /// </summary>
        private async Task<HashSet<string>> GetUserOwnedFrameIdsAsync()
        {
            if (_currentSession?.User?.Id == null) return new HashSet<string>();

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"{SupabaseConfig.RestUrl}/user_frames?user_id=eq.{_currentSession.User.Id}&select=frame_id");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var items = JsonConvert.DeserializeObject<List<UserFrameItem>>(json) ?? new List<UserFrameItem>();
                    return items.Select(i => i.FrameId).ToHashSet();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetUserOwnedFrameIds error: {ex.Message}");
            }

            return new HashSet<string>();
        }

        /// <summary>
        /// Get user's owned widget IDs from user_widgets table
        /// </summary>
        private async Task<HashSet<string>> GetUserOwnedWidgetIdsAsync()
        {
            if (_currentSession?.User?.Id == null) return new HashSet<string>();

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Get,
                    $"{SupabaseConfig.RestUrl}/user_widgets?user_id=eq.{_currentSession.User.Id}&select=widget_id");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var items = JsonConvert.DeserializeObject<List<UserWidgetItem>>(json) ?? new List<UserWidgetItem>();
                    return items.Select(i => i.WidgetId).ToHashSet();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetUserOwnedWidgetIds error: {ex.Message}");
            }

            return new HashSet<string>();
        }

        #endregion

        #region Store & Themes

        /// <summary>
        /// Get all store data including themes and features
        /// </summary>
        public async Task<StoreData?> GetStoreDataAsync()
        {
            try
            {
                // Ensure token is valid before making request
                if (!await EnsureValidTokenAsync())
                {
                    LogToFile("GetStoreData: No valid session, cannot fetch store data");
                    return null;
                }

                // Query themes table directly
                var url = $"{SupabaseConfig.RestUrl}/themes?select=*&order=is_default.desc,price_cents.asc";
                LogToFile($"GetStoreData: Fetching themes from themes table");

                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession!.AccessToken);

                var response = await _httpClient.SendAsync(request);
                LogToFile($"GetStoreData: Status {response.StatusCode}");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    LogToFile($"GetStoreData: Response length={json.Length}");

                    var themes = JsonConvert.DeserializeObject<List<Theme>>(json) ?? new List<Theme>();
                    LogToFile($"GetStoreData: Deserialized {themes.Count} themes");

                    // Get user's owned themes from user_inventory table
                    var ownedThemeIds = await GetUserOwnedThemeIdsAsync();

                    // Determine access and ownership for each theme
                    var userTier = _currentProfile?.SubscriptionTier ?? "free";
                    var isSubscriptionActive = _currentProfile?.IsSubscriptionActive ?? false;
                    var activeThemeId = _currentProfile?.ActiveThemeId ?? "default";

                    foreach (var theme in themes)
                    {
                        theme.IsOwned = theme.IsDefault || theme.PriceCents == 0 || ownedThemeIds.Contains(theme.Id);
                        theme.IsActiveTheme = theme.Id == activeThemeId;

                        // Determine if user can access based on subscription
                        if (theme.IsDefault || theme.IsOwned)
                        {
                            theme.CanAccess = true;
                            theme.AccessReason = theme.IsDefault ? "default" : "owned";
                        }
                        else if (!string.IsNullOrEmpty(theme.RequiresSubscription))
                        {
                            theme.CanAccess = isSubscriptionActive &&
                                (theme.RequiresSubscription == "pro" && (userTier == "pro" || userTier == "premium") ||
                                 theme.RequiresSubscription == "premium" && userTier == "premium");
                            theme.AccessReason = theme.CanAccess ? "subscription" : null;
                        }
                        else
                        {
                            theme.CanAccess = theme.PriceCents == 0;
                            theme.AccessReason = theme.CanAccess ? "free" : null;
                        }
                    }

                    return new StoreData
                    {
                        Themes = themes,
                        UserTier = userTier,
                        ActiveTheme = activeThemeId,
                        IsAuthenticated = _currentSession != null
                    };
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"[STORE] ERROR: {response.StatusCode} - {error}");
                    System.IO.File.AppendAllText(@"C:\Users\thebr\OneDrive\Desktop\OMNIA\omnia_debug.log", $"[{DateTime.Now}] STORE ERROR: {response.StatusCode} - {error}\n");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[STORE] EXCEPTION: {ex.Message}");
                System.IO.File.AppendAllText(@"C:\Users\thebr\OneDrive\Desktop\OMNIA\omnia_debug.log", $"[{DateTime.Now}] STORE EXCEPTION: {ex.Message}\n{ex.StackTrace}\n");
            }

            return null;
        }

        /// <summary>
        /// Purchase or unlock an item (theme, feature, etc.)
        /// </summary>
        public async Task<PurchaseResult?> PurchaseItemAsync(string itemType, string itemId)
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                var payload = new Dictionary<string, string>
                {
                    ["item_type"] = itemType,
                    ["item_id"] = itemId
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(payload),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.FunctionsUrl}/purchase-item");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                var json = await response.Content.ReadAsStringAsync();

                return JsonConvert.DeserializeObject<PurchaseResult>(json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"PurchaseItem error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Set the user's active theme
        /// </summary>
        public async Task<bool> SetActiveThemeAsync(string themeId)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var content = new StringContent(
                    JsonConvert.SerializeObject(new { p_theme_id = themeId }),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/set_active_theme");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<bool>(json);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SetActiveTheme error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Get the user's current active theme
        /// </summary>
        public async Task<Theme?> GetActiveThemeAsync()
        {
            var activeThemeId = _currentProfile?.ActiveThemeId ?? "default";

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/themes?id=eq.{activeThemeId}&is_active=eq.true");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var themes = JsonConvert.DeserializeObject<List<Theme>>(json);
                    return themes?.Count > 0 ? themes[0] : null;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GetActiveTheme error: {ex.Message}");
            }

            return null;
        }

        #endregion

        #region Profile Avatar

        /// <summary>
        /// Upload a profile avatar image
        /// </summary>
        public async Task<string?> UploadAvatarAsync(byte[] imageData, string fileName)
        {
            System.IO.File.AppendAllText(@"C:\Users\thebr\OneDrive\Desktop\OMNIA\omnia_debug.log", $"[{DateTime.Now}] AVATAR: Starting upload for {fileName}\n");

            // Ensure token is valid before making request
            if (!await EnsureValidTokenAsync())
            {
                System.IO.File.AppendAllText(@"C:\Users\thebr\OneDrive\Desktop\OMNIA\omnia_debug.log", $"[{DateTime.Now}] AVATAR ERROR: No valid session after refresh attempt\n");
                return null;
            }

            if (_currentSession?.User?.Id == null)
            {
                System.IO.File.AppendAllText(@"C:\Users\thebr\OneDrive\Desktop\OMNIA\omnia_debug.log", $"[{DateTime.Now}] AVATAR ERROR: No user session\n");
                return null;
            }

            try
            {
                var extension = System.IO.Path.GetExtension(fileName).ToLower();
                var contentType = extension switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".gif" => "image/gif",
                    ".webp" => "image/webp",
                    _ => "image/jpeg"
                };

                // Path: {user_id}/avatar.{ext}
                var storagePath = $"{_currentSession.User.Id}/avatar{extension}";
                var uploadUrl = $"{SupabaseConfig.StorageUrl}/object/avatars/{storagePath}";

                System.IO.File.AppendAllText(@"C:\Users\thebr\OneDrive\Desktop\OMNIA\omnia_debug.log", $"[{DateTime.Now}] AVATAR: Uploading to {uploadUrl}\n");

                using var content = new ByteArrayContent(imageData);
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);

                using var request = new HttpRequestMessage(HttpMethod.Post, uploadUrl);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                System.IO.File.AppendAllText(@"C:\Users\thebr\OneDrive\Desktop\OMNIA\omnia_debug.log", $"[{DateTime.Now}] AVATAR: Response status {response.StatusCode}\n");

                if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.OK)
                {
                    // Construct the public URL
                    var avatarUrl = $"{SupabaseConfig.StorageUrl}/object/public/avatars/{storagePath}";

                    // Update profile with new avatar URL
                    await UpdateAvatarUrlAsync(avatarUrl);
                    System.IO.File.AppendAllText(@"C:\Users\thebr\OneDrive\Desktop\OMNIA\omnia_debug.log", $"[{DateTime.Now}] AVATAR: Success! URL: {avatarUrl}\n");

                    return avatarUrl;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    System.Diagnostics.Debug.WriteLine($"Upload error: {error}");
                    System.IO.File.AppendAllText(@"C:\Users\thebr\OneDrive\Desktop\OMNIA\omnia_debug.log", $"[{DateTime.Now}] AVATAR ERROR: {response.StatusCode} - {error}\n");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UploadAvatar error: {ex.Message}");
                System.IO.File.AppendAllText(@"C:\Users\thebr\OneDrive\Desktop\OMNIA\omnia_debug.log", $"[{DateTime.Now}] AVATAR EXCEPTION: {ex.Message}\n{ex.StackTrace}\n");
            }

            return null;
        }

        /// <summary>
        /// Update the avatar URL in the user's profile
        /// </summary>
        private async Task<bool> UpdateAvatarUrlAsync(string avatarUrl)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var updates = new Dictionary<string, object>
                {
                    ["avatar_url"] = avatarUrl,
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/profiles?id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    await LoadProfileAsync();
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"UpdateAvatarUrl error: {ex.Message}");
            }

            return false;
        }

        #endregion

        #region Onboarding

        /// <summary>
        /// Get the current user's onboarding status from profiles table
        /// </summary>
        public async Task<OnboardingStatus?> GetOnboardingStatusAsync()
        {
            if (_currentSession?.User?.Id == null)
            {
                LogToFile("GetOnboardingStatus: No user session");
                return null;
            }

            // Ensure token is valid (refresh if expired)
            if (!await EnsureValidTokenAsync())
            {
                LogToFile("GetOnboardingStatus: Failed to ensure valid token");
                return null;
            }

            var userId = _currentSession.User.Id;
            LogToFile($"GetOnboardingStatus: Checking for user {userId}");

            try
            {
                var requestUrl = $"{SupabaseConfig.RestUrl}/profiles?id=eq.{userId}&select=onboarding_completed,onboarding_step,onboarding_completed_at";
                LogToFile($"GetOnboardingStatus: URL: {requestUrl}");

                using var request = new HttpRequestMessage(HttpMethod.Get, requestUrl);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);
                var json = await response.Content.ReadAsStringAsync();

                LogToFile($"GetOnboardingStatus: Status {(int)response.StatusCode} {response.StatusCode}");
                LogToFile($"GetOnboardingStatus: Response: {json}");

                if (response.IsSuccessStatusCode)
                {
                    var profiles = JsonConvert.DeserializeObject<List<OnboardingStatus>>(json);
                    var status = profiles?.Count > 0 ? profiles[0] : null;
                    LogToFile($"GetOnboardingStatus: completed={status?.OnboardingCompleted}, step={status?.OnboardingStep}");
                    return status;
                }
                else
                {
                    LogToFile($"GetOnboardingStatus: API error {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                LogToFile($"GetOnboardingStatus: Exception - {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Simple class to hold onboarding status from profiles table
        /// </summary>
        public class OnboardingStatus
        {
            [JsonProperty("onboarding_completed")]
            public bool OnboardingCompleted { get; set; }

            [JsonProperty("onboarding_step")]
            public int OnboardingStep { get; set; }

            [JsonProperty("onboarding_completed_at")]
            public DateTime? OnboardingCompletedAt { get; set; }
        }

        /// <summary>
        /// Mark an onboarding step as completed
        /// </summary>
        public async Task<bool> CompleteOnboardingStepAsync(string stepKey)
        {
            if (_currentSession?.User?.Id == null) return false;

            // Ensure token is valid (refresh if expired)
            if (!await EnsureValidTokenAsync()) return false;

            try
            {
                var content = new StringContent(
                    JsonConvert.SerializeObject(new { p_step_key = stepKey }),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/complete_onboarding_step");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CompleteOnboardingStep error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Skip an onboarding step
        /// </summary>
        public async Task<bool> SkipOnboardingStepAsync(string stepKey)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var content = new StringContent(
                    JsonConvert.SerializeObject(new { p_step_key = stepKey }),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/skip_onboarding_step");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SkipOnboardingStep error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Mark the entire onboarding as completed - direct update to profiles table
        /// </summary>
        public async Task<bool> CompleteOnboardingAsync()
        {
            if (_currentSession?.User?.Id == null)
            {
                LogToFile("CompleteOnboarding: No user session");
                return false;
            }

            // Ensure token is valid (refresh if expired)
            if (!await EnsureValidTokenAsync())
            {
                LogToFile("CompleteOnboarding: Failed to ensure valid token");
                return false;
            }

            var userId = _currentSession.User.Id;
            var tokenPreview = _currentSession.AccessToken?.Length > 20
                ? _currentSession.AccessToken.Substring(0, 20) + "..."
                : "null/short";

            LogToFile($"CompleteOnboarding: Starting for user {userId}");
            LogToFile($"CompleteOnboarding: Token preview: {tokenPreview}");
            LogToFile($"CompleteOnboarding: Token expired? {_currentSession.IsExpired}");

            try
            {
                var updates = new Dictionary<string, object>
                {
                    ["onboarding_completed"] = true,
                    ["onboarding_step"] = 5,
                    ["onboarding_completed_at"] = DateTime.UtcNow.ToString("o"),
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var jsonBody = JsonConvert.SerializeObject(updates);
                var requestUrl = $"{SupabaseConfig.RestUrl}/profiles?id=eq.{userId}";

                LogToFile($"CompleteOnboarding: URL: {requestUrl}");
                LogToFile($"CompleteOnboarding: Body: {jsonBody}");

                var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Patch, requestUrl);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;
                request.Headers.Add("Prefer", "return=representation");

                var response = await _httpClient.SendAsync(request);
                var responseBody = await response.Content.ReadAsStringAsync();

                LogToFile($"CompleteOnboarding: Status {(int)response.StatusCode} {response.StatusCode}");
                LogToFile($"CompleteOnboarding: Response: {responseBody}");

                if (response.IsSuccessStatusCode)
                {
                    // Check if any rows were actually updated
                    var results = Newtonsoft.Json.Linq.JArray.Parse(responseBody);
                    if (results.Count == 0)
                    {
                        LogToFile("CompleteOnboarding: No rows updated - trying EnsureProfileExists");
                        return await EnsureProfileExistsAsync();
                    }

                    LogToFile($"CompleteOnboarding: Successfully updated {results.Count} row(s)");
                    await LoadProfileAsync();
                    return true;
                }
                else
                {
                    LogToFile($"CompleteOnboarding: API error {response.StatusCode} - {responseBody}");
                }
            }
            catch (Exception ex)
            {
                LogToFile($"CompleteOnboarding: Exception - {ex.Message}\n{ex.StackTrace}");
            }

            return false;
        }

        /// <summary>
        /// Write debug info to a log file for troubleshooting
        /// </summary>
        private static void LogToFile(string message)
        {
            try
            {
                var logPath = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "OMNIA", "debug.log");
                var dir = System.IO.Path.GetDirectoryName(logPath);
                if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
                    System.IO.Directory.CreateDirectory(dir);

                var logLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}";
                System.IO.File.AppendAllText(logPath, logLine + Environment.NewLine);
                Debug.WriteLine(logLine);
            }
            catch { /* ignore logging errors */ }
        }

        /// <summary>
        /// Ensure a profile exists for the current user, create if not
        /// </summary>
        private async Task<bool> EnsureProfileExistsAsync()
        {
            if (_currentSession?.User?.Id == null) return false;

            Debug.WriteLine("EnsureProfileExists: Attempting to create/update profile");

            try
            {
                var profileData = new Dictionary<string, object>
                {
                    ["id"] = _currentSession.User.Id,
                    ["onboarding_completed"] = true,
                    ["onboarding_step"] = 5,
                    ["onboarding_completed_at"] = DateTime.UtcNow.ToString("o"),
                    ["created_at"] = DateTime.UtcNow.ToString("o"),
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(profileData),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/profiles");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;
                // Use upsert to create or update
                request.Headers.Add("Prefer", "resolution=merge-duplicates,return=representation");

                var response = await _httpClient.SendAsync(request);
                var responseBody = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"EnsureProfileExists response: {response.StatusCode} - {responseBody}");

                if (response.IsSuccessStatusCode)
                {
                    await LoadProfileAsync();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"EnsureProfileExists error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Check if a username is available - direct query to profiles table
        /// </summary>
        public async Task<bool> CheckUsernameAvailableAsync(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return false;

            try
            {
                // Query profiles table for existing username (case-insensitive)
                using var request = new HttpRequestMessage(HttpMethod.Get,
                    $"{SupabaseConfig.RestUrl}/profiles?username=ilike.{Uri.EscapeDataString(username)}&select=id");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession?.AccessToken);

                var response = await _httpClient.SendAsync(request);
                var json = await response.Content.ReadAsStringAsync();
                Debug.WriteLine($"CheckUsername response: {response.StatusCode} - {json}");

                if (response.IsSuccessStatusCode)
                {
                    // Parse as JArray for more reliable handling
                    var results = Newtonsoft.Json.Linq.JArray.Parse(json);

                    // If no results, username is available
                    if (results.Count == 0)
                    {
                        Debug.WriteLine("Username available - no existing users");
                        return true;
                    }

                    // Check if the only result is the current user (they can keep their own username)
                    if (results.Count == 1 && _currentSession?.User?.Id != null)
                    {
                        var profileId = results[0]["id"]?.ToString();
                        Debug.WriteLine($"Found profile ID: {profileId}, Current user ID: {_currentSession.User.Id}");

                        if (string.Equals(profileId, _currentSession.User.Id, StringComparison.OrdinalIgnoreCase))
                        {
                            Debug.WriteLine("Username available - belongs to current user");
                            return true;
                        }
                    }

                    Debug.WriteLine("Username taken by another user");
                    return false; // Username taken by someone else
                }
                else
                {
                    Debug.WriteLine($"CheckUsername API error: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CheckUsernameAvailable error: {ex.Message}");
            }

            // On error, assume available to not block user (they can try to save and server will validate)
            Debug.WriteLine("Returning true on error - server will validate");
            return true;
        }

        /// <summary>
        /// Set the user's username
        /// </summary>
        public async Task<bool> SetUsernameAsync(string username)
        {
            if (_currentSession?.User?.Id == null) return false;
            if (string.IsNullOrWhiteSpace(username)) return false;

            try
            {
                var updates = new Dictionary<string, object>
                {
                    ["username"] = username,
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/profiles?id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;
                request.Headers.Add("Prefer", "return=representation");

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    await LoadProfileAsync();
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SetUsername error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Save gaming preferences to user_gaming_preferences table (upsert)
        /// </summary>
        public async Task<bool> SaveGamingPreferencesAsync(List<string> favoriteGenres, List<string> favoritePlatforms, string? playStyle = null)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var preferences = new Dictionary<string, object>
                {
                    ["user_id"] = _currentSession.User.Id,
                    ["favorite_genres"] = favoriteGenres,
                    ["favorite_platforms"] = favoritePlatforms,
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                if (!string.IsNullOrEmpty(playStyle))
                {
                    preferences["play_style"] = playStyle;
                }

                var content = new StringContent(
                    JsonConvert.SerializeObject(preferences),
                    Encoding.UTF8,
                    "application/json");

                // Use upsert (POST with on_conflict resolution)
                using var request = new HttpRequestMessage(HttpMethod.Post,
                    $"{SupabaseConfig.RestUrl}/user_gaming_preferences");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;
                request.Headers.Add("Prefer", "resolution=merge-duplicates,return=representation");

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    Debug.WriteLine("Gaming preferences saved successfully");
                    return true;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"SaveGamingPreferences error: {response.StatusCode} - {error}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SaveGamingPreferences error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Update onboarding step in profiles table
        /// </summary>
        public async Task<bool> UpdateOnboardingStepAsync(int step)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var updates = new Dictionary<string, object>
                {
                    ["onboarding_step"] = step,
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/profiles?id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateOnboardingStep error: {ex.Message}");
            }

            return false;
        }

        #endregion

        #region Extended Profile

        /// <summary>
        /// Get the current user's extended profile
        /// </summary>
        public async Task<ExtendedProfile?> GetExtendedProfileAsync()
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/profiles?id=eq.{_currentSession.User.Id}&select=*");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var profiles = JsonConvert.DeserializeObject<List<ExtendedProfile>>(json);
                    return profiles?.Count > 0 ? profiles[0] : null;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetExtendedProfile error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Update the current user's extended profile
        /// </summary>
        public async Task<bool> UpdateExtendedProfileAsync(ExtendedProfile profile)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var updates = new Dictionary<string, object?>
                {
                    ["bio"] = profile.Bio,
                    ["status"] = profile.Status,
                    ["status_message"] = profile.StatusMessage,
                    ["location"] = profile.Location,
                    ["website"] = profile.Website,
                    ["birthdate"] = profile.Birthdate?.ToString("yyyy-MM-dd"),
                    ["is_public"] = profile.IsPublic,
                    ["show_activity"] = profile.ShowActivity,
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/profiles?id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;
                request.Headers.Add("Prefer", "return=representation");

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateExtendedProfile error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Update just the user's bio
        /// </summary>
        public async Task<bool> UpdateBioAsync(string bio)
        {
            if (_currentSession?.User?.Id == null) return false;

            // Ensure token is valid (refresh if expired)
            if (!await EnsureValidTokenAsync())
            {
                LogToFile("UpdateBio: Failed to ensure valid token");
                return false;
            }

            try
            {
                var updates = new Dictionary<string, object>
                {
                    ["bio"] = bio,
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/profiles?id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateBio error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Update the user's status and optional status message
        /// </summary>
        public async Task<bool> UpdateStatusAsync(string status, string? statusMessage = null)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var updates = new Dictionary<string, object?>
                {
                    ["status"] = status,
                    ["status_message"] = statusMessage,
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/profiles?id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateStatus error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Get all social links for the current user
        /// </summary>
        public async Task<List<SocialLink>> GetSocialLinksAsync()
        {
            if (_currentSession?.User?.Id == null) return new List<SocialLink>();

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/social_links?user_id=eq.{_currentSession.User.Id}&order=display_order.asc");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<SocialLink>>(json) ?? new List<SocialLink>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetSocialLinks error: {ex.Message}");
            }

            return new List<SocialLink>();
        }

        /// <summary>
        /// Add a social media link to the user's profile
        /// </summary>
        public async Task<bool> AddSocialLinkAsync(SocialPlatform platform, string username, string url)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var linkData = new Dictionary<string, object>
                {
                    ["user_id"] = _currentSession.User.Id,
                    ["platform"] = platform.ToString().ToLower(),
                    ["username"] = username,
                    ["url"] = url
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(linkData),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/social_links");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;
                request.Headers.Add("Prefer", "return=representation");

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"AddSocialLink error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Remove a social media link from the user's profile
        /// </summary>
        public async Task<bool> RemoveSocialLinkAsync(string linkId)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Delete,
                    $"{SupabaseConfig.RestUrl}/social_links?id=eq.{linkId}&user_id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RemoveSocialLink error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Get all badges earned by the current user
        /// </summary>
        public async Task<List<UserBadge>> GetUserBadgesAsync()
        {
            if (_currentSession?.User?.Id == null) return new List<UserBadge>();

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/user_badges?user_id=eq.{_currentSession.User.Id}&order=earned_at.desc");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<UserBadge>>(json) ?? new List<UserBadge>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetUserBadges error: {ex.Message}");
            }

            return new List<UserBadge>();
        }

        /// <summary>
        /// Upload a banner image for the user's profile
        /// </summary>
        public async Task<bool> UploadBannerAsync(byte[] imageData, string fileName)
        {
            if (_currentSession?.User?.Id == null) return false;

            // Ensure token is valid (refresh if expired)
            if (!await EnsureValidTokenAsync())
            {
                LogToFile("UploadBanner: Failed to ensure valid token");
                return false;
            }

            try
            {
                var extension = System.IO.Path.GetExtension(fileName).ToLower();
                var contentType = extension switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".gif" => "image/gif",
                    ".webp" => "image/webp",
                    _ => "image/jpeg"
                };

                var storagePath = $"{_currentSession.User.Id}/banner{extension}";

                using var content = new ByteArrayContent(imageData);
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);

                using var request = new HttpRequestMessage(HttpMethod.Post,
                    $"{SupabaseConfig.StorageUrl}/object/banners/{storagePath}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.OK)
                {
                    var bannerUrl = $"{SupabaseConfig.StorageUrl}/object/public/banners/{storagePath}";

                    // Update extended profile with new banner URL
                    var updates = new Dictionary<string, object>
                    {
                        ["banner_url"] = bannerUrl,
                        ["updated_at"] = DateTime.UtcNow.ToString("o")
                    };

                    var updateContent = new StringContent(
                        JsonConvert.SerializeObject(updates),
                        Encoding.UTF8,
                        "application/json");

                    using var updateRequest = new HttpRequestMessage(
                        HttpMethod.Patch,
                        $"{SupabaseConfig.RestUrl}/profiles?id=eq.{_currentSession.User.Id}");
                    updateRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                    updateRequest.Content = updateContent;

                    var updateResponse = await _httpClient.SendAsync(updateRequest);
                    return updateResponse.IsSuccessStatusCode;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UploadBanner error: {ex.Message}");
            }

            return false;
        }

        #endregion

        #region Store - Frames & Widgets

        /// <summary>
        /// Get all available profile frames
        /// </summary>
        public async Task<List<ProfileFrame>> GetProfileFramesAsync()
        {
            // Ensure token is valid before making request
            if (!await EnsureValidTokenAsync())
            {
                return new List<ProfileFrame>();
            }

            try
            {
                LogToFile("GetProfileFrames: Fetching frames from profile_frames table");
                // Query profile_frames table directly
                using var request = new HttpRequestMessage(HttpMethod.Get, $"{SupabaseConfig.RestUrl}/profile_frames?select=*&order=rarity.asc,price_cents.asc");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession!.AccessToken);

                var response = await _httpClient.SendAsync(request);
                LogToFile($"GetProfileFrames: Status {response.StatusCode}");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var frames = JsonConvert.DeserializeObject<List<ProfileFrame>>(json) ?? new List<ProfileFrame>();

                    // Get user's owned frames from user_frames table
                    var ownedFrameIds = await GetUserOwnedFrameIdsAsync();

                    // Determine access and ownership for each frame
                    var userTier = _currentProfile?.SubscriptionTier ?? "free";
                    var isSubscriptionActive = _currentProfile?.IsSubscriptionActive ?? false;

                    foreach (var frame in frames)
                    {
                        frame.IsOwned = frame.PriceCents == 0 || ownedFrameIds.Contains(frame.Id);

                        // Determine if user can access based on subscription
                        if (frame.IsOwned)
                        {
                            frame.CanAccess = true;
                        }
                        else if (!string.IsNullOrEmpty(frame.RequiresSubscription))
                        {
                            frame.CanAccess = isSubscriptionActive &&
                                (frame.RequiresSubscription == "pro" && (userTier == "pro" || userTier == "premium") ||
                                 frame.RequiresSubscription == "premium" && userTier == "premium");
                        }
                        else
                        {
                            frame.CanAccess = frame.PriceCents == 0;
                        }
                    }

                    return frames;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"GetProfileFrames error: {response.StatusCode} - {error}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetProfileFrames error: {ex.Message}");
            }

            return new List<ProfileFrame>();
        }

        /// <summary>
        /// Purchase a profile frame
        /// </summary>
        public async Task<bool> PurchaseFrameAsync(string frameId)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var payload = new Dictionary<string, string>
                {
                    ["item_type"] = "frame",
                    ["item_id"] = frameId
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(payload),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.FunctionsUrl}/purchase-item");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<PurchaseResult>(json);
                    return result?.Success ?? false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"PurchaseFrame error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Set the user's active profile frame
        /// </summary>
        public async Task<bool> SetActiveFrameAsync(string frameId)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var content = new StringContent(
                    JsonConvert.SerializeObject(new { p_frame_id = frameId }),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/set_active_frame");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<bool>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SetActiveFrame error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Get all available dashboard widgets
        /// </summary>
        public async Task<List<DashboardWidget>> GetAvailableWidgetsAsync()
        {
            // Ensure token is valid before making request
            if (!await EnsureValidTokenAsync())
            {
                return new List<DashboardWidget>();
            }

            try
            {
                LogToFile("GetAvailableWidgets: Fetching widgets from store_widgets table");
                // Query store_widgets table directly - filter by is_active=true
                using var request = new HttpRequestMessage(HttpMethod.Get, $"{SupabaseConfig.RestUrl}/store_widgets?select=*&is_active=eq.true&order=sort_order.asc,price_cents.asc,name.asc");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession!.AccessToken);

                var response = await _httpClient.SendAsync(request);
                LogToFile($"GetAvailableWidgets: Status {response.StatusCode}");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var widgets = JsonConvert.DeserializeObject<List<DashboardWidget>>(json) ?? new List<DashboardWidget>();

                    // Get user's owned widgets from user_widgets table
                    var ownedWidgetIds = await GetUserOwnedWidgetIdsAsync();

                    // Determine access and ownership for each widget
                    var userTier = _currentProfile?.SubscriptionTier ?? "free";
                    var isSubscriptionActive = _currentProfile?.IsSubscriptionActive ?? false;

                    foreach (var widget in widgets)
                    {
                        widget.IsOwned = widget.PriceCents == 0 || ownedWidgetIds.Contains(widget.Id);

                        // Determine if user can access based on subscription
                        if (widget.IsOwned)
                        {
                            widget.CanAccess = true;
                        }
                        else if (!string.IsNullOrEmpty(widget.RequiresSubscription))
                        {
                            widget.CanAccess = isSubscriptionActive &&
                                (widget.RequiresSubscription == "pro" && (userTier == "pro" || userTier == "premium") ||
                                 widget.RequiresSubscription == "premium" && userTier == "premium");
                        }
                        else
                        {
                            widget.CanAccess = widget.PriceCents == 0;
                        }
                    }

                    return widgets;
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"GetAvailableWidgets error: {response.StatusCode} - {error}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetAvailableWidgets error: {ex.Message}");
            }

            return new List<DashboardWidget>();
        }

        /// <summary>
        /// Purchase a dashboard widget
        /// </summary>
        public async Task<bool> PurchaseWidgetAsync(string widgetId)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var payload = new Dictionary<string, string>
                {
                    ["item_type"] = "widget",
                    ["item_id"] = widgetId
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(payload),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.FunctionsUrl}/purchase-item");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<PurchaseResult>(json);
                    return result?.Success ?? false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"PurchaseWidget error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Get the user's dashboard widget configuration
        /// </summary>
        public async Task<List<UserDashboardWidget>> GetUserDashboardAsync()
        {
            if (_currentSession?.User?.Id == null) return new List<UserDashboardWidget>();

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/user_dashboard_widgets?user_id=eq.{_currentSession.User.Id}&select=*,widget:store_widgets(*)&order=pos_y.asc,pos_x.asc");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<UserDashboardWidget>>(json) ?? new List<UserDashboardWidget>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetUserDashboard error: {ex.Message}");
            }

            return new List<UserDashboardWidget>();
        }

        /// <summary>
        /// Add a widget to the user's dashboard
        /// </summary>
        public async Task<bool> AddWidgetToDashboardAsync(string widgetId, int posX, int posY)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var widgetData = new Dictionary<string, object>
                {
                    ["user_id"] = _currentSession.User.Id,
                    ["widget_id"] = widgetId,
                    ["pos_x"] = posX,
                    ["pos_y"] = posY
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(widgetData),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/user_dashboard_widgets");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;
                request.Headers.Add("Prefer", "return=representation");

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"AddWidgetToDashboard error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Update a widget's position and size on the dashboard
        /// </summary>
        public async Task<bool> UpdateWidgetPositionAsync(string userWidgetId, int posX, int posY, int width, int height)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var updates = new Dictionary<string, object>
                {
                    ["pos_x"] = posX,
                    ["pos_y"] = posY,
                    ["width"] = width,
                    ["height"] = height,
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/user_dashboard_widgets?id=eq.{userWidgetId}&user_id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateWidgetPosition error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Remove a widget from the user's dashboard
        /// </summary>
        public async Task<bool> RemoveWidgetFromDashboardAsync(string userWidgetId)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Delete,
                    $"{SupabaseConfig.RestUrl}/user_dashboard_widgets?id=eq.{userWidgetId}&user_id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RemoveWidgetFromDashboard error: {ex.Message}");
            }

            return false;
        }

        #endregion

        #region Account Management

        /// <summary>
        /// Get all active sessions for the current user
        /// </summary>
        public async Task<List<ActiveSession>> GetActiveSessionsAsync()
        {
            if (_currentSession?.User?.Id == null) return new List<ActiveSession>();

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"{SupabaseConfig.FunctionsUrl}/get-active-sessions");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<ActiveSession>>(json) ?? new List<ActiveSession>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetActiveSessions error: {ex.Message}");
            }

            return new List<ActiveSession>();
        }

        /// <summary>
        /// Revoke a specific session
        /// </summary>
        public async Task<bool> RevokeSessionAsync(string sessionId)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var payload = new Dictionary<string, string>
                {
                    ["session_id"] = sessionId
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(payload),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.FunctionsUrl}/revoke-session");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RevokeSession error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Revoke all sessions except the current one
        /// </summary>
        public async Task<bool> RevokeAllOtherSessionsAsync()
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var content = new StringContent("{}", Encoding.UTF8, "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.FunctionsUrl}/revoke-all-other-sessions");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RevokeAllOtherSessions error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Get the user's login history
        /// </summary>
        public async Task<List<LoginHistoryEntry>> GetLoginHistoryAsync(int limit = 20)
        {
            if (_currentSession?.User?.Id == null) return new List<LoginHistoryEntry>();

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/login_history?user_id=eq.{_currentSession.User.Id}&order=created_at.desc&limit={limit}");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<LoginHistoryEntry>>(json) ?? new List<LoginHistoryEntry>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetLoginHistory error: {ex.Message}");
            }

            return new List<LoginHistoryEntry>();
        }

        /// <summary>
        /// Request account deletion
        /// </summary>
        public async Task<DeletionRequest?> RequestAccountDeletionAsync(string reason)
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                var payload = new Dictionary<string, string>
                {
                    ["reason"] = reason
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(payload),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.FunctionsUrl}/request-account-deletion");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<DeletionRequest>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RequestAccountDeletion error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Cancel a pending account deletion request
        /// </summary>
        public async Task<bool> CancelAccountDeletionAsync()
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var content = new StringContent("{}", Encoding.UTF8, "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.FunctionsUrl}/cancel-account-deletion");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CancelAccountDeletion error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Get the current account deletion status
        /// </summary>
        public async Task<DeletionRequest?> GetDeletionStatusAsync()
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/deletion_requests?user_id=eq.{_currentSession.User.Id}&status=eq.pending&order=created_at.desc&limit=1");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var requests = JsonConvert.DeserializeObject<List<DeletionRequest>>(json);
                    return requests?.Count > 0 ? requests[0] : null;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetDeletionStatus error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Request a data export
        /// </summary>
        public async Task<DataExportRequest?> RequestDataExportAsync()
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                var content = new StringContent("{}", Encoding.UTF8, "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.FunctionsUrl}/request-data-export");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<DataExportRequest>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RequestDataExport error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Get the user's profile completeness percentage
        /// </summary>
        public async Task<int> GetProfileCompletenessAsync()
        {
            if (_currentSession?.User?.Id == null) return 0;

            try
            {
                var content = new StringContent("{}", Encoding.UTF8, "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/get_profile_completeness");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<int>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetProfileCompleteness error: {ex.Message}");
            }

            return 0;
        }

        #endregion

        #region Settings

        /// <summary>
        /// Get the user's notification preferences
        /// </summary>
        public async Task<NotificationPreferences?> GetNotificationPreferencesAsync()
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/notification_preferences?user_id=eq.{_currentSession.User.Id}&select=*");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var prefs = JsonConvert.DeserializeObject<List<NotificationPreferences>>(json);
                    return prefs?.Count > 0 ? prefs[0] : null;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetNotificationPreferences error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Update the user's notification preferences
        /// </summary>
        public async Task<bool> UpdateNotificationPreferencesAsync(NotificationPreferences prefs)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var updates = new Dictionary<string, object>
                {
                    ["email_marketing"] = prefs.EmailMarketing,
                    ["email_product_updates"] = prefs.EmailProductUpdates,
                    ["email_security_alerts"] = prefs.EmailSecurityAlerts,
                    ["push_enabled"] = prefs.PushEnabled,
                    ["push_game_updates"] = prefs.PushGameUpdates,
                    ["push_friend_activity"] = prefs.PushFriendActivity,
                    ["push_achievements"] = prefs.PushAchievements,
                    ["push_promotions"] = prefs.PushPromotions,
                    ["in_app_notifications"] = prefs.InAppNotifications,
                    ["sound_enabled"] = prefs.SoundEnabled,
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/notification_preferences?user_id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateNotificationPreferences error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Get the user's privacy settings
        /// </summary>
        public async Task<PrivacySettings?> GetPrivacySettingsAsync()
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/privacy_settings?user_id=eq.{_currentSession.User.Id}&select=*");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var settings = JsonConvert.DeserializeObject<List<PrivacySettings>>(json);
                    return settings?.Count > 0 ? settings[0] : null;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetPrivacySettings error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Update the user's privacy settings
        /// </summary>
        public async Task<bool> UpdatePrivacySettingsAsync(PrivacySettings settings)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var updates = new Dictionary<string, object>
                {
                    ["profile_visibility"] = settings.ProfileVisibility,
                    ["show_online_status"] = settings.ShowOnlineStatus,
                    ["show_activity"] = settings.ShowActivity,
                    ["show_game_library"] = settings.ShowGameLibrary,
                    ["show_achievements"] = settings.ShowAchievements,
                    ["allow_friend_requests"] = settings.AllowFriendRequests,
                    ["allow_messages"] = settings.AllowMessages,
                    ["show_in_search"] = settings.ShowInSearch,
                    ["data_collection_consent"] = settings.DataCollectionConsent,
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/privacy_settings?user_id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdatePrivacySettings error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Get the user's accessibility settings
        /// </summary>
        public async Task<AccessibilitySettings?> GetAccessibilitySettingsAsync()
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/accessibility_settings?user_id=eq.{_currentSession.User.Id}&select=*");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var settings = JsonConvert.DeserializeObject<List<AccessibilitySettings>>(json);
                    return settings?.Count > 0 ? settings[0] : null;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetAccessibilitySettings error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Update the user's accessibility settings
        /// </summary>
        public async Task<bool> UpdateAccessibilitySettingsAsync(AccessibilitySettings settings)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var updates = new Dictionary<string, object?>
                {
                    ["high_contrast"] = settings.HighContrast,
                    ["reduce_motion"] = settings.ReduceMotion,
                    ["reduce_transparency"] = settings.ReduceTransparency,
                    ["font_size"] = settings.FontSize,
                    ["screen_reader_optimized"] = settings.ScreenReaderOptimized,
                    ["keyboard_navigation"] = settings.KeyboardNavigation,
                    ["color_blind_mode"] = settings.ColorBlindMode,
                    ["updated_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/accessibility_settings?user_id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateAccessibilitySettings error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Get all linked external accounts
        /// </summary>
        public async Task<List<LinkedAccount>> GetLinkedAccountsAsync()
        {
            if (_currentSession?.User?.Id == null) return new List<LinkedAccount>();

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/linked_accounts?user_id=eq.{_currentSession.User.Id}&order=linked_at.desc");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<LinkedAccount>>(json) ?? new List<LinkedAccount>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetLinkedAccounts error: {ex.Message}");
            }

            return new List<LinkedAccount>();
        }

        /// <summary>
        /// Unlink an external account
        /// </summary>
        public async Task<bool> UnlinkAccountAsync(string linkedAccountId)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Delete,
                    $"{SupabaseConfig.RestUrl}/linked_accounts?id=eq.{linkedAccountId}&user_id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UnlinkAccount error: {ex.Message}");
            }

            return false;
        }

        #endregion

        #region Session Storage

        private const string SessionFileName = "session.json";

        private string GetSessionFilePath()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var omniaFolder = System.IO.Path.Combine(appData, "OMNIA");
            System.IO.Directory.CreateDirectory(omniaFolder);
            return System.IO.Path.Combine(omniaFolder, SessionFileName);
        }

        private void SaveSessionToStorage()
        {
            try
            {
                var path = GetSessionFilePath();
                if (_currentSession != null)
                {
                    var json = JsonConvert.SerializeObject(_currentSession);
                    // Encrypt with Windows DPAPI (user-specific encryption)
                    var plainBytes = Encoding.UTF8.GetBytes(json);
                    var encryptedBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.CurrentUser);
                    System.IO.File.WriteAllBytes(path, encryptedBytes);
                }
                else if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SaveSession error: {ex.Message}");
            }
        }

        private void LoadSessionFromStorage()
        {
            try
            {
                var path = GetSessionFilePath();
                if (System.IO.File.Exists(path))
                {
                    // Decrypt with Windows DPAPI
                    var encryptedBytes = System.IO.File.ReadAllBytes(path);
                    var plainBytes = ProtectedData.Unprotect(encryptedBytes, null, DataProtectionScope.CurrentUser);
                    var json = Encoding.UTF8.GetString(plainBytes);

                    var session = JsonConvert.DeserializeObject<AuthSession>(json);
                    if (session != null && !session.IsExpired)
                    {
                        _currentSession = session;
                        _httpClient.DefaultRequestHeaders.Authorization =
                            new AuthenticationHeaderValue("Bearer", session.AccessToken);
                        // Load profile in background
                        _ = LoadProfileAsync();
                    }
                    else if (session != null)
                    {
                        // Try to refresh expired session
                        _currentSession = session;
                        _ = RefreshSessionAsync();
                    }
                }
            }
            catch (CryptographicException)
            {
                // Session file corrupted or from different user, delete it
                try
                {
                    var path = GetSessionFilePath();
                    if (System.IO.File.Exists(path))
                        System.IO.File.Delete(path);
                }
                catch { }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"LoadSession error: {ex.Message}");
            }
        }

        #endregion

        #region User Settings

        /// <summary>
        /// Get user settings from the database
        /// </summary>
        public async Task<UserSettings?> GetUserSettingsAsync()
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                var response = await _httpClient.GetAsync(
                    $"{SupabaseConfig.RestUrl}/user_settings?user_id=eq.{_currentSession.User.Id}");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var settings = JsonConvert.DeserializeObject<List<UserSettings>>(json);
                    return settings?.FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetUserSettings error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Update a single user setting
        /// </summary>
        public async Task<bool> UpdateUserSettingAsync(string key, object value)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                var updates = new Dictionary<string, object> { [key] = value };

                var content = new StringContent(
                    JsonConvert.SerializeObject(updates),
                    Encoding.UTF8,
                    "application/json");

                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"{SupabaseConfig.RestUrl}/user_settings?user_id=eq.{_currentSession.User.Id}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateUserSetting error: {ex.Message}");
            }

            return false;
        }

        #endregion

        #region Notifications

        /// <summary>
        /// Get user notifications from the notifications table
        /// </summary>
        public async Task<List<Notification>> GetNotificationsAsync(int limit = 50, bool unreadOnly = false)
        {
            if (_currentSession?.User?.Id == null) return new List<Notification>();

            try
            {
                if (!await EnsureValidTokenAsync()) return new List<Notification>();

                var query = $"{SupabaseConfig.RestUrl}/notifications?user_id=eq.{_currentSession.User.Id}&is_dismissed=eq.false&order=created_at.desc&limit={limit}";

                if (unreadOnly)
                {
                    query += "&is_read=eq.false";
                }

                using var request = new HttpRequestMessage(HttpMethod.Get, query);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<Notification>>(json) ?? new List<Notification>();
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"GetNotifications error: {error}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetNotifications error: {ex.Message}");
            }

            return new List<Notification>();
        }

        /// <summary>
        /// Get unread notification count using RPC function
        /// </summary>
        public async Task<int> GetUnreadNotificationCountAsync()
        {
            if (_currentSession?.User?.Id == null) return 0;

            try
            {
                if (!await EnsureValidTokenAsync()) return 0;

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/get_unread_notification_count");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    if (int.TryParse(json, out int count))
                    {
                        return count;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetUnreadNotificationCount error: {ex.Message}");
            }

            return 0;
        }

        /// <summary>
        /// Mark specific notifications as read using RPC function
        /// </summary>
        public async Task<bool> MarkNotificationsAsReadAsync(List<string> notificationIds)
        {
            if (_currentSession?.User?.Id == null || notificationIds.Count == 0) return false;

            try
            {
                if (!await EnsureValidTokenAsync()) return false;

                var payload = new { notification_ids = notificationIds };

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/mark_notifications_read");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"MarkNotificationsAsRead error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Mark all notifications as read using RPC function
        /// </summary>
        public async Task<bool> MarkAllNotificationsReadAsync()
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                if (!await EnsureValidTokenAsync()) return false;

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/mark_all_notifications_read");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = new StringContent("{}", Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"MarkAllNotificationsRead error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Dismiss a notification (hide it from the list)
        /// </summary>
        public async Task<bool> DismissNotificationAsync(string notificationId)
        {
            if (_currentSession?.User?.Id == null || string.IsNullOrEmpty(notificationId)) return false;

            try
            {
                if (!await EnsureValidTokenAsync()) return false;

                var payload = new { notification_id = notificationId };

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/rpc/dismiss_notification");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"DismissNotification error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Create a local notification (for system events)
        /// </summary>
        public async Task<bool> CreateNotificationAsync(string type, string title, string message, string? actionUrl = null, string priority = "normal")
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                if (!await EnsureValidTokenAsync()) return false;

                var notification = new Dictionary<string, object?>
                {
                    ["user_id"] = _currentSession.User.Id,
                    ["type"] = type,
                    ["title"] = title,
                    ["message"] = message,
                    ["action_url"] = actionUrl,
                    ["priority"] = priority,
                    ["is_read"] = false,
                    ["is_dismissed"] = false,
                    ["created_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(JsonConvert.SerializeObject(notification), Encoding.UTF8, "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/notifications");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CreateNotification error: {ex.Message}");
            }

            return false;
        }

        #endregion

        #region Driver Updates

        /// <summary>
        /// Get latest driver version for a vendor from the backend
        /// </summary>
        public async Task<DriverVersion?> GetLatestDriverVersionAsync(string vendor)
        {
            try
            {
                // Public endpoint - no auth required
                var query = $"{SupabaseConfig.RestUrl}/driver_versions?vendor=eq.{vendor.ToLower()}&is_latest=eq.true&select=*&limit=1";

                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var versions = JsonConvert.DeserializeObject<List<DriverVersion>>(json);
                    return versions?.FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetLatestDriverVersion error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Get all software from the software catalog
        /// </summary>
        public async Task<List<CatalogSoftware>> GetSoftwareCatalogAsync()
        {
            try
            {
                var query = $"{SupabaseConfig.RestUrl}/software_catalog?select=*&order=name";
                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<CatalogSoftware>>(json) ?? new List<CatalogSoftware>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetSoftwareCatalog error: {ex.Message}");
            }

            return new List<CatalogSoftware>();
        }

        /// <summary>
        /// Get software by vendor name (e.g., "logitech", "razer", "corsair")
        /// </summary>
        public async Task<List<CatalogSoftware>> GetSoftwareByVendorAsync(string vendor)
        {
            try
            {
                var query = $"{SupabaseConfig.RestUrl}/software_catalog?vendor=ilike.%{vendor}%&select=*";
                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<CatalogSoftware>>(json) ?? new List<CatalogSoftware>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetSoftwareByVendor error: {ex.Message}");
            }

            return new List<CatalogSoftware>();
        }

        /// <summary>
        /// Get software by category (e.g., "peripheral_software", "streaming_software")
        /// </summary>
        public async Task<List<CatalogSoftware>> GetSoftwareByCategoryAsync(string category)
        {
            try
            {
                var query = $"{SupabaseConfig.RestUrl}/software_catalog?category=eq.{category}&select=*";
                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<CatalogSoftware>>(json) ?? new List<CatalogSoftware>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetSoftwareByCategory error: {ex.Message}");
            }

            return new List<CatalogSoftware>();
        }

        /// <summary>
        /// Get full device catalog with all devices
        /// </summary>
        public async Task<List<CatalogDevice>> GetDeviceCatalogAsync()
        {
            try
            {
                var query = $"{SupabaseConfig.RestUrl}/device_catalog?select=*&order=brand,model_name";
                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<CatalogDevice>>(json) ?? new List<CatalogDevice>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetDeviceCatalog error: {ex.Message}");
            }

            return new List<CatalogDevice>();
        }

        /// <summary>
        /// Get all driver versions for a vendor
        /// </summary>
        public async Task<List<DriverVersion>> GetDriverVersionsAsync(string vendor)
        {
            try
            {
                var query = $"{SupabaseConfig.RestUrl}/driver_versions?vendor=eq.{vendor.ToLower()}&order=version_numeric.desc&limit=20";
                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<DriverVersion>>(json) ?? new List<DriverVersion>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetDriverVersions error: {ex.Message}");
            }

            return new List<DriverVersion>();
        }

        /// <summary>
        /// Get device catalog entry by vendor ID and product ID
        /// </summary>
        public async Task<DeviceCatalogEntry?> GetDeviceCatalogEntryAsync(string vendorId, string productId)
        {
            try
            {
                // Public endpoint
                var query = $"{SupabaseConfig.RestUrl}/device_catalog?vendor_id=eq.{vendorId}&product_id=eq.{productId}&select=*&limit=1";

                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var entries = JsonConvert.DeserializeObject<List<DeviceCatalogEntry>>(json);
                    return entries?.FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetDeviceCatalogEntry error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Get vendor info by vendor ID
        /// </summary>
        public async Task<VendorInfo?> GetVendorInfoAsync(string vendorId)
        {
            try
            {
                var query = $"{SupabaseConfig.RestUrl}/vendor_lookup?vendor_id=eq.{vendorId}&select=*&limit=1";

                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var vendors = JsonConvert.DeserializeObject<List<VendorInfo>>(json);
                    return vendors?.FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetVendorInfo error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Enrich an AccessoryInfo with data from the device catalog
        /// </summary>
        public async Task<bool> EnrichAccessoryFromCatalogAsync(AccessoryInfo accessory)
        {
            if (string.IsNullOrEmpty(accessory.VendorId) || string.IsNullOrEmpty(accessory.ProductId))
                return false;

            try
            {
                var catalogEntry = await GetDeviceCatalogEntryAsync(accessory.VendorId, accessory.ProductId);

                if (catalogEntry != null)
                {
                    // Enrich with catalog data
                    if (!string.IsNullOrEmpty(catalogEntry.ModelName))
                        accessory.ModelName = catalogEntry.ModelName;

                    if (!string.IsNullOrEmpty(catalogEntry.BrandDisplayName))
                        accessory.Manufacturer = catalogEntry.BrandDisplayName;

                    accessory.SoftwareName = catalogEntry.SoftwareName;
                    accessory.SoftwareDownloadUrl = catalogEntry.SoftwareDownloadUrl;
                    accessory.HasRgb = catalogEntry.HasRgb;
                    accessory.IsWireless = catalogEntry.IsWireless;
                    accessory.HasBattery = catalogEntry.HasBattery;
                    accessory.ImageUrl = catalogEntry.ImageUrl;
                    accessory.IsEnrichedFromCatalog = true;

                    // Update type from catalog category if more specific
                    if (!string.IsNullOrEmpty(catalogEntry.Category))
                    {
                        accessory.Type = catalogEntry.Category.ToLower() switch
                        {
                            "mouse" => AccessoryType.Mouse,
                            "keyboard" => AccessoryType.Keyboard,
                            "headset" => AccessoryType.Headset,
                            "controller" => AccessoryType.Controller,
                            "webcam" => AccessoryType.Webcam,
                            "microphone" => AccessoryType.Microphone,
                            "stream_deck" => AccessoryType.StreamDeck,
                            _ => accessory.Type
                        };
                    }

                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"EnrichAccessoryFromCatalog error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Enrich multiple accessories from the device catalog in parallel
        /// </summary>
        public async Task EnrichAccessoriesFromCatalogAsync(IEnumerable<AccessoryInfo> accessories)
        {
            var tasks = accessories
                .Where(a => !string.IsNullOrEmpty(a.VendorId) && !string.IsNullOrEmpty(a.ProductId))
                .Select(a => EnrichAccessoryFromCatalogAsync(a));

            await Task.WhenAll(tasks);
        }

        #endregion

        #region App Updates

        /// <summary>
        /// Get the latest app version from Supabase
        /// </summary>
        public async Task<AppVersion?> GetLatestAppVersionAsync()
        {
            try
            {
                // Public endpoint - no auth required
                var query = $"{SupabaseConfig.RestUrl}/app_versions?order=released_at.desc&limit=1";

                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var versions = JsonConvert.DeserializeObject<List<AppVersion>>(json);
                    return versions?.FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetLatestAppVersion error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Check if an update is available for the app
        /// </summary>
        public async Task<UpdateCheckResult> CheckForAppUpdateAsync(string currentVersion)
        {
            var result = new UpdateCheckResult
            {
                CurrentVersion = currentVersion,
                UpdateAvailable = false
            };

            try
            {
                var latestVersion = await GetLatestAppVersionAsync();

                if (latestVersion != null)
                {
                    result.LatestVersion = latestVersion.Version;
                    result.DownloadUrl = latestVersion.DownloadUrl;
                    result.ReleaseNotes = latestVersion.ReleaseNotes;
                    result.IsRequired = latestVersion.IsRequired;

                    // Compare versions
                    if (System.Version.TryParse(currentVersion, out var current) &&
                        latestVersion.ParsedVersion != null)
                    {
                        result.UpdateAvailable = latestVersion.ParsedVersion > current;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CheckForAppUpdate error: {ex.Message}");
                result.ErrorMessage = ex.Message;
            }

            return result;
        }

        /// <summary>
        /// Get all driver versions for a vendor (for driver history/selection)
        /// </summary>
        public async Task<List<DriverVersion>> GetDriverVersionsAsync(string vendor, bool stableOnly = true)
        {
            try
            {
                var query = $"{SupabaseConfig.RestUrl}/driver_versions?vendor=eq.{vendor.ToLower()}&order=version_numeric.desc&limit=20";

                if (stableOnly)
                {
                    query += "&is_stable=eq.true";
                }

                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<DriverVersion>>(json) ?? new List<DriverVersion>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetDriverVersions error: {ex.Message}");
            }

            return new List<DriverVersion>();
        }

        #endregion

        #region Game Optimization

        /// <summary>
        /// Get game optimization profile by Steam App ID
        /// </summary>
        public async Task<GameOptimizationProfile?> GetGameOptimizationProfileAsync(int steamAppId)
        {
            try
            {
                var query = $"{SupabaseConfig.RestUrl}/game_optimization_profiles?steam_app_id=eq.{steamAppId}&select=*&limit=1";

                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var profiles = JsonConvert.DeserializeObject<List<GameOptimizationProfile>>(json);
                    return profiles?.FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetGameOptimizationProfile error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Get game optimization profile by game name
        /// </summary>
        public async Task<GameOptimizationProfile?> GetGameOptimizationProfileByNameAsync(string gameName)
        {
            try
            {
                var encodedName = Uri.EscapeDataString(gameName);
                var query = $"{SupabaseConfig.RestUrl}/game_optimization_profiles?game_name=ilike.*{encodedName}*&select=*&limit=1";

                var response = await _httpClient.GetAsync(query);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var profiles = JsonConvert.DeserializeObject<List<GameOptimizationProfile>>(json);
                    return profiles?.FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetGameOptimizationProfileByName error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Get user's applied game optimizations
        /// </summary>
        public async Task<List<UserGameOptimization>> GetUserGameOptimizationsAsync()
        {
            if (_currentSession?.User?.Id == null) return new List<UserGameOptimization>();

            try
            {
                if (!await EnsureValidTokenAsync()) return new List<UserGameOptimization>();

                using var request = new HttpRequestMessage(HttpMethod.Get,
                    $"{SupabaseConfig.RestUrl}/user_game_optimizations?user_id=eq.{_currentSession.User.Id}&reverted_at=is.null&select=*");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<List<UserGameOptimization>>(json) ?? new List<UserGameOptimization>();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetUserGameOptimizations error: {ex.Message}");
            }

            return new List<UserGameOptimization>();
        }

        /// <summary>
        /// Record a game optimization being applied
        /// </summary>
        public async Task<bool> RecordGameOptimizationAsync(string profileId, string tierApplied, Dictionary<string, object>? originalSettings)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                if (!await EnsureValidTokenAsync()) return false;

                var optimization = new Dictionary<string, object?>
                {
                    ["user_id"] = _currentSession.User.Id,
                    ["profile_id"] = profileId,
                    ["tier_applied"] = tierApplied,
                    ["original_settings"] = originalSettings != null ? JsonConvert.SerializeObject(originalSettings) : null,
                    ["applied_at"] = DateTime.UtcNow.ToString("o")
                };

                var content = new StringContent(JsonConvert.SerializeObject(optimization), Encoding.UTF8, "application/json");

                using var request = new HttpRequestMessage(HttpMethod.Post, $"{SupabaseConfig.RestUrl}/user_game_optimizations");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = content;

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RecordGameOptimization error: {ex.Message}");
            }

            return false;
        }

        #endregion

        #region Security & Account

        /// <summary>
        /// Send a password reset email to the current user
        /// </summary>
        public async Task<bool> SendPasswordResetEmailAsync()
        {
            if (_currentSession?.User?.Email == null) return false;

            try
            {
                var payload = new { email = _currentSession.User.Email };

                var content = new StringContent(
                    JsonConvert.SerializeObject(payload),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.PostAsync(
                    $"{SupabaseConfig.AuthUrl}/recover",
                    content);

                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SendPasswordResetEmail error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Initialize 2FA setup and get QR code data
        /// </summary>
        public async Task<TwoFactorSetup?> Setup2FAAsync()
        {
            if (_currentSession?.User?.Id == null) return null;

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    $"{SupabaseConfig.AuthUrl}/factors");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = new StringContent(
                    JsonConvert.SerializeObject(new { factor_type = "totp", friendly_name = "OMNIA Authenticator" }),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonConvert.DeserializeObject<TwoFactorSetup>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Setup2FA error: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Delete the current user's account
        /// </summary>
        public async Task<bool> DeleteAccountAsync()
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                // Call edge function to handle account deletion
                var response = await _httpClient.PostAsync(
                    $"{SupabaseConfig.FunctionsUrl}/delete-account",
                    new StringContent("{}", Encoding.UTF8, "application/json"));

                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"DeleteAccount error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Verify 2FA code and complete enrollment
        /// </summary>
        public async Task<bool> Verify2FAAsync(string factorId, string code)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    $"{SupabaseConfig.AuthUrl}/factors/{factorId}/verify");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);
                request.Content = new StringContent(
                    JsonConvert.SerializeObject(new { code }),
                    Encoding.UTF8,
                    "application/json");

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Verify2FA error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Revoke all sessions except the current one
        /// </summary>
        public async Task<bool> RevokeAllSessionsAsync()
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                // Delete all sessions except current from user_sessions table
                using var request = new HttpRequestMessage(
                    HttpMethod.Delete,
                    $"{SupabaseConfig.RestUrl}/user_sessions?user_id=eq.{_currentSession.User.Id}&id=neq.{_currentSessionId}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RevokeAllSessions error: {ex.Message}");
            }

            return false;
        }

        /// <summary>
        /// Disable 2FA for the current user
        /// </summary>
        public async Task<bool> Disable2FAAsync(string factorId)
        {
            if (_currentSession?.User?.Id == null) return false;

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Delete,
                    $"{SupabaseConfig.AuthUrl}/factors/{factorId}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _currentSession.AccessToken);

                var response = await _httpClient.SendAsync(request);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Disable2FA error: {ex.Message}");
            }

            return false;
        }

        #endregion

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;
            _httpClient.Dispose();
        }
    }
}
