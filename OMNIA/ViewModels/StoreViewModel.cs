using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using OMNIA.Models;
using OMNIA.Services;
using OMNIA.Utils;

namespace OMNIA.ViewModels
{
    /// <summary>
    /// ViewModel for the OMNIA Store - handles themes, frames, widgets, cart, wishlist
    /// </summary>
    public class StoreViewModel : ViewModelBase, IDisposable
    {
        private readonly StoreService _storeService;
        private readonly SupabaseService _supabaseService;
        private readonly Dispatcher _dispatcher;

        #region Collections

        public ObservableCollection<Theme> Themes { get; } = new();
        public ObservableCollection<ProfileFrame> Frames { get; } = new();
        public ObservableCollection<DashboardWidget> Widgets { get; } = new();
        public ObservableCollection<StoreBundle> Bundles { get; } = new();
        public ObservableCollection<FeaturedItem> FeaturedItems { get; } = new();
        public ObservableCollection<StoreSale> ActiveSales { get; } = new();
        public ObservableCollection<CartItem> CartItems { get; } = new();
        public ObservableCollection<WishlistItem> WishlistItems { get; } = new();
        public ObservableCollection<SubscriptionTierInfo> SubscriptionTiers { get; } = new();

        #endregion

        #region Loading States

        private bool _isLoading = true;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        private bool _isLoadingThemes;
        public bool IsLoadingThemes
        {
            get => _isLoadingThemes;
            set => SetProperty(ref _isLoadingThemes, value);
        }

        private bool _isLoadingFrames;
        public bool IsLoadingFrames
        {
            get => _isLoadingFrames;
            set => SetProperty(ref _isLoadingFrames, value);
        }

        private bool _isLoadingWidgets;
        public bool IsLoadingWidgets
        {
            get => _isLoadingWidgets;
            set => SetProperty(ref _isLoadingWidgets, value);
        }

        private bool _isProcessingCart;
        public bool IsProcessingCart
        {
            get => _isProcessingCart;
            set => SetProperty(ref _isProcessingCart, value);
        }

        private string _statusMessage = "Loading store...";
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        #endregion

        #region User State

        private SubscriptionBenefits _userBenefits = new();
        public SubscriptionBenefits UserBenefits
        {
            get => _userBenefits;
            set
            {
                SetProperty(ref _userBenefits, value);
                OnPropertyChanged(nameof(UserTierDisplay));
                OnPropertyChanged(nameof(IsAuthenticated));
                OnPropertyChanged(nameof(IsFreeUser));
                OnPropertyChanged(nameof(IsProUser));
                OnPropertyChanged(nameof(IsEliteUser));
            }
        }

        public string UserTierDisplay => UserBenefits?.TierDisplayName ?? "Free";
        public bool IsAuthenticated => _supabaseService.IsAuthenticated;
        public bool IsFreeUser => UserBenefits?.IsFree ?? true;
        public bool IsProUser => UserBenefits?.IsPro ?? false;
        public bool IsEliteUser => UserBenefits?.IsElite ?? false;

        #endregion

        #region Cart State

        private int _cartItemCount;
        public int CartItemCount
        {
            get => _cartItemCount;
            set
            {
                SetProperty(ref _cartItemCount, value);
                OnPropertyChanged(nameof(HasCartItems));
            }
        }

        private CartSummary _cartSummary = new();
        public CartSummary CartSummary
        {
            get => _cartSummary;
            set => SetProperty(ref _cartSummary, value);
        }

        public bool HasCartItems => CartItemCount > 0;

        #endregion

        #region Tab/Filter State

        public enum StoreTab
        {
            Featured,
            Themes,
            Frames,
            Widgets,
            Bundles,
            Subscriptions
        }

        private StoreTab _selectedTab = StoreTab.Featured;
        public StoreTab SelectedTab
        {
            get => _selectedTab;
            set
            {
                if (SetProperty(ref _selectedTab, value))
                {
                    OnPropertyChanged(nameof(IsFeaturedTabSelected));
                    OnPropertyChanged(nameof(IsThemesTabSelected));
                    OnPropertyChanged(nameof(IsFramesTabSelected));
                    OnPropertyChanged(nameof(IsWidgetsTabSelected));
                    OnPropertyChanged(nameof(IsBundlesTabSelected));
                    OnPropertyChanged(nameof(IsSubscriptionsTabSelected));
                    LoadSelectedTabDataAsync();
                }
            }
        }

        public bool IsFeaturedTabSelected => SelectedTab == StoreTab.Featured;
        public bool IsThemesTabSelected => SelectedTab == StoreTab.Themes;
        public bool IsFramesTabSelected => SelectedTab == StoreTab.Frames;
        public bool IsWidgetsTabSelected => SelectedTab == StoreTab.Widgets;
        public bool IsBundlesTabSelected => SelectedTab == StoreTab.Bundles;
        public bool IsSubscriptionsTabSelected => SelectedTab == StoreTab.Subscriptions;

        private string _searchQuery = string.Empty;
        public string SearchQuery
        {
            get => _searchQuery;
            set
            {
                if (SetProperty(ref _searchQuery, value))
                {
                    FilterItems();
                }
            }
        }

        private string _selectedFilter = "All";
        public string SelectedFilter
        {
            get => _selectedFilter;
            set
            {
                if (SetProperty(ref _selectedFilter, value))
                {
                    FilterItems();
                }
            }
        }

        #endregion

        #region Selected Item (for detail view)

        private object? _selectedItem;
        public object? SelectedItem
        {
            get => _selectedItem;
            set
            {
                SetProperty(ref _selectedItem, value);
                OnPropertyChanged(nameof(HasSelectedItem));
            }
        }

        public bool HasSelectedItem => SelectedItem != null;

        private StoreItemDetails? _selectedItemDetails;
        public StoreItemDetails? SelectedItemDetails
        {
            get => _selectedItemDetails;
            set => SetProperty(ref _selectedItemDetails, value);
        }

        #endregion

        #region Commands

        public ICommand SelectTabCommand { get; }
        public ICommand RefreshCommand { get; }
        public ICommand SearchCommand { get; }

        // Item actions
        public ICommand SelectItemCommand { get; }
        public ICommand AddToCartCommand { get; }
        public ICommand RemoveFromCartCommand { get; }
        public ICommand ToggleWishlistCommand { get; }
        public ICommand PurchaseItemCommand { get; }
        public ICommand ApplyThemeCommand { get; }
        public ICommand ApplyFrameCommand { get; }

        // Cart actions
        public ICommand ViewCartCommand { get; }
        public ICommand CheckoutCommand { get; }
        public ICommand ClearCartCommand { get; }

        // Subscription actions
        public ICommand SubscribeCommand { get; }
        public ICommand ManageSubscriptionCommand { get; }

        // Navigation
        public ICommand CloseDetailCommand { get; }

        #endregion

        public StoreViewModel()
        {
            _supabaseService = App.SupabaseService;
            _storeService = new StoreService(_supabaseService);
            _dispatcher = Dispatcher.CurrentDispatcher;

            // Initialize commands
            SelectTabCommand = new RelayCommand(OnSelectTab);
            RefreshCommand = new RelayCommand(async _ => await RefreshStoreAsync());
            SearchCommand = new RelayCommand(_ => FilterItems());

            SelectItemCommand = new RelayCommand(OnSelectItem);
            AddToCartCommand = new RelayCommand(async p => await OnAddToCart(p));
            RemoveFromCartCommand = new RelayCommand(async p => await OnRemoveFromCart(p));
            ToggleWishlistCommand = new RelayCommand(async p => await OnToggleWishlist(p));
            PurchaseItemCommand = new RelayCommand(async p => await OnPurchaseItem(p));
            ApplyThemeCommand = new RelayCommand(async p => await OnApplyTheme(p));
            ApplyFrameCommand = new RelayCommand(async p => await OnApplyFrame(p));

            ViewCartCommand = new RelayCommand(_ => SelectedTab = StoreTab.Featured); // Show cart panel
            CheckoutCommand = new RelayCommand(async _ => await OnCheckout());
            ClearCartCommand = new RelayCommand(async _ => await OnClearCart());

            SubscribeCommand = new RelayCommand(async p => await OnSubscribe(p));
            ManageSubscriptionCommand = new RelayCommand(async _ => await OnManageSubscription());

            CloseDetailCommand = new RelayCommand(_ => SelectedItem = null);

            // Load store data
            Task.Run(LoadStoreAsync);
        }

        #region Data Loading

        private async Task LoadStoreAsync()
        {
            try
            {
                _dispatcher.Invoke(() =>
                {
                    IsLoading = true;
                    StatusMessage = "Loading store...";
                });

                // Load user benefits first
                var benefits = await _storeService.GetSubscriptionBenefitsAsync();
                _dispatcher.Invoke(() => UserBenefits = benefits);

                // Load featured content and cart in parallel
                var featuredTask = LoadFeaturedContentAsync();
                var cartTask = LoadCartAsync();
                var tiersTask = LoadSubscriptionTiersAsync();

                await Task.WhenAll(featuredTask, cartTask, tiersTask);

                _dispatcher.Invoke(() =>
                {
                    IsLoading = false;
                    StatusMessage = "Store loaded";
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Store load error: {ex.Message}");
                _dispatcher.Invoke(() =>
                {
                    IsLoading = false;
                    StatusMessage = "Failed to load store";
                });
            }
        }

        private async Task LoadFeaturedContentAsync()
        {
            try
            {
                var featuredItems = await _storeService.GetFeaturedItemsAsync();
                var sales = await _storeService.GetActiveSalesAsync();
                var bundles = await _storeService.GetBundlesAsync();

                _dispatcher.Invoke(() =>
                {
                    FeaturedItems.Clear();
                    foreach (var item in featuredItems)
                        FeaturedItems.Add(item);

                    ActiveSales.Clear();
                    foreach (var sale in sales)
                        ActiveSales.Add(sale);

                    Bundles.Clear();
                    foreach (var bundle in bundles)
                        Bundles.Add(bundle);
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Featured content load error: {ex.Message}");
            }
        }

        private async Task LoadThemesAsync()
        {
            try
            {
                _dispatcher.Invoke(() => IsLoadingThemes = true);

                var themes = await _storeService.GetThemesAsync();

                _dispatcher.Invoke(() =>
                {
                    Themes.Clear();
                    foreach (var theme in themes)
                        Themes.Add(theme);

                    IsLoadingThemes = false;
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Themes load error: {ex.Message}");
                _dispatcher.Invoke(() => IsLoadingThemes = false);
            }
        }

        private async Task LoadFramesAsync()
        {
            try
            {
                _dispatcher.Invoke(() => IsLoadingFrames = true);

                var frames = await _storeService.GetFramesAsync();

                _dispatcher.Invoke(() =>
                {
                    Frames.Clear();
                    foreach (var frame in frames)
                        Frames.Add(frame);

                    IsLoadingFrames = false;
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Frames load error: {ex.Message}");
                _dispatcher.Invoke(() => IsLoadingFrames = false);
            }
        }

        private async Task LoadWidgetsAsync()
        {
            try
            {
                _dispatcher.Invoke(() => IsLoadingWidgets = true);

                var widgets = await _storeService.GetWidgetsAsync();

                _dispatcher.Invoke(() =>
                {
                    Widgets.Clear();
                    foreach (var widget in widgets)
                        Widgets.Add(widget);

                    IsLoadingWidgets = false;
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Widgets load error: {ex.Message}");
                _dispatcher.Invoke(() => IsLoadingWidgets = false);
            }
        }

        private async Task LoadCartAsync()
        {
            try
            {
                var cartItems = await _storeService.GetCartAsync();
                var cartSummary = await _storeService.GetCartTotalAsync();

                _dispatcher.Invoke(() =>
                {
                    CartItems.Clear();
                    foreach (var item in cartItems)
                        CartItems.Add(item);

                    CartItemCount = cartItems.Count;
                    CartSummary = cartSummary;
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Cart load error: {ex.Message}");
            }
        }

        private async Task LoadWishlistAsync()
        {
            try
            {
                var wishlistItems = await _storeService.GetWishlistAsync();

                _dispatcher.Invoke(() =>
                {
                    WishlistItems.Clear();
                    foreach (var item in wishlistItems)
                        WishlistItems.Add(item);
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Wishlist load error: {ex.Message}");
            }
        }

        private async Task LoadSubscriptionTiersAsync()
        {
            try
            {
                var tiers = await _storeService.GetSubscriptionTiersAsync();

                _dispatcher.Invoke(() =>
                {
                    SubscriptionTiers.Clear();
                    foreach (var tier in tiers)
                        SubscriptionTiers.Add(tier);
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Subscription tiers load error: {ex.Message}");
            }
        }

        private async void LoadSelectedTabDataAsync()
        {
            switch (SelectedTab)
            {
                case StoreTab.Themes when Themes.Count == 0:
                    await LoadThemesAsync();
                    break;
                case StoreTab.Frames when Frames.Count == 0:
                    await LoadFramesAsync();
                    break;
                case StoreTab.Widgets when Widgets.Count == 0:
                    await LoadWidgetsAsync();
                    break;
                case StoreTab.Subscriptions when SubscriptionTiers.Count == 0:
                    await LoadSubscriptionTiersAsync();
                    break;
            }
        }

        private async Task RefreshStoreAsync()
        {
            IsLoading = true;
            StatusMessage = "Refreshing...";

            // Clear caches
            Themes.Clear();
            Frames.Clear();
            Widgets.Clear();

            await LoadStoreAsync();
        }

        #endregion

        #region Command Handlers

        private void OnSelectTab(object? parameter)
        {
            if (parameter is string tabName && Enum.TryParse<StoreTab>(tabName, out var tab))
            {
                SelectedTab = tab;
            }
            else if (parameter is StoreTab storeTab)
            {
                SelectedTab = storeTab;
            }
        }

        private async void OnSelectItem(object? parameter)
        {
            if (parameter == null) return;

            SelectedItem = parameter;

            // Determine item type and ID
            string? itemType = null;
            string? itemId = null;

            switch (parameter)
            {
                case Theme theme:
                    itemType = "theme";
                    itemId = theme.Id;
                    break;
                case ProfileFrame frame:
                    itemType = "frame";
                    itemId = frame.Id;
                    break;
                case DashboardWidget widget:
                    itemType = "widget";
                    itemId = widget.Id;
                    break;
                case StoreBundle bundle:
                    itemType = "bundle";
                    itemId = bundle.Id;
                    break;
            }

            if (itemType != null && itemId != null)
            {
                var details = await _storeService.GetItemDetailsAsync(itemType, itemId);
                _dispatcher.Invoke(() => SelectedItemDetails = details);
            }
        }

        private async Task OnAddToCart(object? parameter)
        {
            if (parameter == null || IsProcessingCart) return;

            IsProcessingCart = true;
            string? itemType = null;
            string? itemId = null;

            switch (parameter)
            {
                case Theme theme:
                    itemType = "theme";
                    itemId = theme.Id;
                    break;
                case ProfileFrame frame:
                    itemType = "frame";
                    itemId = frame.Id;
                    break;
                case DashboardWidget widget:
                    itemType = "widget";
                    itemId = widget.Id;
                    break;
            }

            if (itemType != null && itemId != null)
            {
                var success = await _storeService.AddToCartAsync(itemType, itemId);
                if (success)
                {
                    await LoadCartAsync();
                    StatusMessage = "Added to cart!";
                }
                else
                {
                    StatusMessage = "Failed to add to cart";
                }
            }

            IsProcessingCart = false;
        }

        private async Task OnRemoveFromCart(object? parameter)
        {
            if (parameter is not CartItem cartItem || IsProcessingCart) return;

            IsProcessingCart = true;

            var success = await _storeService.RemoveFromCartAsync(cartItem.ItemType, cartItem.ItemId);
            if (success)
            {
                await LoadCartAsync();
                StatusMessage = "Removed from cart";
            }

            IsProcessingCart = false;
        }

        private async Task OnToggleWishlist(object? parameter)
        {
            if (parameter == null) return;

            string? itemType = null;
            string? itemId = null;

            switch (parameter)
            {
                case Theme theme:
                    itemType = "theme";
                    itemId = theme.Id;
                    break;
                case ProfileFrame frame:
                    itemType = "frame";
                    itemId = frame.Id;
                    break;
                case DashboardWidget widget:
                    itemType = "widget";
                    itemId = widget.Id;
                    break;
                case WishlistItem wishlistItem:
                    itemType = wishlistItem.ItemType;
                    itemId = wishlistItem.ItemId;
                    break;
            }

            if (itemType != null && itemId != null)
            {
                await _storeService.ToggleWishlistAsync(itemType, itemId);
                await LoadWishlistAsync();
            }
        }

        private async Task OnPurchaseItem(object? parameter)
        {
            if (parameter == null) return;

            string? itemType = null;
            string? itemId = null;

            switch (parameter)
            {
                case Theme theme:
                    itemType = "theme";
                    itemId = theme.Id;
                    break;
                case ProfileFrame frame:
                    itemType = "frame";
                    itemId = frame.Id;
                    break;
                case DashboardWidget widget:
                    itemType = "widget";
                    itemId = widget.Id;
                    break;
            }

            if (itemType != null && itemId != null)
            {
                var result = await _storeService.PurchaseItemAsync(itemType, itemId);
                if (result.Success)
                {
                    StatusMessage = "Purchase successful!";
                    // Refresh the relevant collection
                    await RefreshCurrentTabAsync();
                }
                else if (result.RequiresPayment)
                {
                    // Item requires payment - add to cart instead
                    await OnAddToCart(parameter);
                }
                else
                {
                    StatusMessage = result.Error ?? "Purchase failed";
                }
            }
        }

        private async Task OnApplyTheme(object? parameter)
        {
            if (parameter is not Theme theme) return;

            var success = await _storeService.SetActiveThemeAsync(theme.Id);
            if (success)
            {
                // Update local state
                foreach (var t in Themes)
                    t.IsActiveTheme = t.Id == theme.Id;

                StatusMessage = $"Applied theme: {theme.Name}";
            }
            else
            {
                StatusMessage = "Failed to apply theme";
            }
        }

        private async Task OnApplyFrame(object? parameter)
        {
            if (parameter is not ProfileFrame frame) return;

            var success = await _storeService.SetActiveFrameAsync(frame.Id);
            if (success)
            {
                // Update local state
                foreach (var f in Frames)
                    f.IsActive = f.Id == frame.Id;

                StatusMessage = $"Applied frame: {frame.Name}";
            }
            else
            {
                StatusMessage = "Failed to apply frame";
            }
        }

        private async Task OnCheckout()
        {
            if (!HasCartItems || IsProcessingCart) return;

            IsProcessingCart = true;
            StatusMessage = "Processing checkout...";

            var result = await _storeService.CheckoutCartAsync();

            if (result.Success && !string.IsNullOrEmpty(result.CheckoutUrl))
            {
                // Open Stripe checkout in browser
                Process.Start(new ProcessStartInfo
                {
                    FileName = result.CheckoutUrl,
                    UseShellExecute = true
                });
                StatusMessage = "Checkout opened in browser";
            }
            else if (result.FreeItemsGranted > 0)
            {
                StatusMessage = $"Claimed {result.FreeItemsGranted} free items!";
                await LoadCartAsync();
            }
            else
            {
                StatusMessage = result.Error ?? "Checkout failed";
            }

            IsProcessingCart = false;
        }

        private async Task OnClearCart()
        {
            if (!HasCartItems || IsProcessingCart) return;

            IsProcessingCart = true;

            var success = await _storeService.ClearCartAsync();
            if (success)
            {
                await LoadCartAsync();
                StatusMessage = "Cart cleared";
            }

            IsProcessingCart = false;
        }

        private async Task OnSubscribe(object? parameter)
        {
            if (parameter == null) return;

            string? tier = null;
            bool isYearly = false;

            if (parameter is string tierString)
            {
                // Format: "pro_monthly" or "elite_yearly"
                var parts = tierString.Split('_');
                if (parts.Length >= 1)
                {
                    tier = parts[0];
                    isYearly = parts.Length > 1 && parts[1] == "yearly";
                }
            }
            else if (parameter is SubscriptionTierInfo tierInfo)
            {
                tier = tierInfo.Id;
            }

            if (tier != null)
            {
                StatusMessage = "Opening subscription checkout...";

                var result = await _storeService.StartSubscriptionCheckoutAsync(tier, isYearly);

                if (result.Success && !string.IsNullOrEmpty(result.CheckoutUrl))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = result.CheckoutUrl,
                        UseShellExecute = true
                    });
                }
                else
                {
                    StatusMessage = result.Error ?? "Failed to start subscription";
                }
            }
        }

        private async Task OnManageSubscription()
        {
            var portalUrl = await _storeService.GetBillingPortalUrlAsync();

            if (!string.IsNullOrEmpty(portalUrl))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = portalUrl,
                    UseShellExecute = true
                });
            }
            else
            {
                StatusMessage = "Could not open billing portal";
            }
        }

        #endregion

        #region Filtering

        private void FilterItems()
        {
            // Filtering is handled via CollectionViewSource in XAML
            // This method triggers the filter refresh
            OnPropertyChanged(nameof(Themes));
            OnPropertyChanged(nameof(Frames));
            OnPropertyChanged(nameof(Widgets));
        }

        public bool FilterTheme(Theme theme)
        {
            if (!string.IsNullOrEmpty(SearchQuery))
            {
                if (!theme.Name.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) &&
                    !(theme.Description?.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) ?? false))
                    return false;
            }

            return SelectedFilter switch
            {
                "Free" => theme.IsFree,
                "Owned" => theme.IsOwned,
                "Premium" => !theme.IsFree,
                _ => true
            };
        }

        public bool FilterFrame(ProfileFrame frame)
        {
            if (!string.IsNullOrEmpty(SearchQuery))
            {
                if (!frame.Name.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) &&
                    !(frame.Description?.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) ?? false))
                    return false;
            }

            return SelectedFilter switch
            {
                "Free" => frame.IsFree,
                "Owned" => frame.IsOwned,
                "Premium" => !frame.IsFree,
                _ => true
            };
        }

        public bool FilterWidget(DashboardWidget widget)
        {
            if (!string.IsNullOrEmpty(SearchQuery))
            {
                if (!widget.Name.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) &&
                    !(widget.Description?.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) ?? false))
                    return false;
            }

            return SelectedFilter switch
            {
                "Free" => widget.IsFree,
                "Owned" => widget.IsOwned,
                "Premium" => !widget.IsFree,
                _ => true
            };
        }

        #endregion

        #region Helpers

        private async Task RefreshCurrentTabAsync()
        {
            switch (SelectedTab)
            {
                case StoreTab.Themes:
                    await LoadThemesAsync();
                    break;
                case StoreTab.Frames:
                    await LoadFramesAsync();
                    break;
                case StoreTab.Widgets:
                    await LoadWidgetsAsync();
                    break;
                case StoreTab.Featured:
                    await LoadFeaturedContentAsync();
                    break;
            }
        }

        #endregion

        public void Dispose()
        {
            // Cleanup if needed
        }
    }
}
