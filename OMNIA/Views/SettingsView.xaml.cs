using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using OMNIA.Models;
using OMNIA.Services;
using OMNIA.Utils;

namespace OMNIA.Views
{
    public partial class SettingsView : Page
    {
        private bool _isUpdatingCombo = false;
        private readonly WindowsIntegrationService _windowsService;
        private readonly SupabaseService _supabase;

        public SettingsView()
        {
            InitializeComponent();
            _windowsService = new WindowsIntegrationService();
            _supabase = App.SupabaseService;
            this.Loaded += SettingsView_Loaded;
        }

        private async void SettingsView_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                UpdateCurrentSizeDisplay();
                SelectMatchingPreset();
                await LoadSecurityInfoAsync();
            }
            finally
            {
                SettingsLoadingPanel.Visibility = Visibility.Collapsed;
            }
        }

        private async System.Threading.Tasks.Task LoadSecurityInfoAsync()
        {
            try
            {
                var profile = _supabase.CurrentProfile;
                if (profile != null && TwoFactorStatus != null)
                {
                    TwoFactorStatus.Text = profile.TwoFactorEnabled ? "Enabled" : "Not enabled";
                }

                var sessions = await _supabase.GetActiveSessionsAsync();
                if (SessionCountText != null)
                {
                    SessionCountText.Text = $"{sessions?.Count ?? 1} device(s) logged in";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading security info: {ex.Message}");
            }
        }

        #region Windows Integration

        private void CreateShortcut_Click(object sender, RoutedEventArgs e)
        {
            var success = _windowsService.CreateDesktopShortcut();
            if (success)
            {
                MessageBox.Show(
                    "Desktop shortcut created successfully!\n\nYou can find OMNIA on your desktop.",
                    "Shortcut Created",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show(
                    "Failed to create desktop shortcut.",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CreateStartMenuShortcut_Click(object sender, RoutedEventArgs e)
        {
            var success = _windowsService.CreateStartMenuShortcut();
            if (success)
            {
                MessageBox.Show(
                    "Start Menu shortcut created successfully!",
                    "Shortcut Created",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show(
                    "Failed to create Start Menu shortcut.",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OpenAppFolder_Click(object sender, RoutedEventArgs e)
        {
            _windowsService.OpenAppFolder();
        }

        #endregion

        #region Window Size

        private void WindowSizeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingCombo) return;

            if (WindowSizeCombo?.SelectedItem is ComboBoxItem selectedItem && selectedItem.Tag is string size)
            {
                var mainWindow = Application.Current.MainWindow;
                if (mainWindow == null) return;

                var parts = size.Split('x');
                if (parts.Length == 2 && int.TryParse(parts[0], out int width) && int.TryParse(parts[1], out int height))
                {
                    if (mainWindow.WindowState == WindowState.Maximized)
                    {
                        mainWindow.WindowState = WindowState.Normal;
                    }
                    mainWindow.Width = width;
                    mainWindow.Height = height;
                    UpdateCurrentSizeDisplay();
                }
            }
        }

        private void ResetWindowSize_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Application.Current.MainWindow;
            if (mainWindow == null) return;

            if (mainWindow.WindowState == WindowState.Maximized)
            {
                mainWindow.WindowState = WindowState.Normal;
            }
            mainWindow.Width = 1600;
            mainWindow.Height = 900;
            UpdateCurrentSizeDisplay();
            SelectMatchingPreset();
        }

        private void CenterWindow_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = Application.Current.MainWindow;
            if (mainWindow == null) return;

            var screenWidth = SystemParameters.WorkArea.Width;
            var screenHeight = SystemParameters.WorkArea.Height;
            mainWindow.Left = (screenWidth - mainWindow.Width) / 2;
            mainWindow.Top = (screenHeight - mainWindow.Height) / 2;
        }

        private void UpdateCurrentSizeDisplay()
        {
            var mainWindow = Application.Current.MainWindow;
            if (mainWindow != null && CurrentSizeText != null)
            {
                var width = mainWindow.WindowState == WindowState.Maximized
                    ? mainWindow.RestoreBounds.Width : mainWindow.Width;
                var height = mainWindow.WindowState == WindowState.Maximized
                    ? mainWindow.RestoreBounds.Height : mainWindow.Height;
                CurrentSizeText.Text = $"{(int)width} x {(int)height}";
            }
        }

        private void SelectMatchingPreset()
        {
            var mainWindow = Application.Current.MainWindow;
            if (mainWindow == null || WindowSizeCombo == null) return;

            _isUpdatingCombo = true;

            var width = mainWindow.WindowState == WindowState.Maximized
                ? (int)mainWindow.RestoreBounds.Width : (int)mainWindow.Width;
            var height = mainWindow.WindowState == WindowState.Maximized
                ? (int)mainWindow.RestoreBounds.Height : (int)mainWindow.Height;

            var sizeTag = $"{width}x{height}";

            foreach (ComboBoxItem item in WindowSizeCombo.Items)
            {
                if (item.Tag?.ToString() == sizeTag)
                {
                    WindowSizeCombo.SelectedItem = item;
                    break;
                }
            }

            _isUpdatingCombo = false;
        }

        #endregion

        #region Privacy Settings

        private async void VisibilityCombo_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingCombo || VisibilityCombo == null || _supabase == null) return;

            if (VisibilityCombo.SelectedItem is ComboBoxItem)
            {
                var visibility = VisibilityCombo.SelectedIndex switch
                {
                    1 => "friends",
                    2 => "private",
                    _ => "public"
                };

                try
                {
                    await _supabase.UpdateUserSettingAsync("profile_visibility", visibility);
                }
                catch (Exception ex)
                {
                    ErrorHelper.ShowError("updating privacy settings", ex);
                }
            }
        }

        #endregion

        #region Security Settings

        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "You will receive an email with instructions to change your password.",
                "Change Password",
                MessageBoxButton.OKCancel,
                MessageBoxImage.Information);

            if (result == MessageBoxResult.OK)
            {
                _ = SendPasswordResetEmail();
            }
        }

        private async System.Threading.Tasks.Task SendPasswordResetEmail()
        {
            try
            {
                var success = await _supabase.SendPasswordResetEmailAsync();
                if (success)
                {
                    MessageBox.Show("Password reset email sent!", "Email Sent",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                ErrorHelper.ShowError("sending password reset email", ex);
            }
        }

        private async void ChangeEmail_Click(object sender, RoutedEventArgs e)
        {
            var newEmail = Microsoft.VisualBasic.Interaction.InputBox(
                "Enter your new email address:", "Change Email", "");

            if (string.IsNullOrWhiteSpace(newEmail)) return;

            if (!newEmail.Contains("@") || !newEmail.Contains("."))
            {
                MessageBox.Show("Please enter a valid email address.", "Invalid Email",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var result = await _supabase.UpdateEmailAsync(newEmail);
                if (result.Success)
                {
                    MessageBox.Show(
                        "Email change initiated. Check your new email for a confirmation link.",
                        "Email Change", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(result.ErrorMessage ?? "Failed to change email.", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                ErrorHelper.ShowError("changing email", ex);
            }
        }

        private async void Setup2FA_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                btn.IsEnabled = false;
                btn.Content = "Setting up...";

                try
                {
                    var setupData = await _supabase.Setup2FAAsync();
                    if (setupData != null)
                    {
                        MessageBox.Show(
                            "Two-factor authentication setup initiated.",
                            "2FA Setup", MessageBoxButton.OK, MessageBoxImage.Information);
                        if (TwoFactorStatus != null) TwoFactorStatus.Text = "Pending verification";
                    }
                }
                finally
                {
                    btn.IsEnabled = true;
                    btn.Content = "Setup 2FA";
                }
            }
        }

        private async void ManageSessions_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var sessions = await _supabase.GetActiveSessionsAsync();
                if (sessions == null || sessions.Count == 0)
                {
                    MessageBox.Show("No active sessions found.", "Sessions",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var sessionInfo = string.Join("\n", sessions.Select(s =>
                    $"• {s.DeviceInfo} - {s.Location} ({(s.IsCurrent ? "Current" : s.LastActiveFormatted)})"));

                var result = MessageBox.Show(
                    $"Active Sessions:\n\n{sessionInfo}\n\nSign out of all other devices?",
                    "Manage Sessions", MessageBoxButton.YesNo, MessageBoxImage.Information);

                if (result == MessageBoxResult.Yes)
                {
                    var success = await _supabase.RevokeAllOtherSessionsAsync();
                    if (success)
                    {
                        MessageBox.Show("All other sessions signed out.", "Success",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        await LoadSecurityInfoAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorHelper.ShowError("loading sessions", ex);
            }
        }

        private async void ViewLoginHistory_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var history = await _supabase.GetLoginHistoryAsync(10);
                if (history == null || history.Count == 0)
                {
                    MessageBox.Show("No login history available.", "Login History",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var historyInfo = string.Join("\n", history.Select(h =>
                    $"• {h.TimestampFormatted} - {h.Location} ({h.DeviceInfo})"));

                MessageBox.Show($"Recent Login Activity:\n\n{historyInfo}",
                    "Login History", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ErrorHelper.ShowError("loading login history", ex);
            }
        }

        #endregion

        #region Danger Zone

        private async void ExportData_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                var result = MessageBox.Show(
                    "This will export all your data. Continue?",
                    "Export Data", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes) return;

                btn.IsEnabled = false;
                btn.Content = "Exporting...";

                try
                {
                    var exportRequest = await _supabase.RequestDataExportAsync();
                    if (exportRequest != null)
                    {
                        MessageBox.Show(
                            "Your data export is being prepared. You'll receive an email when ready.",
                            "Export Requested", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                finally
                {
                    btn.IsEnabled = true;
                    btn.Content = "Export Data";
                }
            }
        }

        private async void DeleteAccount_Click(object sender, RoutedEventArgs e)
        {
            var firstConfirm = MessageBox.Show(
                "Are you sure you want to delete your account?\n\nThis action is PERMANENT.",
                "Delete Account", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (firstConfirm != MessageBoxResult.Yes) return;

            var secondConfirm = MessageBox.Show(
                "This is your final warning.\n\nAll your data will be permanently deleted.",
                "Final Confirmation", MessageBoxButton.OKCancel, MessageBoxImage.Stop);

            if (secondConfirm != MessageBoxResult.OK) return;

            if (sender is Button btn)
            {
                btn.IsEnabled = false;
                btn.Content = "Deleting...";

                try
                {
                    var success = await _supabase.DeleteAccountAsync();
                    if (success)
                    {
                        MessageBox.Show("Your account has been scheduled for deletion.",
                            "Account Deleted", MessageBoxButton.OK, MessageBoxImage.Information);
                        await _supabase.SignOutAsync();
                        Application.Current.Shutdown();
                    }
                    else
                    {
                        MessageBox.Show("Failed to delete account. Please contact support.", "Error",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                finally
                {
                    btn.IsEnabled = true;
                    btn.Content = "Delete Account";
                }
            }
        }

        #endregion
    }
}
