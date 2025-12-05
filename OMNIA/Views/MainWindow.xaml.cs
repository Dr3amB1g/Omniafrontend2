using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Collections.Generic;
using System.Diagnostics;
using OMNIA.Models;
using OMNIA.Services;

namespace OMNIA.Views
{
    public partial class MainWindow : Window
    {
        // Notification state
        private List<Notification> _notifications = new();
        private System.Timers.Timer? _notificationTimer;
        private int _lastUnreadCount = 0;
        // Cache views to avoid recreating them on every navigation
        private readonly DashboardView _dashboardView;
        private readonly GameLibraryView _gameLibraryView;
        private readonly PerformanceView _performanceView;
        private readonly HardwareView _hardwareView;
        private readonly AccessoriesView _accessoriesView;
        private readonly PCOrganizerView _pcOrganizerView;
        private readonly UpdatesView _updatesView;
        private readonly StoreView _storeView;
        private readonly SettingsView _settingsView;
        private readonly AccountView _accountView;

        // Window settings persistence
        private readonly WindowSettingsService _windowSettingsService;

        // Supabase service reference
        private readonly SupabaseService _supabase;

        public MainWindow()
        {
            InitializeComponent();

            // Initialize window settings service and restore previous state
            _windowSettingsService = new WindowSettingsService();
            _windowSettingsService.ApplyToWindow(this);

            // Get Supabase service and subscribe to auth changes
            _supabase = App.SupabaseService;
            _supabase.SessionChanged += OnSessionChanged;
            _supabase.ProfileChanged += OnProfileChanged;

            // Save window state when closing
            this.Closing += MainWindow_Closing;

            // Create views once
            _dashboardView = new DashboardView();
            _gameLibraryView = new GameLibraryView();
            _performanceView = new PerformanceView();
            _hardwareView = new HardwareView();
            _accessoriesView = new AccessoriesView();
            _pcOrganizerView = new PCOrganizerView();
            _updatesView = new UpdatesView();
            _storeView = new StoreView();
            _settingsView = new SettingsView();
            _accountView = new AccountView();

            // Navigate to Dashboard on startup (with lifecycle tracking)
            _currentView = _dashboardView;
            MainFrame.Navigate(_dashboardView);

            // Update user profile UI based on current auth state
            UpdateUserProfileUI();

            // Check if onboarding is needed after window loads
            this.Loaded += MainWindow_Loaded;

            // Initialize notification polling
            InitializeNotificationTimer();

            // Register global keyboard shortcuts
            this.KeyDown += MainWindow_KeyDown;

            // Initialize toast notification system
            InitializeToastSystem();
        }

        #region Toast Notification System

        private void InitializeToastSystem()
        {
            ToastService.Instance.ToastAdded += OnToastAdded;
            ToastService.Instance.ToastRemoved += OnToastRemoved;
            ToastContainer.ItemsSource = ToastService.Instance.Toasts;
        }

        private void OnToastAdded(object? sender, ToastMessage toast)
        {
            Dispatcher.Invoke(() =>
            {
                // Find the toast border in the visual tree and animate it
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    var container = ToastContainer.ItemContainerGenerator.ContainerFromItem(toast) as ContentPresenter;
                    if (container != null)
                    {
                        var border = FindVisualChild<Border>(container);
                        if (border != null)
                        {
                            // Slide in animation
                            var slideIn = new DoubleAnimation(300, 0, TimeSpan.FromMilliseconds(300));
                            slideIn.EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 };

                            var translateTransform = border.RenderTransform as TranslateTransform ?? new TranslateTransform();
                            border.RenderTransform = translateTransform;
                            translateTransform.BeginAnimation(TranslateTransform.XProperty, slideIn);

                            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200));
                            border.BeginAnimation(OpacityProperty, fadeIn);
                        }
                    }
                }), System.Windows.Threading.DispatcherPriority.Loaded);
            });
        }

        private void OnToastRemoved(object? sender, ToastMessage toast)
        {
            Dispatcher.Invoke(() =>
            {
                var container = ToastContainer.ItemContainerGenerator.ContainerFromItem(toast) as ContentPresenter;
                if (container != null)
                {
                    var border = FindVisualChild<Border>(container);
                    if (border != null)
                    {
                        // Slide out animation
                        var slideOut = new DoubleAnimation(0, 300, TimeSpan.FromMilliseconds(200));
                        slideOut.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn };

                        var translateTransform = border.RenderTransform as TranslateTransform ?? new TranslateTransform();
                        border.RenderTransform = translateTransform;
                        translateTransform.BeginAnimation(TranslateTransform.XProperty, slideOut);

                        var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200));
                        border.BeginAnimation(OpacityProperty, fadeOut);
                    }
                }
            });
        }

        private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T found)
                    return found;
                var result = FindVisualChild<T>(child);
                if (result != null)
                    return result;
            }
            return null;
        }

        private void CloseToast_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string toastId)
            {
                ToastService.Instance.Remove(toastId);
            }
        }

        #endregion

        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            // Ctrl+K - Open global search
            if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                OpenGlobalSearch(null, null);
                e.Handled = true;
            }
        }

        private void OpenGlobalSearch(object? sender, MouseButtonEventArgs? e)
        {
            // For now, navigate to Game Library which has search functionality
            // In the future, this will open a modal search dialog
            SetActiveButton(BtnLibrary);
            MainFrame.Navigate(_gameLibraryView);

            // TODO: Create dedicated global search modal/overlay
        }


        #region Page Transitions

        private void MainFrame_Navigating(object sender, System.Windows.Navigation.NavigatingCancelEventArgs e)
        {
            // Quick fade out before navigation
            if (MainFrame.Content != null)
            {
                var fadeOut = new DoubleAnimation(1, 0.5, TimeSpan.FromMilliseconds(100));
                fadeOut.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn };
                MainFrame.BeginAnimation(OpacityProperty, fadeOut);
            }
        }

        private void MainFrame_Navigated(object sender, System.Windows.Navigation.NavigationEventArgs e)
        {
            // Smooth fade in after navigation
            var fadeIn = new DoubleAnimation(0.5, 1, TimeSpan.FromMilliseconds(200));
            fadeIn.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            MainFrame.BeginAnimation(OpacityProperty, fadeIn);
        }

        #endregion

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Check onboarding status for authenticated users
            await CheckAndShowOnboardingAsync();
        }

        private async System.Threading.Tasks.Task CheckAndShowOnboardingAsync()
        {
            if (!_supabase.IsAuthenticated) return;

            try
            {
                var onboardingStatus = await _supabase.GetOnboardingStatusAsync();

                // Show onboarding if not completed
                if (onboardingStatus == null || !onboardingStatus.OnboardingCompleted)
                {
                    ShowOnboardingWizard(onboardingStatus?.OnboardingStep ?? 0);
                }
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error checking onboarding status: {ex.Message}");
            }
        }

        private void ShowOnboardingWizard(int currentStep)
        {
            var onboardingWindow = new OnboardingWindow();
            onboardingWindow.Owner = this;

            // Pass existing progress if resuming
            if (currentStep > 0)
            {
                onboardingWindow.ResumeFromStep(currentStep);
            }

            // Subscribe to completion event
            onboardingWindow.OnboardingCompleted += OnOnboardingCompleted;

            // Show as modal dialog
            onboardingWindow.ShowDialog();
        }

        private void OnOnboardingCompleted(object? sender, bool success)
        {
            if (success)
            {
                // Refresh profile data after onboarding
                _ = _supabase.RefreshProfileAsync();
                UpdateUserProfileUI();

                // Navigate to dashboard with fresh state
                MainFrame.Navigate(_dashboardView);
            }
        }

        private void OnSessionChanged(object? sender, AuthSession? session)
        {
            Dispatcher.Invoke(async () =>
            {
                UpdateUserProfileUI();

                // Check onboarding when user logs in
                if (session != null)
                {
                    await CheckAndShowOnboardingAsync();
                }
            });
        }

        private void OnProfileChanged(object? sender, UserProfile? profile)
        {
            Dispatcher.Invoke(UpdateUserProfileUI);
        }

        private void UpdateUserProfileUI()
        {
            if (_supabase.IsAuthenticated)
            {
                var profile = _supabase.CurrentProfile;
                var user = _supabase.CurrentUser;

                // Set display name for avatar
                var displayName = profile?.DisplayNameOrUsername
                    ?? user?.Email?.Split('@')[0]
                    ?? "User";

                // Load profile picture or show initial
                if (!string.IsNullOrEmpty(profile?.AvatarUrl))
                {
                    try
                    {
                        var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(profile.AvatarUrl);
                        bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                        bitmap.EndInit();

                        UserAvatarBrush.ImageSource = bitmap;
                        UserAvatarImage.Visibility = Visibility.Visible;
                        UserAvatarText.Visibility = Visibility.Collapsed;
                    }
                    catch
                    {
                        // Fallback to initial on error
                        ShowAvatarInitial(displayName);
                    }
                }
                else
                {
                    ShowAvatarInitial(displayName);
                }
            }
            else
            {
                // Show default user icon when not logged in
                UserAvatarText.Text = "\uE77B"; // Segoe MDL2 Assets user icon
                UserAvatarText.Visibility = Visibility.Visible;
                UserAvatarImage.Visibility = Visibility.Collapsed;
            }
        }

        private void ShowAvatarInitial(string displayName)
        {
            var initial = displayName[0].ToString().ToUpper();
            UserAvatarText.Text = initial;
            UserAvatarText.Visibility = Visibility.Visible;
            UserAvatarImage.Visibility = Visibility.Collapsed;
        }

        private void UserProfileSection_Click(object sender, RoutedEventArgs e)
        {
            // Navigate to Account page (clear active state from nav buttons)
            SetActiveButton(null);
            NavigateWithLifecycle(_accountView);
        }

        private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            // Stop notification timer
            _notificationTimer?.Stop();
            _notificationTimer?.Dispose();

            // Save window position, size, and state before closing
            _windowSettingsService.SaveFromWindow(this);
        }

        // Window Control Methods
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                MaximizeWindow(sender, e);
            }
            else
            {
                this.DragMove();
            }
        }

        private void MinimizeWindow(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void MaximizeWindow(object sender, RoutedEventArgs e)
        {
            this.WindowState = this.WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void CloseWindow(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        // Track current view for lifecycle management
        private object? _currentView;

        // Navigation Methods - Use cached views for instant navigation
        private void NavigateToDashboard(object sender, RoutedEventArgs e)
        {
            SetActiveButton(BtnDashboard);
            NavigateWithLifecycle(_dashboardView);
        }

        private void NavigateToLibrary(object sender, RoutedEventArgs e)
        {
            SetActiveButton(BtnLibrary);
            NavigateWithLifecycle(_gameLibraryView);
        }

        private void NavigateToPerformance(object sender, RoutedEventArgs e)
        {
            SetActiveButton(BtnPerformance);
            NavigateWithLifecycle(_performanceView);
        }

        private void NavigateToHardware(object sender, RoutedEventArgs e)
        {
            SetActiveButton(BtnHardware);
            NavigateWithLifecycle(_hardwareView);
        }

        private void NavigateToAccessories(object sender, RoutedEventArgs e)
        {
            SetActiveButton(BtnAccessories);
            NavigateWithLifecycle(_accessoriesView);
        }

        private void NavigateToPCOrganizer(object sender, RoutedEventArgs e)
        {
            SetActiveButton(BtnPCOrganizer);
            NavigateWithLifecycle(_pcOrganizerView);
        }

        private void NavigateToUpdates(object sender, RoutedEventArgs e)
        {
            SetActiveButton(BtnUpdates);
            NavigateWithLifecycle(_updatesView);
        }

        private void NavigateToStore(object sender, RoutedEventArgs e)
        {
            SetActiveButton(BtnStore);
            NavigateWithLifecycle(_storeView);
        }

        private void NavigateToSettings(object sender, RoutedEventArgs e)
        {
            SetActiveButton(BtnSettings);
            NavigateWithLifecycle(_settingsView);
        }

        /// <summary>
        /// Handles view lifecycle management - pauses monitoring on old view, resumes on new view
        /// </summary>
        private void NavigateWithLifecycle(object newView)
        {
            // Pause monitoring on the view we're leaving
            if (_currentView == _hardwareView)
            {
                (_hardwareView.DataContext as ViewModels.HardwareViewModel)?.PauseMonitoring();
            }
            else if (_currentView == _performanceView)
            {
                (_performanceView.DataContext as ViewModels.PerformanceViewModel)?.PauseMonitoring();
            }

            // Navigate to new view
            MainFrame.Navigate(newView);
            _currentView = newView;

            // Resume monitoring on the view we're entering
            if (newView == _hardwareView)
            {
                (_hardwareView.DataContext as ViewModels.HardwareViewModel)?.ResumeMonitoring();
            }
            else if (newView == _performanceView)
            {
                (_performanceView.DataContext as ViewModels.PerformanceViewModel)?.ResumeMonitoring();
            }
        }

        // Helper method to set active button state
        private void SetActiveButton(Button? activeButton)
        {
            // Reset all buttons
            BtnDashboard.Tag = null;
            BtnLibrary.Tag = null;
            BtnPerformance.Tag = null;
            BtnHardware.Tag = null;
            BtnAccessories.Tag = null;
            BtnPCOrganizer.Tag = null;
            BtnUpdates.Tag = null;
            BtnStore.Tag = null;
            BtnSettings.Tag = null;

            // Set active button if provided
            if (activeButton != null)
                activeButton.Tag = "Active";
        }

        /// <summary>
        /// Public method for navigation from other views
        /// </summary>
        public void NavigateToPage(string pageName)
        {
            switch (pageName.ToLower())
            {
                case "dashboard":
                    SetActiveButton(BtnDashboard);
                    MainFrame.Navigate(_dashboardView);
                    break;
                case "library":
                    SetActiveButton(BtnLibrary);
                    MainFrame.Navigate(_gameLibraryView);
                    break;
                case "performance":
                    SetActiveButton(BtnPerformance);
                    MainFrame.Navigate(_performanceView);
                    break;
                case "hardware":
                    SetActiveButton(BtnHardware);
                    MainFrame.Navigate(_hardwareView);
                    break;
                case "accessories":
                    SetActiveButton(BtnAccessories);
                    MainFrame.Navigate(_accessoriesView);
                    break;
                case "pcorganizer":
                    SetActiveButton(BtnPCOrganizer);
                    MainFrame.Navigate(_pcOrganizerView);
                    break;
                case "updates":
                    SetActiveButton(BtnUpdates);
                    MainFrame.Navigate(_updatesView);
                    break;
                case "store":
                    SetActiveButton(BtnStore);
                    MainFrame.Navigate(_storeView);
                    break;
                case "settings":
                    SetActiveButton(BtnSettings);
                    MainFrame.Navigate(_settingsView);
                    break;
                case "account":
                    SetActiveButton(null);
                    MainFrame.Navigate(_accountView);
                    break;
            }
        }

        /// <summary>
        /// Shows the onboarding wizard (can be called from settings to restart onboarding)
        /// </summary>
        public void ShowOnboarding()
        {
            ShowOnboardingWizard(0);
        }

        #region Notifications

        private void InitializeNotificationTimer()
        {
            // Poll for notification count every 60 seconds
            _notificationTimer = new System.Timers.Timer(60000);
            _notificationTimer.Elapsed += async (s, e) =>
            {
                if (_supabase.IsAuthenticated)
                {
                    await RefreshNotificationCountAsync();
                }
            };
            _notificationTimer.AutoReset = true;
            _notificationTimer.Start();

            // Initial load
            _ = RefreshNotificationCountAsync();
        }

        private async System.Threading.Tasks.Task RefreshNotificationCountAsync()
        {
            if (!_supabase.IsAuthenticated)
            {
                Dispatcher.Invoke(() =>
                {
                    NotificationBadge.Visibility = Visibility.Collapsed;
                    NotificationLoginPrompt.Visibility = Visibility.Visible;
                });
                return;
            }

            try
            {
                var count = await _supabase.GetUnreadNotificationCountAsync();
                _lastUnreadCount = count;

                Dispatcher.Invoke(() =>
                {
                    NotificationLoginPrompt.Visibility = Visibility.Collapsed;

                    if (count > 0)
                    {
                        NotificationBadge.Visibility = Visibility.Visible;
                        NotificationCountText.Text = count > 99 ? "99+" : count.ToString();
                    }
                    else
                    {
                        NotificationBadge.Visibility = Visibility.Collapsed;
                    }
                });
            }
            catch (System.Exception ex)
            {
                Debug.WriteLine($"Error refreshing notification count: {ex.Message}");
            }
        }

        private async void ToggleNotificationPanel(object sender, RoutedEventArgs e)
        {
            NotificationPopup.IsOpen = !NotificationPopup.IsOpen;

            if (NotificationPopup.IsOpen)
            {
                await LoadNotificationsAsync();
            }
        }

        private async System.Threading.Tasks.Task LoadNotificationsAsync()
        {
            if (!_supabase.IsAuthenticated)
            {
                NotificationLoading.Visibility = Visibility.Collapsed;
                NotificationList.Children.Clear();
                EmptyNotifications.Visibility = Visibility.Visible;
                NotificationLoginPrompt.Visibility = Visibility.Visible;
                BtnMarkAllRead.Visibility = Visibility.Collapsed;
                BtnViewAllNotifications.Visibility = Visibility.Collapsed;
                return;
            }

            NotificationLoading.Visibility = Visibility.Visible;
            EmptyNotifications.Visibility = Visibility.Collapsed;
            NotificationList.Children.Clear();

            try
            {
                _notifications = await _supabase.GetNotificationsAsync(limit: 10);

                NotificationLoading.Visibility = Visibility.Collapsed;

                if (_notifications.Count == 0)
                {
                    EmptyNotifications.Visibility = Visibility.Visible;
                    NotificationLoginPrompt.Visibility = Visibility.Collapsed;
                    BtnMarkAllRead.Visibility = Visibility.Collapsed;
                    BtnViewAllNotifications.Visibility = Visibility.Collapsed;
                }
                else
                {
                    EmptyNotifications.Visibility = Visibility.Collapsed;
                    BtnViewAllNotifications.Visibility = Visibility.Visible;

                    var hasUnread = _notifications.Any(n => !n.IsRead);
                    BtnMarkAllRead.Visibility = hasUnread ? Visibility.Visible : Visibility.Collapsed;

                    foreach (var notification in _notifications)
                    {
                        var notificationItem = CreateNotificationItem(notification);
                        NotificationList.Children.Add(notificationItem);
                    }
                }
            }
            catch (System.Exception ex)
            {
                Debug.WriteLine($"Error loading notifications: {ex.Message}");
                NotificationLoading.Visibility = Visibility.Collapsed;
                EmptyNotifications.Visibility = Visibility.Visible;
            }
        }

        private Border CreateNotificationItem(Notification notification)
        {
            var border = new Border
            {
                Padding = new Thickness(12, 10, 12, 10),
                Cursor = Cursors.Hand,
                Background = notification.IsRead
                    ? Brushes.Transparent
                    : new SolidColorBrush(Color.FromArgb(20, 139, 92, 246))
            };

            border.MouseEnter += (s, e) =>
                border.Background = (SolidColorBrush)FindResource("HoverBrush");
            border.MouseLeave += (s, e) =>
                border.Background = notification.IsRead
                    ? Brushes.Transparent
                    : new SolidColorBrush(Color.FromArgb(20, 139, 92, 246));

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Icon
            var iconBorder = new Border
            {
                Width = 32,
                Height = 32,
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(notification.PriorityColor))
            };
            var iconText = new TextBlock
            {
                Text = notification.TypeIcon,
                FontSize = 14,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new FontFamily("Segoe MDL2 Assets")
            };
            iconBorder.Child = iconText;
            Grid.SetColumn(iconBorder, 0);
            grid.Children.Add(iconBorder);

            // Content
            var contentStack = new StackPanel { Margin = new Thickness(8, 0, 0, 0) };
            var titleText = new TextBlock
            {
                Text = notification.Title,
                FontSize = 13,
                FontWeight = notification.IsRead ? FontWeights.Normal : FontWeights.SemiBold,
                Foreground = (SolidColorBrush)FindResource("TextBrush"),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            var messageText = new TextBlock
            {
                Text = notification.Message,
                FontSize = 12,
                Foreground = (SolidColorBrush)FindResource("TextSecondaryBrush"),
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 2, 0, 0)
            };
            contentStack.Children.Add(titleText);
            contentStack.Children.Add(messageText);
            Grid.SetColumn(contentStack, 1);
            grid.Children.Add(contentStack);

            // Time
            var timeText = new TextBlock
            {
                Text = notification.RelativeTime,
                FontSize = 11,
                Foreground = (SolidColorBrush)FindResource("TextMutedBrush"),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(8, 0, 0, 0)
            };
            Grid.SetColumn(timeText, 2);
            grid.Children.Add(timeText);

            border.Child = grid;

            // Click handler
            border.MouseLeftButtonUp += async (s, e) =>
            {
                if (!notification.IsRead)
                {
                    await _supabase.MarkNotificationsAsReadAsync(new List<string> { notification.Id });
                    notification.IsRead = true;
                    border.Background = Brushes.Transparent;
                    titleText.FontWeight = FontWeights.Normal;
                    await RefreshNotificationCountAsync();
                }

                // Handle action URL if present
                if (!string.IsNullOrEmpty(notification.ActionUrl))
                {
                    NotificationPopup.IsOpen = false;

                    if (notification.ActionUrl.StartsWith("omnia://"))
                    {
                        // Internal navigation
                        var page = notification.ActionUrl.Replace("omnia://", "");
                        NavigateToPage(page);
                    }
                    else if (notification.ActionUrl.StartsWith("http"))
                    {
                        // External URL
                        try
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = notification.ActionUrl,
                                UseShellExecute = true
                            });
                        }
                        catch { }
                    }
                }
            };

            return border;
        }

        private async void MarkAllNotificationsRead(object sender, RoutedEventArgs e)
        {
            try
            {
                await _supabase.MarkAllNotificationsReadAsync();

                // Update UI
                foreach (var notification in _notifications)
                {
                    notification.IsRead = true;
                }

                await LoadNotificationsAsync();
                await RefreshNotificationCountAsync();
            }
            catch (System.Exception ex)
            {
                Debug.WriteLine($"Error marking all as read: {ex.Message}");
            }
        }

        private void ViewAllNotifications(object sender, RoutedEventArgs e)
        {
            NotificationPopup.IsOpen = false;
            // Navigate to a full notifications page in Account view or dedicated view
            NavigateToPage("account");
        }

        #endregion
    }
}
