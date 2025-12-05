using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using OMNIA.Models;

namespace OMNIA.Services
{
    /// <summary>
    /// Service for OMNIA Store operations - themes, frames, widgets, cart, wishlist, reviews
    /// </summary>
    public class StoreService
    {
        private readonly HttpClient _httpClient;
        private readonly SupabaseService _supabaseService;
        private const int HttpTimeoutSeconds = 30;

        // Cache for subscription benefits (refreshed periodically)
        private SubscriptionBenefits? _cachedBenefits;
        private DateTime _benefitsCacheTime;
        private readonly TimeSpan _benefitsCacheDuration = TimeSpan.FromMinutes(5);

        public StoreService(SupabaseService supabaseService)
        {
            _supabaseService = supabaseService;
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(HttpTimeoutSeconds);
            _httpClient.DefaultRequestHeaders.Add("apikey", SupabaseConfig.AnonKey);
        }

        #region Helper Methods

        /// <summary>
        /// Creates an authorized HttpRequestMessage for authenticated requests
        /// </summary>
        private HttpRequestMessage CreateAuthorizedRequest(HttpMethod method, string url)
        {
            var request = new HttpRequestMessage(method, url);
            if (_supabaseService.IsAuthenticated && _supabaseService.CurrentSession?.AccessToken != null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _supabaseService.CurrentSession.AccessToken);
            }
            return request;
        }

        /// <summary>
        /// Calls a Supabase RPC function
        /// </summary>
        private async Task<T?> CallRpcAsync<T>(string functionName, object? parameters = null)
        {
            var url = $"{SupabaseConfig.RestUrl}/rpc/{functionName}";
            using var request = CreateAuthorizedRequest(HttpMethod.Post, url);

            if (parameters != null)
            {
                var json = JsonConvert.SerializeObject(parameters);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }
            else
            {
                request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            }

            var response = await _httpClient.SendAsync(request);
            var responseJson = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                return JsonConvert.DeserializeObject<T>(responseJson);
            }

            System.Diagnostics.Debug.WriteLine($"RPC Error ({functionName}): {response.StatusCode} - {responseJson}");
            return default;
        }

        /// <summary>
        /// Calls an RPC function that returns a single result or null
        /// </summary>
        private async Task<T?> CallRpcSingleAsync<T>(string functionName, object? parameters = null) where T : class
        {
            return await CallRpcAsync<T>(functionName, parameters);
        }

        /// <summary>
        /// Calls an RPC function that returns a list
        /// </summary>
        private async Task<List<T>> CallRpcListAsync<T>(string functionName, object? parameters = null)
        {
            var result = await CallRpcAsync<List<T>>(functionName, parameters);
            return result ?? new List<T>();
        }

        #endregion

        #region Subscription & Benefits

        /// <summary>
        /// Get the current user's subscription benefits
        /// </summary>
        public async Task<SubscriptionBenefits> GetSubscriptionBenefitsAsync(bool forceRefresh = false)
        {
            // Return cached if available and not expired
            if (!forceRefresh && _cachedBenefits != null &&
                DateTime.UtcNow - _benefitsCacheTime < _benefitsCacheDuration)
            {
                return _cachedBenefits;
            }

            var benefits = await CallRpcSingleAsync<SubscriptionBenefits>("get_subscription_benefits");

            if (benefits != null)
            {
                _cachedBenefits = benefits;
                _benefitsCacheTime = DateTime.UtcNow;
                return benefits;
            }

            // Return default free tier if not authenticated or error
            return new SubscriptionBenefits
            {
                UserTier = "free",
                TierDisplayName = "Free",
                Features = new List<string> { "Basic themes", "Limited widgets", "Community support" }
            };
        }

        /// <summary>
        /// Check if user can access a specific item
        /// </summary>
        public async Task<ItemAccessResult> CheckItemAccessAsync(string itemType, string itemId)
        {
            var result = await CallRpcSingleAsync<ItemAccessResult>("can_access_item", new
            {
                p_item_type = itemType,
                p_item_id = itemId
            });

            return result ?? new ItemAccessResult
            {
                CanAccess = false,
                AccessReason = "Unable to check access",
                UserTier = "free"
            };
        }

        /// <summary>
        /// Get all subscription tier information
        /// </summary>
        public async Task<List<SubscriptionTierInfo>> GetSubscriptionTiersAsync()
        {
            return await CallRpcListAsync<SubscriptionTierInfo>("get_subscription_tiers");
        }

        #endregion

        #region Themes

        /// <summary>
        /// Get all themes with access information for current user
        /// </summary>
        public async Task<List<Theme>> GetThemesAsync()
        {
            return await CallRpcListAsync<Theme>("get_themes_with_access");
        }

        /// <summary>
        /// Get a specific theme by ID with full details
        /// </summary>
        public async Task<Theme?> GetThemeByIdAsync(string themeId)
        {
            var themes = await CallRpcListAsync<Theme>("get_themes_with_access", new { p_theme_id = themeId });
            return themes.Count > 0 ? themes[0] : null;
        }

        /// <summary>
        /// Set the user's active theme
        /// </summary>
        public async Task<bool> SetActiveThemeAsync(string themeId)
        {
            var result = await CallRpcAsync<Dictionary<string, object>>("set_active_theme", new { p_theme_id = themeId });
            return result?.ContainsKey("success") == true && (bool)result["success"];
        }

        /// <summary>
        /// Get the user's currently active theme
        /// </summary>
        public async Task<Theme?> GetActiveThemeAsync()
        {
            var themes = await GetThemesAsync();
            return themes.Find(t => t.IsActiveTheme);
        }

        #endregion

        #region Profile Frames

        /// <summary>
        /// Get all frames with access information for current user
        /// </summary>
        public async Task<List<ProfileFrame>> GetFramesAsync()
        {
            return await CallRpcListAsync<ProfileFrame>("get_frames_with_access");
        }

        /// <summary>
        /// Get a specific frame by ID
        /// </summary>
        public async Task<ProfileFrame?> GetFrameByIdAsync(string frameId)
        {
            var frames = await CallRpcListAsync<ProfileFrame>("get_frames_with_access", new { p_frame_id = frameId });
            return frames.Count > 0 ? frames[0] : null;
        }

        /// <summary>
        /// Set the user's active profile frame
        /// </summary>
        public async Task<bool> SetActiveFrameAsync(string frameId)
        {
            var result = await CallRpcAsync<Dictionary<string, object>>("set_active_frame", new { p_frame_id = frameId });
            return result?.ContainsKey("success") == true && (bool)result["success"];
        }

        /// <summary>
        /// Get the user's currently active frame
        /// </summary>
        public async Task<ProfileFrame?> GetActiveFrameAsync()
        {
            var frames = await GetFramesAsync();
            return frames.Find(f => f.IsActive);
        }

        #endregion

        #region Widgets

        /// <summary>
        /// Get all widgets with access information for current user
        /// </summary>
        public async Task<List<DashboardWidget>> GetWidgetsAsync()
        {
            return await CallRpcListAsync<DashboardWidget>("get_widgets_with_access");
        }

        /// <summary>
        /// Get widgets by category
        /// </summary>
        public async Task<List<DashboardWidget>> GetWidgetsByCategoryAsync(string category)
        {
            var widgets = await GetWidgetsAsync();
            return widgets.FindAll(w => w.Category?.ToLower() == category.ToLower());
        }

        /// <summary>
        /// Get a specific widget by ID
        /// </summary>
        public async Task<DashboardWidget?> GetWidgetByIdAsync(string widgetId)
        {
            var widgets = await CallRpcListAsync<DashboardWidget>("get_widgets_with_access", new { p_widget_id = widgetId });
            return widgets.Count > 0 ? widgets[0] : null;
        }

        #endregion

        #region Shopping Cart

        /// <summary>
        /// Add an item to the cart
        /// </summary>
        public async Task<bool> AddToCartAsync(string itemType, string itemId)
        {
            var result = await CallRpcAsync<Dictionary<string, object>>("add_to_cart", new
            {
                p_item_type = itemType,
                p_item_id = itemId
            });

            return result?.ContainsKey("success") == true && (bool)result["success"];
        }

        /// <summary>
        /// Remove an item from the cart
        /// </summary>
        public async Task<bool> RemoveFromCartAsync(string itemType, string itemId)
        {
            var result = await CallRpcAsync<Dictionary<string, object>>("remove_from_cart", new
            {
                p_item_type = itemType,
                p_item_id = itemId
            });

            return result?.ContainsKey("success") == true && (bool)result["success"];
        }

        /// <summary>
        /// Get all items in the cart
        /// </summary>
        public async Task<List<CartItem>> GetCartAsync()
        {
            return await CallRpcListAsync<CartItem>("get_cart");
        }

        /// <summary>
        /// Get cart totals
        /// </summary>
        public async Task<CartSummary> GetCartTotalAsync()
        {
            var result = await CallRpcSingleAsync<CartSummary>("get_cart_total");
            return result ?? new CartSummary();
        }

        /// <summary>
        /// Clear all items from the cart
        /// </summary>
        public async Task<bool> ClearCartAsync()
        {
            var result = await CallRpcAsync<Dictionary<string, object>>("clear_cart");
            return result?.ContainsKey("success") == true && (bool)result["success"];
        }

        /// <summary>
        /// Checkout the cart (initiates Stripe checkout)
        /// </summary>
        public async Task<CartCheckoutResult> CheckoutCartAsync()
        {
            var result = await CallRpcSingleAsync<CartCheckoutResult>("checkout_cart");
            return result ?? new CartCheckoutResult
            {
                Success = false,
                Error = "Failed to initiate checkout"
            };
        }

        #endregion

        #region Wishlist

        /// <summary>
        /// Toggle an item in the wishlist (add/remove)
        /// </summary>
        public async Task<bool> ToggleWishlistAsync(string itemType, string itemId)
        {
            var result = await CallRpcAsync<Dictionary<string, object>>("toggle_wishlist", new
            {
                p_item_type = itemType,
                p_item_id = itemId
            });

            return result?.ContainsKey("success") == true && (bool)result["success"];
        }

        /// <summary>
        /// Get all wishlist items
        /// </summary>
        public async Task<List<WishlistItem>> GetWishlistAsync()
        {
            return await CallRpcListAsync<WishlistItem>("get_wishlist");
        }

        /// <summary>
        /// Check if an item is in the wishlist
        /// </summary>
        public async Task<bool> IsInWishlistAsync(string itemType, string itemId)
        {
            var wishlist = await GetWishlistAsync();
            return wishlist.Exists(w => w.ItemType == itemType && w.ItemId == itemId);
        }

        /// <summary>
        /// Update wishlist item notes
        /// </summary>
        public async Task<bool> UpdateWishlistNotesAsync(string itemType, string itemId, string notes)
        {
            var result = await CallRpcAsync<Dictionary<string, object>>("update_wishlist_notes", new
            {
                p_item_type = itemType,
                p_item_id = itemId,
                p_notes = notes
            });

            return result?.ContainsKey("success") == true && (bool)result["success"];
        }

        #endregion

        #region Bundles

        /// <summary>
        /// Get all available bundles
        /// </summary>
        public async Task<List<StoreBundle>> GetBundlesAsync()
        {
            return await CallRpcListAsync<StoreBundle>("get_bundles");
        }

        /// <summary>
        /// Get a specific bundle with its items
        /// </summary>
        public async Task<StoreBundle?> GetBundleByIdAsync(string bundleId)
        {
            var bundles = await CallRpcListAsync<StoreBundle>("get_bundles", new { p_bundle_id = bundleId });
            return bundles.Count > 0 ? bundles[0] : null;
        }

        /// <summary>
        /// Purchase a bundle
        /// </summary>
        public async Task<PurchaseResult> PurchaseBundleAsync(string bundleId)
        {
            var result = await CallRpcSingleAsync<PurchaseResult>("purchase_bundle", new { p_bundle_id = bundleId });
            return result ?? new PurchaseResult { Success = false, Error = "Failed to purchase bundle" };
        }

        #endregion

        #region Featured & Sales

        /// <summary>
        /// Get featured items for the store homepage
        /// </summary>
        public async Task<List<FeaturedItem>> GetFeaturedItemsAsync()
        {
            return await CallRpcListAsync<FeaturedItem>("get_featured_items");
        }

        /// <summary>
        /// Get active sales
        /// </summary>
        public async Task<List<StoreSale>> GetActiveSalesAsync()
        {
            return await CallRpcListAsync<StoreSale>("get_active_sales");
        }

        /// <summary>
        /// Get sale price for an item (if applicable)
        /// </summary>
        public async Task<SalePriceInfo?> GetSalePriceAsync(string itemType, string itemId)
        {
            return await CallRpcSingleAsync<SalePriceInfo>("get_sale_price", new
            {
                p_item_type = itemType,
                p_item_id = itemId
            });
        }

        #endregion

        #region Recently Viewed

        /// <summary>
        /// Track that user viewed an item
        /// </summary>
        public async Task TrackItemViewAsync(string itemType, string itemId)
        {
            await CallRpcAsync<object>("track_item_view", new
            {
                p_item_type = itemType,
                p_item_id = itemId
            });
        }

        /// <summary>
        /// Get user's recently viewed items
        /// </summary>
        public async Task<List<RecentlyViewedItem>> GetRecentlyViewedAsync(int limit = 10)
        {
            return await CallRpcListAsync<RecentlyViewedItem>("get_recently_viewed", new { p_limit = limit });
        }

        #endregion

        #region Store Data Aggregation

        /// <summary>
        /// Get comprehensive store data for homepage
        /// </summary>
        public async Task<StoreData> GetStoreDataAsync()
        {
            // Fetch multiple data in parallel for performance
            var themesTask = GetThemesAsync();
            var benefitsTask = GetSubscriptionBenefitsAsync();
            var featuredTask = GetFeaturedItemsAsync();

            await Task.WhenAll(themesTask, benefitsTask, featuredTask);

            var benefits = benefitsTask.Result;

            return new StoreData
            {
                Themes = themesTask.Result,
                UserTier = benefits.UserTier,
                IsAuthenticated = _supabaseService.IsAuthenticated,
                ActiveTheme = themesTask.Result.Find(t => t.IsActiveTheme)?.Id ?? "default"
            };
        }

        /// <summary>
        /// Get item details with all metadata (sale info, ownership)
        /// </summary>
        public async Task<StoreItemDetails> GetItemDetailsAsync(string itemType, string itemId)
        {
            // Track the view
            _ = TrackItemViewAsync(itemType, itemId);

            // Fetch data in parallel
            var accessTask = CheckItemAccessAsync(itemType, itemId);
            var saleTask = GetSalePriceAsync(itemType, itemId);
            var wishlistTask = IsInWishlistAsync(itemType, itemId);

            await Task.WhenAll(accessTask, saleTask, wishlistTask);

            // Get the actual item based on type
            object? item = itemType.ToLower() switch
            {
                "theme" => await GetThemeByIdAsync(itemId),
                "frame" => await GetFrameByIdAsync(itemId),
                "widget" => await GetWidgetByIdAsync(itemId),
                "bundle" => await GetBundleByIdAsync(itemId),
                _ => null
            };

            return new StoreItemDetails
            {
                Success = item != null,
                Item = item,
                Sale = saleTask.Result,
                IsOwned = accessTask.Result.IsOwned,
                IsInWishlist = wishlistTask.Result
            };
        }

        #endregion

        #region Purchase Operations

        /// <summary>
        /// Purchase an individual item
        /// </summary>
        public async Task<PurchaseResult> PurchaseItemAsync(string itemType, string itemId)
        {
            var result = await CallRpcSingleAsync<PurchaseResult>("purchase_item", new
            {
                p_item_type = itemType,
                p_item_id = itemId
            });

            // Invalidate benefits cache on purchase
            _cachedBenefits = null;

            return result ?? new PurchaseResult { Success = false, Error = "Purchase failed" };
        }

        /// <summary>
        /// Claim a free item
        /// </summary>
        public async Task<PurchaseResult> ClaimFreeItemAsync(string itemType, string itemId)
        {
            var result = await CallRpcSingleAsync<PurchaseResult>("claim_free_item", new
            {
                p_item_type = itemType,
                p_item_id = itemId
            });

            return result ?? new PurchaseResult { Success = false, Error = "Failed to claim item" };
        }

        #endregion

        #region Subscription Management

        /// <summary>
        /// Start subscription checkout (redirects to Stripe)
        /// </summary>
        public async Task<CartCheckoutResult> StartSubscriptionCheckoutAsync(string tier, bool isYearly = false)
        {
            var result = await CallRpcSingleAsync<CartCheckoutResult>("start_subscription_checkout", new
            {
                p_tier = tier,
                p_is_yearly = isYearly
            });

            return result ?? new CartCheckoutResult
            {
                Success = false,
                Error = "Failed to start subscription checkout"
            };
        }

        /// <summary>
        /// Cancel the current subscription
        /// </summary>
        public async Task<bool> CancelSubscriptionAsync()
        {
            var result = await CallRpcAsync<Dictionary<string, object>>("cancel_subscription");

            // Invalidate benefits cache
            _cachedBenefits = null;

            return result?.ContainsKey("success") == true && (bool)result["success"];
        }

        /// <summary>
        /// Get subscription portal URL for managing billing
        /// </summary>
        public async Task<string?> GetBillingPortalUrlAsync()
        {
            var result = await CallRpcAsync<Dictionary<string, object>>("get_billing_portal_url");
            return result?.ContainsKey("url") == true ? result["url"]?.ToString() : null;
        }

        #endregion

        #region User Inventory

        /// <summary>
        /// Get all items owned by the user
        /// </summary>
        public async Task<List<UserInventoryItem>> GetUserInventoryAsync()
        {
            return await CallRpcListAsync<UserInventoryItem>("get_user_inventory");
        }

        /// <summary>
        /// Get owned themes
        /// </summary>
        public async Task<List<Theme>> GetOwnedThemesAsync()
        {
            var themes = await GetThemesAsync();
            return themes.FindAll(t => t.IsOwned || t.CanAccess);
        }

        /// <summary>
        /// Get owned frames
        /// </summary>
        public async Task<List<ProfileFrame>> GetOwnedFramesAsync()
        {
            var frames = await GetFramesAsync();
            return frames.FindAll(f => f.IsOwned || f.CanAccess);
        }

        /// <summary>
        /// Get owned/accessible widgets
        /// </summary>
        public async Task<List<DashboardWidget>> GetOwnedWidgetsAsync()
        {
            var widgets = await GetWidgetsAsync();
            return widgets.FindAll(w => w.IsOwned || w.CanAccess);
        }

        #endregion
    }
}
