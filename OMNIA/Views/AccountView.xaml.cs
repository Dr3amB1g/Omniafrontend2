using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using OMNIA.Models;
using OMNIA.Services;

namespace OMNIA.Views
{
    public partial class AccountView : Page
    {
        private readonly SupabaseService _supabase;
        private bool _isSignUpMode = false;
        private bool _isLoading = false;

        public AccountView()
        {
            InitializeComponent();
            _supabase = App.SupabaseService;

            _supabase.SessionChanged += OnSessionChanged;
            _supabase.ProfileChanged += OnProfileChanged;

            // Unsubscribe when page is unloaded to prevent memory leaks
            this.Unloaded += AccountView_Unloaded;

            UpdateUIForAuthState();
        }

        private void AccountView_Unloaded(object sender, RoutedEventArgs e)
        {
            // Clean up event subscriptions to prevent memory leaks
            _supabase.SessionChanged -= OnSessionChanged;
            _supabase.ProfileChanged -= OnProfileChanged;
        }

        private void OnSessionChanged(object? sender, AuthSession? session)
        {
            Dispatcher.Invoke(() => UpdateUIForAuthState());
        }

        private void OnProfileChanged(object? sender, UserProfile? profile)
        {
            Dispatcher.Invoke(() => UpdateProfileUI(profile));
        }

        private void UpdateUIForAuthState()
        {
            if (_supabase.IsAuthenticated)
            {
                LoginPanel.Visibility = Visibility.Collapsed;
                ProfilePanel.Visibility = Visibility.Visible;
                UpdateProfileUI(_supabase.CurrentProfile);
                LoadExtendedProfileData();
            }
            else
            {
                LoginPanel.Visibility = Visibility.Visible;
                ProfilePanel.Visibility = Visibility.Collapsed;
            }
        }

        private async void LoadExtendedProfileData()
        {
            try
            {
                // Load profile completeness
                var completeness = await _supabase.GetProfileCompletenessAsync();
                UpdateCompleteness(completeness);

                // Load extended profile
                var extended = await _supabase.GetExtendedProfileAsync();
                if (extended != null)
                {
                    // Load banner image if exists
                    if (!string.IsNullOrEmpty(extended.BannerUrl))
                    {
                        try
                        {
                            var bitmap = new BitmapImage(new Uri(extended.BannerUrl));
                            BannerBorder.Background = new ImageBrush(bitmap) { Stretch = Stretch.UniformToFill };
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Error loading banner: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading extended profile: {ex.Message}");
            }
            finally
            {
                ProfileLoadingPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateCompleteness(int percent)
        {
            CompletenessPercent.Text = $"{percent}%";
            CompletenessBar.Width = new GridLength(percent, GridUnitType.Star).Value;

            // Update tip based on what's missing
            if (percent < 100)
            {
                var profile = _supabase.CurrentProfile;
                if (string.IsNullOrEmpty(profile?.AvatarUrl))
                    CompletenessTip.Text = "Add a profile picture";
                else
                    CompletenessTip.Text = "Your profile is almost complete!";
            }
            else
            {
                CompletenessTip.Text = "Your profile is complete!";
            }
        }

        private void UpdateProfileUI(UserProfile? profile)
        {
            var user = _supabase.CurrentUser;
            var email = user?.Email ?? "Unknown";

            ProfileEmailText.Text = email;

            if (profile != null)
            {
                ProfileNameText.Text = profile.DisplayNameOrUsername;
                DisplayNameBox.Text = profile.DisplayName ?? "";
                UsernameBox.Text = profile.Username ?? "";
                UsernameText.Text = !string.IsNullOrEmpty(profile.Username) ? $"@{profile.Username}" : "";
                MemberSinceText.Text = $"Member since {profile.CreatedAt:MMMM d, yyyy}";

                // Avatar
                var initial = !string.IsNullOrEmpty(profile.DisplayName) ? profile.DisplayName[0].ToString().ToUpper() :
                              !string.IsNullOrEmpty(profile.Username) ? profile.Username[0].ToString().ToUpper() :
                              email[0].ToString().ToUpper();
                AvatarInitial.Text = initial;

                // Load avatar image if exists
                if (!string.IsNullOrEmpty(profile.AvatarUrl))
                {
                    try
                    {
                        var bitmap = new BitmapImage(new Uri(profile.AvatarUrl));
                        AvatarBorder.Background = new ImageBrush(bitmap) { Stretch = Stretch.UniformToFill };
                        AvatarInitial.Visibility = Visibility.Collapsed;
                    }
                    catch { /* Keep initial */ }
                }

                // Subscription
                if (profile.IsSubscriptionActive)
                {
                    SubscriptionText.Text = profile.SubscriptionTier.ToUpper();
                    FreeUserPanel.Visibility = Visibility.Collapsed;
                    ProUserPanel.Visibility = Visibility.Visible;
                    PlanNameText.Text = profile.SubscriptionTier == "premium" ? "Premium" : "Pro";
                    ExpiresText.Text = profile.SubscriptionExpiresAt.HasValue
                        ? $"Expires: {profile.SubscriptionExpiresAt.Value:MMMM d, yyyy}"
                        : "Expires: Never";
                }
                else
                {
                    SubscriptionText.Text = "FREE";
                    FreeUserPanel.Visibility = Visibility.Visible;
                    ProUserPanel.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                ProfileNameText.Text = email.Split('@')[0];
                AvatarInitial.Text = email[0].ToString().ToUpper();
                UsernameText.Text = "";
                SubscriptionText.Text = "FREE";
            }
        }

        #region Authentication

        private async void PrimaryButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;

            var email = EmailBox.Text.Trim();
            var password = PasswordBox.Password;

            if (string.IsNullOrEmpty(email) || !email.Contains("@"))
            {
                ShowError("Please enter a valid email address.");
                return;
            }

            if (string.IsNullOrEmpty(password) || password.Length < 12)
            {
                ShowError("Password must be at least 12 characters.");
                return;
            }

            if (_isSignUpMode)
            {
                bool hasUpper = false, hasLower = false, hasDigit = false, hasSpecial = false;
                foreach (char c in password)
                {
                    if (char.IsUpper(c)) hasUpper = true;
                    else if (char.IsLower(c)) hasLower = true;
                    else if (char.IsDigit(c)) hasDigit = true;
                    else if (!char.IsLetterOrDigit(c)) hasSpecial = true;
                }

                if (!hasUpper || !hasLower || !hasDigit || !hasSpecial)
                {
                    ShowError("Password must contain uppercase, lowercase, number, and special character.");
                    return;
                }

                var confirmPassword = ConfirmPasswordBox.Password;
                if (password != confirmPassword)
                {
                    ShowError("Passwords do not match.");
                    return;
                }
            }

            SetLoading(true);
            HideMessages();

            try
            {
                AuthResponse result = _isSignUpMode
                    ? await _supabase.SignUpAsync(email, password)
                    : await _supabase.SignInAsync(email, password);

                if (result.Success)
                {
                    if (result.Session != null)
                    {
                        ClearForm();
                    }
                    else if (!string.IsNullOrEmpty(result.ErrorMessage))
                    {
                        ShowSuccess(result.ErrorMessage);
                    }
                }
                else
                {
                    ShowError(result.ErrorMessage ?? "Authentication failed");
                }
            }
            catch (Exception ex)
            {
                ShowError($"An error occurred: {ex.Message}");
            }
            finally
            {
                SetLoading(false);
            }
        }

        private async void ForgotPassword_Click(object sender, MouseButtonEventArgs e)
        {
            var email = EmailBox.Text.Trim();

            if (string.IsNullOrEmpty(email) || !email.Contains("@"))
            {
                ShowError("Please enter your email address first.");
                return;
            }

            SetLoading(true);
            HideMessages();

            try
            {
                var result = await _supabase.ResetPasswordAsync(email);
                if (result.Success)
                {
                    ShowSuccess(result.ErrorMessage ?? "Password reset email sent!");
                }
                else
                {
                    ShowError(result.ErrorMessage ?? "Failed to send reset email");
                }
            }
            finally
            {
                SetLoading(false);
            }
        }

        private void ToggleAuthMode_Click(object sender, MouseButtonEventArgs e)
        {
            _isSignUpMode = !_isSignUpMode;
            HideMessages();

            if (_isSignUpMode)
            {
                AuthModeText.Text = "Create Account";
                PrimaryButton.Content = "Sign Up";
                ToggleText.Text = "Already have an account? ";
                ToggleLink.Text = "Sign In";
                ConfirmPasswordPanel.Visibility = Visibility.Visible;
                ForgotPasswordLink.Visibility = Visibility.Collapsed;
            }
            else
            {
                AuthModeText.Text = "Sign In";
                PrimaryButton.Content = "Sign In";
                ToggleText.Text = "Don't have an account? ";
                ToggleLink.Text = "Sign Up";
                ConfirmPasswordPanel.Visibility = Visibility.Collapsed;
                ForgotPasswordLink.Visibility = Visibility.Visible;
            }
        }

        private async void SignOut_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Are you sure you want to sign out?",
                "Sign Out",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                await _supabase.SignOutAsync();
            }
        }

        private async void GoogleSignIn_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;

            SetGoogleLoading(true);
            HideMessages();

            try
            {
                var result = await _supabase.SignInWithGoogleAsync();

                if (result.Success)
                {
                    ClearForm();
                }
                else
                {
                    ShowError(result.ErrorMessage ?? "Google sign-in failed");
                }
            }
            catch (Exception ex)
            {
                ShowError($"Google sign-in error: {ex.Message}");
            }
            finally
            {
                SetGoogleLoading(false);
            }
        }

        private void SetGoogleLoading(bool loading)
        {
            _isLoading = loading;
            GoogleButton.IsEnabled = !loading;
        }

        #endregion

        #region Profile Actions

        private async void SaveProfile_Click(object sender, RoutedEventArgs e)
        {
            var displayName = DisplayNameBox.Text.Trim();
            if (string.IsNullOrEmpty(displayName)) return;

            var success = await _supabase.UpdateProfileAsync(displayName: displayName);
            if (success)
            {
                MessageBox.Show("Display name updated!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Failed to update display name.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void SaveUsername_Click(object sender, RoutedEventArgs e)
        {
            var username = UsernameBox.Text.Trim();
            if (string.IsNullOrEmpty(username)) return;

            if (username.Length < 3 || username.Length > 20)
            {
                MessageBox.Show("Username must be between 3 and 20 characters.", "Invalid Username", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!System.Text.RegularExpressions.Regex.IsMatch(username, @"^[a-zA-Z0-9_]+$"))
            {
                MessageBox.Show("Username can only contain letters, numbers, and underscores.", "Invalid Username", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var reserved = new[] { "admin", "administrator", "root", "system", "omnia", "support", "help", "mod", "moderator" };
            if (Array.Exists(reserved, r => r.Equals(username, StringComparison.OrdinalIgnoreCase)))
            {
                MessageBox.Show("This username is reserved.", "Invalid Username", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var success = await _supabase.UpdateProfileAsync(username: username);
            if (success)
            {
                MessageBox.Show("Username updated!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Username may already be taken.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void UploadAvatar_Click(object sender, MouseButtonEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Image files (*.jpg;*.jpeg;*.png;*.gif)|*.jpg;*.jpeg;*.png;*.gif",
                Title = "Select Profile Picture"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var fileInfo = new FileInfo(dialog.FileName);
                    if (fileInfo.Length > 2 * 1024 * 1024)
                    {
                        MessageBox.Show("Image must be less than 2MB.", "File Too Large", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    var imageData = File.ReadAllBytes(dialog.FileName);
                    var fileName = $"avatar_{DateTime.Now.Ticks}{Path.GetExtension(dialog.FileName)}";

                    var url = await _supabase.UploadAvatarAsync(imageData, fileName);
                    if (!string.IsNullOrEmpty(url))
                    {
                        var bitmap = new BitmapImage(new Uri(dialog.FileName));
                        AvatarBorder.Background = new ImageBrush(bitmap) { Stretch = Stretch.UniformToFill };
                        AvatarInitial.Visibility = Visibility.Collapsed;
                        MessageBox.Show("Avatar uploaded!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                        var completeness = await _supabase.GetProfileCompletenessAsync();
                        UpdateCompleteness(completeness);
                    }
                    else
                    {
                        MessageBox.Show("Failed to upload avatar.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error uploading avatar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private async void EditBanner_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Image files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
                Title = "Select Banner Image"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var fileInfo = new FileInfo(dialog.FileName);
                    if (fileInfo.Length > 5 * 1024 * 1024)
                    {
                        MessageBox.Show("Banner must be less than 5MB.", "File Too Large", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    var imageData = File.ReadAllBytes(dialog.FileName);
                    var fileName = $"banner_{DateTime.Now.Ticks}{Path.GetExtension(dialog.FileName)}";

                    var success = await _supabase.UploadBannerAsync(imageData, fileName);
                    if (success)
                    {
                        var bitmap = new BitmapImage(new Uri(dialog.FileName));
                        BannerBorder.Background = new ImageBrush(bitmap) { Stretch = Stretch.UniformToFill };
                        MessageBox.Show("Banner uploaded!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Failed to upload banner.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error uploading banner: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        #endregion

        #region Quick Actions

        private void OpenStore_Click(object sender, RoutedEventArgs e)
        {
            // Navigate to store - this would need MainWindow reference
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.NavigateToPage("Store");
            }
        }

        private async void ManageSubscription_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await _supabase.OpenCustomerPortalAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open subscription portal: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void AccountSecurity_Click(object sender, RoutedEventArgs e)
        {
            // Navigate to account management
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.NavigateToPage("AccountManagement");
            }
        }

        private async void Upgrade_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await _supabase.OpenCheckoutAsync("pro_monthly");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open checkout: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        #endregion

        #region Helpers

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorBorder.Visibility = Visibility.Visible;
            SuccessBorder.Visibility = Visibility.Collapsed;
        }

        private void ShowSuccess(string message)
        {
            SuccessText.Text = message;
            SuccessBorder.Visibility = Visibility.Visible;
            ErrorBorder.Visibility = Visibility.Collapsed;
        }

        private void HideMessages()
        {
            ErrorBorder.Visibility = Visibility.Collapsed;
            SuccessBorder.Visibility = Visibility.Collapsed;
        }

        private void SetLoading(bool loading)
        {
            _isLoading = loading;
            PrimaryButton.IsEnabled = !loading;
            PrimaryButton.Content = loading
                ? (_isSignUpMode ? "Creating Account..." : "Signing In...")
                : (_isSignUpMode ? "Sign Up" : "Sign In");
        }

        private void ClearForm()
        {
            EmailBox.Text = "";
            PasswordBox.Password = "";
            ConfirmPasswordBox.Password = "";
            HideMessages();
        }

        #endregion
    }
}
