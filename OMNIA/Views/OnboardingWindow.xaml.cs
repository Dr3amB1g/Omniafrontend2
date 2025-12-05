using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Microsoft.Win32;
using OMNIA.Services;

namespace OMNIA.Views
{
    /// <summary>
    /// Discord-style onboarding wizard for new OMNIA users
    /// </summary>
    public partial class OnboardingWindow : Window
    {
        private readonly SupabaseService _supabase;
        private int _currentStep = 1;
        private const int TotalSteps = 5;

        // Debounce timer for username checking
        private CancellationTokenSource? _usernameCheckCts;
        private const int UsernameCheckDebounceMs = 500;

        // Track validation state
        private bool _isUsernameValid = false;
        private bool _isUsernameAvailable = false;

        // Avatar data
        private byte[]? _avatarData;
        private string? _avatarFileName;

        /// <summary>
        /// Event raised when onboarding is completed
        /// </summary>
        public event EventHandler<bool>? OnboardingCompleted;

        // Reserved usernames
        private static readonly HashSet<string> ReservedUsernames = new(StringComparer.OrdinalIgnoreCase)
        {
            "admin", "administrator", "root", "system", "omnia", "support",
            "help", "mod", "moderator", "staff", "official", "dev", "developer",
            "api", "null", "undefined", "anonymous", "guest", "user", "test"
        };

        public OnboardingWindow()
        {
            InitializeComponent();
            _supabase = App.SupabaseService;

            // Initialize UI state
            UpdateStepIndicator();
            UpdateNavigationButtons();
        }

        /// <summary>
        /// Resume onboarding from a specific step (for users who started but didn't complete)
        /// </summary>
        public void ResumeFromStep(int step)
        {
            if (step < 1 || step > TotalSteps)
            {
                step = 1;
            }

            // Hide all panels first
            Step1Panel.Visibility = Visibility.Collapsed;
            Step2Panel.Visibility = Visibility.Collapsed;
            Step3Panel.Visibility = Visibility.Collapsed;
            Step4Panel.Visibility = Visibility.Collapsed;
            Step5Panel.Visibility = Visibility.Collapsed;

            // Show the target step
            var targetPanel = GetStepPanel(step);
            if (targetPanel != null)
            {
                targetPanel.Visibility = Visibility.Visible;
            }

            _currentStep = step;
            UpdateStepIndicator();
            UpdateNavigationButtons();

            // Load existing data if available
            LoadExistingProfileData();
        }

        private void LoadExistingProfileData()
        {
            try
            {
                var profile = _supabase.CurrentProfile;
                if (profile != null)
                {
                    // Pre-fill username if available
                    if (!string.IsNullOrEmpty(profile.Username))
                    {
                        UsernameInput.Text = profile.Username;
                        _isUsernameValid = true;
                        _isUsernameAvailable = true;
                    }

                    // Pre-fill display name if available
                    if (!string.IsNullOrEmpty(profile.DisplayName))
                    {
                        DisplayNameInput.Text = profile.DisplayName;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading existing profile data: {ex.Message}");
            }
        }

        #region Navigation

        private void ContinueButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentStep == TotalSteps)
            {
                // Complete onboarding
                CompleteOnboarding();
            }
            else
            {
                // Validate current step before proceeding
                if (CanProceedFromCurrentStep())
                {
                    NavigateToStep(_currentStep + 1);
                }
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentStep > 1)
            {
                NavigateToStep(_currentStep - 1);
            }
        }

        private void SkipButton_Click(object sender, RoutedEventArgs e)
        {
            // Skip to completion - save minimal data
            CompleteOnboarding();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Are you sure you want to skip onboarding? You can complete your profile later from the Account page.",
                "Skip Onboarding",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                OnboardingCompleted?.Invoke(this, false);
                DialogResult = false;
                Close();
            }
        }

        private void NavigateToStep(int step)
        {
            if (step < 1 || step > TotalSteps) return;

            // Animate out current step
            var currentPanel = GetStepPanel(_currentStep);
            var nextPanel = GetStepPanel(step);

            if (currentPanel != null && nextPanel != null)
            {
                // Fade out current
                var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200));
                fadeOut.Completed += (s, e) =>
                {
                    currentPanel.Visibility = Visibility.Collapsed;
                    nextPanel.Visibility = Visibility.Visible;
                    nextPanel.Opacity = 0;

                    // Fade in next
                    var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200));
                    nextPanel.BeginAnimation(OpacityProperty, fadeIn);
                };
                currentPanel.BeginAnimation(OpacityProperty, fadeOut);
            }

            _currentStep = step;
            UpdateStepIndicator();
            UpdateNavigationButtons();

            // Step-specific setup
            if (step == 5)
            {
                UpdateCompletionSummary();
            }
        }

        private Border? GetStepPanel(int step)
        {
            return step switch
            {
                1 => Step1Panel,
                2 => Step2Panel,
                3 => Step3Panel,
                4 => Step4Panel,
                5 => Step5Panel,
                _ => null
            };
        }

        private void UpdateStepIndicator()
        {
            // Update dot styles
            UpdateDotStyle(Step1Dot, _currentStep >= 1);
            UpdateDotStyle(Step2Dot, _currentStep >= 2);
            UpdateDotStyle(Step3Dot, _currentStep >= 3);
            UpdateDotStyle(Step4Dot, _currentStep >= 4);
            UpdateDotStyle(Step5Dot, _currentStep >= 5);
        }

        private void UpdateDotStyle(Ellipse dot, bool isActiveOrCompleted)
        {
            if (isActiveOrCompleted)
            {
                dot.Width = 12;
                dot.Height = 12;
                dot.Fill = new LinearGradientBrush(
                    Color.FromRgb(0xFF, 0x6B, 0x35),
                    Color.FromRgb(0x8B, 0x5C, 0xF6),
                    45);
            }
            else
            {
                dot.Width = 10;
                dot.Height = 10;
                dot.Fill = new SolidColorBrush(Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF));
            }
        }

        private void UpdateNavigationButtons()
        {
            // Update Back button visibility
            BackButton.Visibility = _currentStep > 1 ? Visibility.Visible : Visibility.Collapsed;

            // Update Continue button text
            ContinueButton.Content = _currentStep switch
            {
                1 => "Get Started",
                5 => "Launch OMNIA",
                _ => "Continue"
            };

            // Update Skip button visibility (hide on last step)
            SkipButton.Visibility = _currentStep < TotalSteps ? Visibility.Visible : Visibility.Collapsed;

            // Enable/disable continue based on validation
            ContinueButton.IsEnabled = CanProceedFromCurrentStep();
        }

        private bool CanProceedFromCurrentStep()
        {
            return _currentStep switch
            {
                2 => _isUsernameValid && _isUsernameAvailable,
                _ => true
            };
        }

        #endregion

        #region Username Validation

        private async void UsernameInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            var username = UsernameInput.Text.Trim();

            // Cancel previous check
            _usernameCheckCts?.Cancel();
            _usernameCheckCts = new CancellationTokenSource();
            var token = _usernameCheckCts.Token;

            // Reset state
            _isUsernameValid = false;
            _isUsernameAvailable = false;
            HideAllUsernameMessages();
            UpdateNavigationButtons();

            // Validate format first
            var validationResult = ValidateUsernameFormat(username);
            UpdateValidationRules(username);

            if (!validationResult.IsValid)
            {
                if (!string.IsNullOrEmpty(username))
                {
                    ShowUsernameError(validationResult.ErrorMessage ?? "Invalid username");
                }
                return;
            }

            _isUsernameValid = true;

            // Show loading state
            UsernameLoadingPanel.Visibility = Visibility.Visible;

            try
            {
                // Debounce
                await Task.Delay(UsernameCheckDebounceMs, token);
                if (token.IsCancellationRequested) return;

                // Check availability with backend
                var isAvailable = await CheckUsernameAvailabilityAsync(username);

                if (token.IsCancellationRequested) return;

                UsernameLoadingPanel.Visibility = Visibility.Collapsed;

                if (isAvailable)
                {
                    _isUsernameAvailable = true;
                    UsernameAvailablePanel.Visibility = Visibility.Visible;
                }
                else
                {
                    ShowUsernameError("Username is already taken");
                }
            }
            catch (OperationCanceledException)
            {
                // Debounce cancelled, ignore
            }
            catch (Exception ex)
            {
                UsernameLoadingPanel.Visibility = Visibility.Collapsed;
                ShowUsernameError($"Error checking availability: {ex.Message}");
            }

            UpdateNavigationButtons();
        }

        private (bool IsValid, string? ErrorMessage) ValidateUsernameFormat(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                return (false, "Username is required");
            }

            if (username.Length < 3)
            {
                return (false, "Username must be at least 3 characters");
            }

            if (username.Length > 20)
            {
                return (false, "Username must be 20 characters or less");
            }

            if (!Regex.IsMatch(username, @"^[a-zA-Z0-9_]+$"))
            {
                return (false, "Only letters, numbers, and underscores allowed");
            }

            if (ReservedUsernames.Contains(username))
            {
                return (false, "This username is reserved");
            }

            return (true, null);
        }

        private void UpdateValidationRules(string username)
        {
            // Length rule
            bool lengthValid = username.Length >= 3 && username.Length <= 20;
            RuleLength.Foreground = new SolidColorBrush(
                lengthValid ? Color.FromRgb(0x22, 0xC5, 0x5E) : Color.FromRgb(0x60, 0x60, 0x70));

            // Characters rule
            bool charsValid = string.IsNullOrEmpty(username) || Regex.IsMatch(username, @"^[a-zA-Z0-9_]+$");
            RuleChars.Foreground = new SolidColorBrush(
                charsValid ? Color.FromRgb(0x22, 0xC5, 0x5E) : Color.FromRgb(0xEF, 0x44, 0x44));

            // Reserved rule
            bool notReserved = !ReservedUsernames.Contains(username);
            RuleReserved.Foreground = new SolidColorBrush(
                notReserved ? Color.FromRgb(0x22, 0xC5, 0x5E) : Color.FromRgb(0xEF, 0x44, 0x44));
        }

        private async Task<bool> CheckUsernameAvailabilityAsync(string username)
        {
            // Check if the current user already has this username
            if (_supabase.CurrentProfile?.Username?.Equals(username, StringComparison.OrdinalIgnoreCase) == true)
            {
                return true;
            }

            // Call the actual backend check
            return await _supabase.CheckUsernameAvailableAsync(username);
        }

        private void HideAllUsernameMessages()
        {
            UsernameLoadingPanel.Visibility = Visibility.Collapsed;
            UsernameAvailablePanel.Visibility = Visibility.Collapsed;
            UsernameUnavailablePanel.Visibility = Visibility.Collapsed;
        }

        private void ShowUsernameError(string message)
        {
            UsernameErrorText.Text = message;
            UsernameUnavailablePanel.Visibility = Visibility.Visible;
            UsernameLoadingPanel.Visibility = Visibility.Collapsed;
            UsernameAvailablePanel.Visibility = Visibility.Collapsed;
        }

        #endregion

        #region Avatar Upload

        private void AvatarButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select Profile Picture",
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.gif;*.webp|All Files|*.*",
                CheckFileExists = true
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    _avatarData = System.IO.File.ReadAllBytes(dialog.FileName);
                    _avatarFileName = dialog.SafeFileName;

                    // Update button visual to show selected image
                    UpdateAvatarPreview(dialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to load image: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void UpdateAvatarPreview(string imagePath)
        {
            try
            {
                var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(imagePath);
                bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 120;
                bitmap.EndInit();

                // Update button template to show image
                // For simplicity, we'll just indicate the image was selected
                // In a full implementation, you'd modify the button template dynamically
            }
            catch
            {
                // Ignore preview errors
            }
        }

        #endregion

        #region Completion

        private void UpdateCompletionSummary()
        {
            var username = UsernameInput.Text.Trim();
            var displayName = DisplayNameInput.Text.Trim();

            SummaryUsername.Text = !string.IsNullOrEmpty(username) ? $"@{username}" : "Not set";
            SummaryDisplayName.Text = !string.IsNullOrEmpty(displayName) ? displayName : "Not set";

            CompleteUsernameText.Text = !string.IsNullOrEmpty(displayName)
                ? $"Welcome aboard, {displayName}!"
                : !string.IsNullOrEmpty(username)
                    ? $"Welcome aboard, {username}!"
                    : "Welcome aboard!";

            // Count preferences
            int genreCount = CountSelectedGenres();
            int platformCount = CountSelectedPlatforms();
            SummaryPreferences.Text = genreCount > 0 || platformCount > 0
                ? $"{genreCount} genres, {platformCount} platforms"
                : "None selected";
        }

        private int CountSelectedGenres()
        {
            int count = 0;
            if (GenreAction.IsChecked == true) count++;
            if (GenreRPG.IsChecked == true) count++;
            if (GenreFPS.IsChecked == true) count++;
            if (GenreStrategy.IsChecked == true) count++;
            if (GenreSports.IsChecked == true) count++;
            if (GenreIndie.IsChecked == true) count++;
            if (GenreMMO.IsChecked == true) count++;
            if (GenreHorror.IsChecked == true) count++;
            return count;
        }

        private int CountSelectedPlatforms()
        {
            int count = 0;
            if (PlatformSteam.IsChecked == true) count++;
            if (PlatformEpic.IsChecked == true) count++;
            if (PlatformGOG.IsChecked == true) count++;
            if (PlatformXbox.IsChecked == true) count++;
            if (PlatformEA.IsChecked == true) count++;
            if (PlatformUbisoft.IsChecked == true) count++;
            return count;
        }

        private async void CompleteOnboarding()
        {
            ContinueButton.IsEnabled = false;
            ContinueButton.Content = "Saving...";

            try
            {
                // Save username if provided
                var username = UsernameInput.Text.Trim();
                if (!string.IsNullOrEmpty(username) && _isUsernameValid)
                {
                    var usernameResult = await _supabase.UpdateProfileAsync(username: username);
                    System.Diagnostics.Debug.WriteLine($"Username save result: {usernameResult}");
                }

                // Save display name if provided
                var displayName = DisplayNameInput.Text.Trim();
                if (!string.IsNullOrEmpty(displayName))
                {
                    var displayNameResult = await _supabase.UpdateProfileAsync(displayName: displayName);
                    System.Diagnostics.Debug.WriteLine($"Display name save result: {displayNameResult}");
                }

                // Upload avatar if provided
                if (_avatarData != null && !string.IsNullOrEmpty(_avatarFileName))
                {
                    var avatarResult = await _supabase.UploadAvatarAsync(_avatarData, _avatarFileName);
                    System.Diagnostics.Debug.WriteLine($"Avatar upload result: {avatarResult}");
                }

                // Save gaming preferences to user_gaming_preferences table
                await SavePreferencesAsync();

                // Mark onboarding as complete in the profiles table
                var completeResult = await _supabase.CompleteOnboardingAsync();
                System.Diagnostics.Debug.WriteLine($"Complete onboarding result: {completeResult}");

                // Raise completion event
                OnboardingCompleted?.Invoke(this, true);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Onboarding error: {ex.Message}\n{ex.StackTrace}");
                MessageBox.Show($"Failed to save profile: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);

                ContinueButton.IsEnabled = true;
                ContinueButton.Content = "Launch OMNIA";
            }
        }

        private async Task SavePreferencesAsync()
        {
            var genres = GetSelectedGenres();
            var platforms = GetSelectedPlatforms();

            // Save to user_gaming_preferences table
            if (genres.Count > 0 || platforms.Count > 0)
            {
                await _supabase.SaveGamingPreferencesAsync(genres, platforms);
            }
        }

        private List<string> GetSelectedGenres()
        {
            var genres = new List<string>();
            if (GenreAction.IsChecked == true) genres.Add("action");
            if (GenreRPG.IsChecked == true) genres.Add("rpg");
            if (GenreFPS.IsChecked == true) genres.Add("fps");
            if (GenreStrategy.IsChecked == true) genres.Add("strategy");
            if (GenreSports.IsChecked == true) genres.Add("sports");
            if (GenreIndie.IsChecked == true) genres.Add("indie");
            if (GenreMMO.IsChecked == true) genres.Add("mmo");
            if (GenreHorror.IsChecked == true) genres.Add("horror");
            return genres;
        }

        private List<string> GetSelectedPlatforms()
        {
            var platforms = new List<string>();
            if (PlatformSteam.IsChecked == true) platforms.Add("steam");
            if (PlatformEpic.IsChecked == true) platforms.Add("epic");
            if (PlatformGOG.IsChecked == true) platforms.Add("gog");
            if (PlatformXbox.IsChecked == true) platforms.Add("xbox");
            if (PlatformEA.IsChecked == true) platforms.Add("ea");
            if (PlatformUbisoft.IsChecked == true) platforms.Add("ubisoft");
            return platforms;
        }

        #endregion
    }
}
