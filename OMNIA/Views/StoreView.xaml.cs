using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using OMNIA.Models;
using OMNIA.Services;

namespace OMNIA.Views
{
    public partial class StoreView : Page
    {
        private readonly SupabaseService _supabase;
        private readonly StoreService _storeService;
        private List<Theme> _allThemes = new();
        private List<DashboardWidget> _allWidgets = new();
        private ObservableCollection<CartItem> _cartItems = new();
        private string _currentFilter = "All";
        private bool _isLoading = false;
        private bool _hasLoadedOnce = false;
        private DispatcherTimer? _toastTimer;

        public StoreView()
        {
            InitializeComponent();
            _supabase = App.SupabaseService;
            _storeService = App.StoreService;
            DataContext = this;
            CartPanel.CartItems = _cartItems;
            Loaded += StoreView_Loaded;
        }

        public bool IsFreeUser => _supabase.CurrentProfile?.IsSubscriptionActive != true;
        public bool HasCartItems => _cartItems.Count > 0;
        public int CartItemCount => _cartItems.Count;

        private async void StoreView_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateProBannerVisibility();
            if (!_hasLoadedOnce) await LoadStoreDataAsync();
            else RestoreActiveTabVisibility();
        }

        private async Task LoadStoreDataAsync()
        {
            if (_isLoading) return;
            _isLoading = true;
            ShowLoading(true);

            try
            {
                // Load themes using original method
                var storeData = await _supabase.GetStoreDataAsync();
                if (storeData != null)
                {
                    _allThemes = storeData.Themes ?? new List<Theme>();
                }

                // Load widgets using original method
                _allWidgets = await _supabase.GetAvailableWidgetsAsync() ?? new List<DashboardWidget>();

                // Load cart
                try
                {
                    var cartItems = await _storeService.GetCartAsync();
                    _cartItems.Clear();
                    foreach (var item in cartItems)
                        _cartItems.Add(item);
                    await UpdateCartSummary();
                }
                catch { /* Cart may not be available */ }

                _hasLoadedOnce = true;
                ApplyFiltersAndSort();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error loading store: {ex.Message}");
                ShowEmpty("Failed to load store data");
            }
            finally
            {
                _isLoading = false;
                ShowLoading(false);
            }
        }

        public async Task RefreshStoreDataAsync()
        {
            _hasLoadedOnce = false;
            await LoadStoreDataAsync();
        }

        private void UpdateProBannerVisibility()
        {
            ProBanner.Visibility = (_supabase.CurrentProfile?.IsSubscriptionActive == true)
                ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Tab_Checked(object sender, RoutedEventArgs e)
        {
            if (ThemesPanel == null || WidgetsPanel == null || _isLoading) return;

            if (sender is RadioButton tab)
            {
                ThemesPanel.Visibility = Visibility.Collapsed;
                WidgetsPanel.Visibility = Visibility.Collapsed;

                if (tab == TabThemes) ThemesPanel.Visibility = Visibility.Visible;
                else if (tab == TabWidgets) WidgetsPanel.Visibility = Visibility.Visible;

                if (_hasLoadedOnce) ApplyFiltersAndSort();
            }
        }

        private void RestoreActiveTabVisibility()
        {
            if (ThemesPanel == null) return;
            ThemesPanel.Visibility = Visibility.Collapsed;
            WidgetsPanel.Visibility = Visibility.Collapsed;

            if (TabThemes?.IsChecked == true) ThemesPanel.Visibility = Visibility.Visible;
            else if (TabWidgets?.IsChecked == true) WidgetsPanel.Visibility = Visibility.Visible;
            else ThemesPanel.Visibility = Visibility.Visible;
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (FilterCombo == null || _isLoading || !_hasLoadedOnce) return;
            if (FilterCombo.SelectedItem is ComboBoxItem item)
            {
                _currentFilter = item.Content?.ToString() ?? "All";
                ApplyFiltersAndSort();
            }
        }

        private void ApplyFiltersAndSort()
        {
            if (ThemesGrid == null) return;

            if (TabThemes?.IsChecked == true)
            {
                var filtered = FilterThemes(_allThemes);
                ThemesGrid.ItemsSource = filtered;
                ShowEmpty(filtered.Count == 0 ? "No themes match your filter" : null);
            }
            else if (TabWidgets?.IsChecked == true)
            {
                var filtered = FilterWidgets(_allWidgets);
                WidgetsGrid.ItemsSource = filtered;
                ShowEmpty(filtered.Count == 0 ? "No widgets match your filter" : null);
            }
        }

        private List<Theme> FilterThemes(List<Theme> themes) => _currentFilter switch
        {
            "Owned" => themes.Where(t => t.IsOwned || t.CanAccess).ToList(),
            "Free" => themes.Where(t => t.PriceCents == 0).ToList(),
            "Premium" => themes.Where(t => !string.IsNullOrEmpty(t.RequiresSubscription)).ToList(),
            _ => themes
        };

        private List<DashboardWidget> FilterWidgets(List<DashboardWidget> widgets) => _currentFilter switch
        {
            "Owned" => widgets.Where(w => w.IsOwned).ToList(),
            "Free" => widgets.Where(w => w.PriceCents == 0).ToList(),
            "Premium" => widgets.Where(w => !string.IsNullOrEmpty(w.RequiresSubscription)).ToList(),
            _ => widgets
        };

        private void ThemeCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement el && el.Tag is Theme theme)
                ItemDetailModal.ShowTheme(theme);
        }

        private async void ThemeAction_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Theme theme)
            {
                btn.IsEnabled = false;
                try
                {
                    if (theme.IsActiveTheme) return;
                    else if (theme.IsOwned || theme.CanAccess)
                    {
                        var success = await _storeService.SetActiveThemeAsync(theme.Id);
                        if (success)
                        {
                            if (theme.ThemeData != null) App.ApplyTheme(theme.ThemeData);
                            ShowToast("Theme applied!", "✓", "#22C55E");
                            await RefreshStoreDataAsync();
                        }
                    }
                    else if (theme.PriceCents > 0)
                        await AddToCart("theme", theme.Id, theme.Name);
                    else
                    {
                        var result = await _storeService.ClaimFreeItemAsync("theme", theme.Id);
                        if (result.Success)
                        {
                            ShowToast("Theme unlocked!", "✓", "#22C55E");
                            await RefreshStoreDataAsync();
                        }
                    }
                }
                finally { btn.IsEnabled = true; }
            }
        }

        private async void AddToWishlist_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Theme theme)
            {
                var success = await _storeService.ToggleWishlistAsync("theme", theme.Id);
                if (success) ShowToast("Added to wishlist", "♡", "#EC4899");
            }
            e.Handled = true;
        }

        private void WidgetCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement el && el.Tag is DashboardWidget widget)
                ItemDetailModal.ShowWidget(widget);
        }

        private async void WidgetAction_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is DashboardWidget widget)
            {
                btn.IsEnabled = false;
                try
                {
                    if (widget.IsOwned || widget.CanAccess)
                    {
                        var success = await _supabase.AddWidgetToDashboardAsync(widget.Id, 0, 0);
                        if (success) ShowToast("Widget added to dashboard!", "✓", "#22C55E");
                    }
                    else if (widget.PriceCents > 0)
                        await AddToCart("widget", widget.Id, widget.Name);
                    else
                    {
                        var result = await _storeService.ClaimFreeItemAsync("widget", widget.Id);
                        if (result.Success)
                        {
                            ShowToast("Widget unlocked!", "✓", "#22C55E");
                            await RefreshStoreDataAsync();
                        }
                    }
                }
                finally { btn.IsEnabled = true; }
            }
        }

        private async void CartButton_Click(object sender, RoutedEventArgs e)
        {
            await UpdateCartSummary();
            CartPanel.Open();
        }

        private async Task AddToCart(string itemType, string itemId, string itemName)
        {
            var success = await _storeService.AddToCartAsync(itemType, itemId);
            if (success)
            {
                var cartItems = await _storeService.GetCartAsync();
                _cartItems.Clear();
                foreach (var item in cartItems) _cartItems.Add(item);
                await UpdateCartSummary();
                ShowToast($"{itemName} added to cart!", "🛒", "#8B5CF6");
            }
            else ShowToast("Failed to add to cart", "✕", "#EF4444");
        }

        private async Task UpdateCartSummary()
        {
            try
            {
                var summary = await _storeService.GetCartTotalAsync();
                CartPanel.UpdateSummary(summary);
            }
            catch (Exception ex) { Debug.WriteLine($"Cart error: {ex.Message}"); }
        }

        private void ShowToast(string message, string icon = "✓", string iconColor = "#22C55E")
        {
            ToastMessage.Text = message;
            ToastIcon.Text = icon;
            ToastIcon.Foreground = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(iconColor));

            ToastContainer.Visibility = Visibility.Visible;
            ToastContainer.Opacity = 0;

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(200));
            ToastContainer.BeginAnimation(OpacityProperty, fadeIn);

            _toastTimer?.Stop();
            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            _toastTimer.Tick += (s, e) =>
            {
                _toastTimer.Stop();
                var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(300));
                fadeOut.Completed += (s2, e2) => ToastContainer.Visibility = Visibility.Collapsed;
                ToastContainer.BeginAnimation(OpacityProperty, fadeOut);
            };
            _toastTimer.Start();
        }

        private void ShowLoading(bool show)
        {
            LoadingPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (show)
            {
                ThemesPanel.Visibility = Visibility.Collapsed;
                WidgetsPanel.Visibility = Visibility.Collapsed;
                EmptyPanel.Visibility = Visibility.Collapsed;
            }
            else RestoreActiveTabVisibility();
        }

        private void ShowEmpty(string? message)
        {
            if (string.IsNullOrEmpty(message)) EmptyPanel.Visibility = Visibility.Collapsed;
            else { EmptyText.Text = message; EmptyPanel.Visibility = Visibility.Visible; }
        }

        private async void UpgradePro_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = await _storeService.StartSubscriptionCheckoutAsync("pro", false);
                if (result.Success && !string.IsNullOrEmpty(result.CheckoutUrl))
                {
                    Process.Start(new ProcessStartInfo { FileName = result.CheckoutUrl, UseShellExecute = true });
                }
            }
            catch (Exception ex) { ShowToast($"Checkout error: {ex.Message}", "✕", "#EF4444"); }
        }
    }
}
