using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OMNIA.Models
{
    /// <summary>
    /// Store data containing themes and features
    /// </summary>
    public class StoreData
    {
        [JsonProperty("themes")]
        public List<Theme> Themes { get; set; } = new();

        [JsonProperty("features")]
        public List<StoreFeature> Features { get; set; } = new();

        [JsonProperty("user_tier")]
        public string UserTier { get; set; } = "free";

        [JsonProperty("active_theme")]
        public string ActiveTheme { get; set; } = "default";

        [JsonProperty("is_authenticated")]
        public bool IsAuthenticated { get; set; }
    }

    /// <summary>
    /// Theme available in the store
    /// </summary>
    public class Theme
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("preview_image_url")]
        public string? PreviewImageUrl { get; set; }

        [JsonProperty("theme_data")]
        public ThemeColors? ThemeData { get; set; }

        [JsonProperty("price_cents")]
        public int PriceCents { get; set; }

        [JsonProperty("requires_subscription")]
        public string? RequiresSubscription { get; set; }

        [JsonProperty("is_default")]
        public bool IsDefault { get; set; }

        [JsonProperty("can_access")]
        public bool CanAccess { get; set; }

        [JsonProperty("access_reason")]
        public string? AccessReason { get; set; }

        [JsonProperty("is_owned")]
        public bool IsOwned { get; set; }

        [JsonProperty("is_active_theme")]
        public bool IsActiveTheme { get; set; }

        // Helper properties
        public bool IsFree => PriceCents == 0 && RequiresSubscription == null;
        public string PriceDisplay => PriceCents == 0 ? "Free" : $"${PriceCents / 100.0:F2}";

        /// <summary>
        /// Gets the access badge text based on ownership and subscription status
        /// Priority: ACTIVE > OWNED > FREE > PRO PERK/ELITE PERK > PRO ONLY/ELITE ONLY
        /// </summary>
        public string? AccessBadge
        {
            get
            {
                if (IsOwned) return "OWNED";
                if (IsFree) return null; // Free items show price "Free" instead of badge
                if (CanAccess && !string.IsNullOrEmpty(AccessReason))
                {
                    // Subscription perk
                    if (AccessReason.Contains("pro", StringComparison.OrdinalIgnoreCase)) return "PRO";
                    if (AccessReason.Contains("elite", StringComparison.OrdinalIgnoreCase)) return "ELITE";
                }
                if (!string.IsNullOrEmpty(RequiresSubscription))
                {
                    return RequiresSubscription.ToUpper() switch
                    {
                        "PRO" => "PRO",
                        "ELITE" => "ELITE",
                        _ => RequiresSubscription.ToUpper()
                    };
                }
                return null;
            }
        }

        /// <summary>
        /// Gets the badge background color
        /// </summary>
        public string AccessBadgeColor
        {
            get
            {
                if (IsOwned) return "#8B5CF6";      // Purple
                if (IsFree) return "#22C55E";       // Green
                if (CanAccess) return "#6366F1";    // Indigo (subscription perk)
                if (!string.IsNullOrEmpty(RequiresSubscription))
                {
                    return RequiresSubscription.ToLower() switch
                    {
                        "elite" => "#D4AF37",       // Gold
                        _ => "#F59E0B"              // Amber (Pro)
                    };
                }
                return "#6B7280";                   // Gray
            }
        }

        /// <summary>
        /// Gets the action button text
        /// </summary>
        public string ActionButtonText
        {
            get
            {
                if (IsActiveTheme) return "Active";
                if (IsOwned || (CanAccess && IsFree)) return "Apply";
                if (CanAccess) return "Apply"; // Subscription perk
                if (!string.IsNullOrEmpty(RequiresSubscription) && !CanAccess)
                    return $"Upgrade";
                return PriceCents > 0 ? "Get" : "Get";
            }
        }

        /// <summary>
        /// Whether the action button should be enabled
        /// </summary>
        public bool ActionButtonEnabled => !IsActiveTheme && (IsOwned || CanAccess || PriceCents >= 0);
    }

    /// <summary>
    /// Theme color configuration
    /// </summary>
    public class ThemeColors
    {
        [JsonProperty("primary")]
        public string Primary { get; set; } = "#FF6B35";

        [JsonProperty("secondary")]
        public string Secondary { get; set; } = "#1E1E2E";

        [JsonProperty("tertiary")]
        public string Tertiary { get; set; } = "#2D2D3D";

        [JsonProperty("accent")]
        public string Accent { get; set; } = "#FF6B35";

        [JsonProperty("text")]
        public string Text { get; set; } = "#FFFFFF";

        [JsonProperty("textSecondary")]
        public string TextSecondary { get; set; } = "#A0A0B0";

        [JsonProperty("background")]
        public string Background { get; set; } = "#0D0D15";
    }

    /// <summary>
    /// Feature available in the store
    /// </summary>
    public class StoreFeature
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("requires_subscription")]
        public string? RequiresSubscription { get; set; }

        [JsonProperty("can_access")]
        public bool CanAccess { get; set; }
    }

    /// <summary>
    /// Result from purchasing/unlocking an item
    /// </summary>
    public class PurchaseResult
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("message")]
        public string? Message { get; set; }

        [JsonProperty("error")]
        public string? Error { get; set; }

        [JsonProperty("requires_payment")]
        public bool RequiresPayment { get; set; }

        [JsonProperty("price_cents")]
        public int? PriceCents { get; set; }

        [JsonProperty("has_access")]
        public bool? HasAccess { get; set; }

        [JsonProperty("requires_subscription")]
        public bool? RequiresSubscription { get; set; }
    }

    /// <summary>
    /// Rarity levels for profile frames
    /// </summary>
    public enum FrameRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }

    /// <summary>
    /// Types of dashboard widgets available
    /// </summary>
    public enum WidgetType
    {
        Clock,
        Weather,
        SystemStats,
        GameStats,
        RecentGames,
        FriendActivity,
        News,
        Notes,
        Goals,
        Countdown
    }

    /// <summary>
    /// Represents a decorative frame for user profiles
    /// </summary>
    public class ProfileFrame
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("preview_image_url")]
        public string? PreviewImageUrl { get; set; }

        [JsonProperty("frame_image_url")]
        public string? FrameImageUrl { get; set; }

        [JsonProperty("rarity")]
        public FrameRarity Rarity { get; set; } = FrameRarity.Common;

        [JsonProperty("price_cents")]
        public int PriceCents { get; set; }

        [JsonProperty("requires_subscription")]
        public string? RequiresSubscription { get; set; }

        [JsonProperty("is_owned")]
        public bool IsOwned { get; set; }

        [JsonProperty("is_active")]
        public bool IsActive { get; set; }

        [JsonProperty("can_access")]
        public bool CanAccess { get; set; }

        /// <summary>
        /// Whether the frame is free
        /// </summary>
        public bool IsFree => PriceCents == 0 && RequiresSubscription == null;

        /// <summary>
        /// Gets the formatted price display
        /// </summary>
        public string PriceDisplay => PriceCents == 0 ? "Free" : $"${PriceCents / 100.0:F2}";

        /// <summary>
        /// Gets the rarity color for display
        /// </summary>
        public string RarityColor => Rarity switch
        {
            FrameRarity.Common => "#9E9E9E",
            FrameRarity.Uncommon => "#4CAF50",
            FrameRarity.Rare => "#2196F3",
            FrameRarity.Epic => "#9C27B0",
            FrameRarity.Legendary => "#FF9800",
            _ => "#9E9E9E"
        };

        /// <summary>
        /// Gets the rarity display name
        /// </summary>
        public string RarityDisplayName => Rarity.ToString();

        /// <summary>
        /// Gets the access badge text based on ownership status
        /// </summary>
        public string? AccessBadge
        {
            get
            {
                if (IsOwned) return "OWNED";
                if (!string.IsNullOrEmpty(RequiresSubscription))
                {
                    return RequiresSubscription.ToUpper();
                }
                return null;
            }
        }

        /// <summary>
        /// Gets the action button text - Enabled/Disabled for owned, Get for purchasable
        /// </summary>
        public string ActionButtonText
        {
            get
            {
                if (IsOwned)
                {
                    return IsActive ? "Enabled" : "Disabled";
                }
                if (CanAccess) return "Equip"; // Subscription perk
                if (!string.IsNullOrEmpty(RequiresSubscription) && !CanAccess)
                    return "Disabled";
                return PriceCents > 0 ? "Disabled" : "Disabled";
            }
        }

        /// <summary>
        /// Gets the button background color based on state
        /// </summary>
        public string ActionButtonColor
        {
            get
            {
                if (IsOwned)
                {
                    return IsActive ? "#22C55E" : "#EF4444"; // Green for enabled, Red for disabled
                }
                return "#EF4444"; // Red for not owned
            }
        }

        /// <summary>
        /// Whether the action button should be clickable
        /// </summary>
        public bool ActionButtonEnabled => IsOwned || CanAccess;
    }

    /// <summary>
    /// Represents a widget type available in the store
    /// </summary>
    public class DashboardWidget
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("widget_type")]
        public string WidgetTypeString { get; set; } = string.Empty;

        [JsonProperty("category")]
        public string? Category { get; set; }

        [JsonProperty("preview_image_url")]
        public string? PreviewImageUrl { get; set; }

        [JsonProperty("min_width")]
        public int MinWidth { get; set; } = 1;

        [JsonProperty("min_height")]
        public int MinHeight { get; set; } = 1;

        [JsonProperty("max_width")]
        public int MaxWidth { get; set; } = 4;

        [JsonProperty("max_height")]
        public int MaxHeight { get; set; } = 4;

        [JsonProperty("default_width")]
        public int DefaultWidth { get; set; } = 2;

        [JsonProperty("default_height")]
        public int DefaultHeight { get; set; } = 2;

        [JsonProperty("price_cents")]
        public int PriceCents { get; set; }

        [JsonProperty("requires_subscription")]
        public string? RequiresSubscription { get; set; }

        [JsonProperty("is_active")]
        public bool IsActive { get; set; } = true;

        [JsonProperty("sort_order")]
        public int SortOrder { get; set; }

        [JsonProperty("is_owned")]
        public bool IsOwned { get; set; }

        [JsonProperty("can_access")]
        public bool CanAccess { get; set; }

        /// <summary>
        /// Whether the widget is free
        /// </summary>
        public bool IsFree => PriceCents == 0 && RequiresSubscription == null;

        /// <summary>
        /// Gets the formatted price display
        /// </summary>
        public string PriceDisplay => PriceCents == 0 ? "Free" : $"${PriceCents / 100.0:F2}";

        /// <summary>
        /// Gets the widget type display name
        /// </summary>
        public string WidgetTypeDisplayName => WidgetTypeString?.ToLower() switch
        {
            "clock" => "Clock",
            "weather" => "Weather",
            "system_stats" or "systemstats" => "System Stats",
            "game_stats" or "gamestats" => "Game Stats",
            "recent_games" or "recentgames" => "Recent Games",
            "friend_activity" or "friendactivity" => "Friend Activity",
            "news" => "News",
            "notes" => "Notes",
            "goals" => "Goals",
            "countdown" => "Countdown",
            "utility" => "Utility",
            "gaming" => "Gaming",
            "social" => "Social",
            _ => WidgetTypeString ?? "Widget"
        };

        /// <summary>
        /// Gets the widget type icon for display
        /// </summary>
        public string WidgetTypeIcon => WidgetTypeString?.ToLower() switch
        {
            "clock" => "🕐",
            "weather" => "🌤️",
            "system_stats" or "systemstats" or "stats" => "📊",
            "game_stats" or "gamestats" => "🎮",
            "recent_games" or "recentgames" => "🎲",
            "friend_activity" or "friendactivity" or "social" => "👥",
            "news" => "📰",
            "notes" => "📝",
            "goals" => "🎯",
            "countdown" => "⏰",
            "utility" => "🔧",
            "gaming" => "🎮",
            _ => "📦"
        };

        /// <summary>
        /// Gets the size display for the widget (e.g., "2x2")
        /// </summary>
        public string SizeDisplay => $"{DefaultWidth}x{DefaultHeight}";

        /// <summary>
        /// Gets the access badge text based on ownership status
        /// </summary>
        public string? AccessBadge
        {
            get
            {
                if (IsOwned) return "OWNED";
                if (!string.IsNullOrEmpty(RequiresSubscription))
                {
                    return RequiresSubscription.ToUpper();
                }
                return null;
            }
        }

        /// <summary>
        /// Gets the action button text - Enabled for owned, Get for purchasable
        /// </summary>
        public string ActionButtonText
        {
            get
            {
                if (IsOwned) return "Enabled";
                if (CanAccess) return "Add"; // Subscription perk
                return PriceCents > 0 ? "Get" : "Get";
            }
        }

        /// <summary>
        /// Gets the button background color based on state
        /// </summary>
        public string ActionButtonColor => IsOwned ? "#22C55E" : "#8B5CF6"; // Green for owned, purple for purchase

        /// <summary>
        /// Whether the action button should be clickable
        /// </summary>
        public bool ActionButtonEnabled => IsOwned || CanAccess || PriceCents >= 0;
    }

    /// <summary>
    /// Represents a widget instance placed on a user's dashboard
    /// </summary>
    public class UserDashboardWidget
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;

        [JsonProperty("widget_id")]
        public string WidgetId { get; set; } = string.Empty;

        [JsonProperty("grid_x")]
        public int GridX { get; set; }

        [JsonProperty("grid_y")]
        public int GridY { get; set; }

        [JsonProperty("width")]
        public int Width { get; set; } = 2;

        [JsonProperty("height")]
        public int Height { get; set; } = 2;

        [JsonProperty("custom_config")]
        public Dictionary<string, object>? CustomConfig { get; set; }

        [JsonProperty("custom_style")]
        public Dictionary<string, object>? CustomStyle { get; set; }

        [JsonProperty("is_visible")]
        public bool IsVisible { get; set; } = true;

        [JsonProperty("sort_order")]
        public int SortOrder { get; set; }

        /// <summary>
        /// Gets the grid area for CSS grid placement
        /// </summary>
        public string GridArea => $"{GridY + 1} / {GridX + 1} / span {Height} / span {Width}";

        /// <summary>
        /// Gets a config value by key with default fallback
        /// </summary>
        public T GetConfig<T>(string key, T defaultValue)
        {
            if (CustomConfig == null || !CustomConfig.TryGetValue(key, out var value))
                return defaultValue;

            try
            {
                if (value is T typedValue)
                    return typedValue;

                return (T)Convert.ChangeType(value, typeof(T));
            }
            catch
            {
                return defaultValue;
            }
        }
    }

    /// <summary>
    /// User inventory item for tracking owned themes
    /// </summary>
    public class UserInventoryItem
    {
        [JsonProperty("item_id")]
        public string ItemId { get; set; } = string.Empty;

        [JsonProperty("item_type")]
        public string ItemType { get; set; } = string.Empty;

        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;
    }

    /// <summary>
    /// User frame ownership record
    /// </summary>
    public class UserFrameItem
    {
        [JsonProperty("frame_id")]
        public string FrameId { get; set; } = string.Empty;

        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;
    }

    /// <summary>
    /// User widget ownership record
    /// </summary>
    public class UserWidgetItem
    {
        [JsonProperty("widget_id")]
        public string WidgetId { get; set; } = string.Empty;

        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;
    }

    #region Shopping Cart

    /// <summary>
    /// Item in the user's shopping cart
    /// </summary>
    public class CartItem
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;

        [JsonProperty("item_type")]
        public string ItemType { get; set; } = string.Empty;

        [JsonProperty("item_id")]
        public string ItemId { get; set; } = string.Empty;

        [JsonProperty("quantity")]
        public int Quantity { get; set; } = 1;

        [JsonProperty("added_at")]
        public DateTime AddedAt { get; set; }

        [JsonProperty("price_at_add")]
        public int PriceAtAdd { get; set; }

        [JsonProperty("currency")]
        public string Currency { get; set; } = "USD";

        // Populated by join/lookup
        public string? ItemName { get; set; }
        public string? ItemDescription { get; set; }
        public string? PreviewImageUrl { get; set; }
        public int? SalePrice { get; set; }
        public int? DiscountPercent { get; set; }

        public string PriceDisplay => PriceAtAdd == 0 ? "Free" : $"${PriceAtAdd / 100.0:F2}";
        public string SalePriceDisplay => SalePrice.HasValue ? $"${SalePrice.Value / 100.0:F2}" : PriceDisplay;
        public bool IsOnSale => SalePrice.HasValue && SalePrice.Value < PriceAtAdd;
        public int FinalPrice => SalePrice ?? PriceAtAdd;
    }

    /// <summary>
    /// Cart totals summary
    /// </summary>
    public class CartSummary
    {
        [JsonProperty("item_count")]
        public int ItemCount { get; set; }

        [JsonProperty("subtotal")]
        public int Subtotal { get; set; }

        [JsonProperty("total_after_sales")]
        public int TotalAfterSales { get; set; }

        public int Savings => Subtotal - TotalAfterSales;
        public string SubtotalDisplay => $"${Subtotal / 100.0:F2}";
        public string TotalDisplay => $"${TotalAfterSales / 100.0:F2}";
        public string SavingsDisplay => Savings > 0 ? $"${Savings / 100.0:F2}" : "";
        public bool HasSavings => Savings > 0;
    }

    #endregion

    #region Wishlist

    /// <summary>
    /// Item in the user's wishlist
    /// </summary>
    public class WishlistItem
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;

        [JsonProperty("item_type")]
        public string ItemType { get; set; } = string.Empty;

        [JsonProperty("item_id")]
        public string ItemId { get; set; } = string.Empty;

        [JsonProperty("added_at")]
        public DateTime AddedAt { get; set; }

        [JsonProperty("priority")]
        public int Priority { get; set; }

        [JsonProperty("notify_on_sale")]
        public bool NotifyOnSale { get; set; } = true;

        [JsonProperty("notes")]
        public string? Notes { get; set; }

        // Populated by join/lookup
        public string? ItemName { get; set; }
        public string? ItemDescription { get; set; }
        public string? PreviewImageUrl { get; set; }
        public int? PriceCents { get; set; }
        public int? SalePrice { get; set; }

        public string PriceDisplay => PriceCents.HasValue ? (PriceCents == 0 ? "Free" : $"${PriceCents.Value / 100.0:F2}") : "";
        public bool IsOnSale => SalePrice.HasValue && PriceCents.HasValue && SalePrice.Value < PriceCents.Value;
    }

    #endregion

    #region Bundles

    /// <summary>
    /// Store bundle (pack of items)
    /// </summary>
    public class StoreBundle
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("short_description")]
        public string? ShortDescription { get; set; }

        [JsonProperty("price_cents")]
        public int PriceCents { get; set; }

        [JsonProperty("currency")]
        public string Currency { get; set; } = "USD";

        [JsonProperty("items_total_cents")]
        public int ItemsTotalCents { get; set; }

        [JsonProperty("is_available")]
        public bool IsAvailable { get; set; } = true;

        [JsonProperty("available_from")]
        public DateTime? AvailableFrom { get; set; }

        [JsonProperty("available_until")]
        public DateTime? AvailableUntil { get; set; }

        [JsonProperty("max_purchases")]
        public int? MaxPurchases { get; set; }

        [JsonProperty("purchase_count")]
        public int PurchaseCount { get; set; }

        [JsonProperty("image_url")]
        public string? ImageUrl { get; set; }

        [JsonProperty("banner_url")]
        public string? BannerUrl { get; set; }

        [JsonProperty("badge_text")]
        public string? BadgeText { get; set; }

        [JsonProperty("display_order")]
        public int DisplayOrder { get; set; }

        [JsonProperty("required_tier")]
        public string? RequiredTier { get; set; }

        // Items in this bundle
        public List<BundleItem> Items { get; set; } = new();

        // User context
        public bool IsOwned { get; set; }

        public int Savings => ItemsTotalCents - PriceCents;
        public int SavingsPercent => ItemsTotalCents > 0 ? (int)((Savings * 100.0) / ItemsTotalCents) : 0;
        public string PriceDisplay => $"${PriceCents / 100.0:F2}";
        public string OriginalPriceDisplay => $"${ItemsTotalCents / 100.0:F2}";
        public string SavingsDisplay => $"${Savings / 100.0:F2}";
        public bool HasSavings => Savings > 0;
        public bool IsLimitedTime => AvailableUntil.HasValue;
        public bool IsSoldOut => MaxPurchases.HasValue && PurchaseCount >= MaxPurchases.Value;
    }

    /// <summary>
    /// Item within a bundle
    /// </summary>
    public class BundleItem
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("bundle_id")]
        public string BundleId { get; set; } = string.Empty;

        [JsonProperty("item_type")]
        public string ItemType { get; set; } = string.Empty;

        [JsonProperty("item_id")]
        public string ItemId { get; set; } = string.Empty;

        [JsonProperty("display_order")]
        public int DisplayOrder { get; set; }

        // Populated by join
        public string? ItemName { get; set; }
        public string? PreviewImageUrl { get; set; }
        public int? PriceCents { get; set; }
    }

    #endregion

    #region Featured Items & Sales

    /// <summary>
    /// Featured item on the store front
    /// </summary>
    public class FeaturedItem
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("item_type")]
        public string ItemType { get; set; } = string.Empty;

        [JsonProperty("item_id")]
        public string ItemId { get; set; } = string.Empty;

        [JsonProperty("feature_type")]
        public string FeatureType { get; set; } = string.Empty;

        [JsonProperty("title")]
        public string? Title { get; set; }

        [JsonProperty("subtitle")]
        public string? Subtitle { get; set; }

        [JsonProperty("banner_image_url")]
        public string? BannerImageUrl { get; set; }

        [JsonProperty("background_color")]
        public string? BackgroundColor { get; set; }

        [JsonProperty("start_date")]
        public DateTime StartDate { get; set; }

        [JsonProperty("end_date")]
        public DateTime? EndDate { get; set; }

        [JsonProperty("display_order")]
        public int DisplayOrder { get; set; }

        [JsonProperty("is_active")]
        public bool IsActive { get; set; } = true;

        // Populated item data
        public string? ItemName { get; set; }
        public string? ItemDescription { get; set; }
        public string? PreviewImageUrl { get; set; }
        public int? PriceCents { get; set; }
        public int? SalePrice { get; set; }

        public bool IsOnSale => SalePrice.HasValue && PriceCents.HasValue && SalePrice.Value < PriceCents.Value;
        public bool IsLimitedTime => EndDate.HasValue;
    }

    /// <summary>
    /// Store sale/discount
    /// </summary>
    public class StoreSale
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("sale_type")]
        public string SaleType { get; set; } = "percentage";

        [JsonProperty("discount_value")]
        public int DiscountValue { get; set; }

        [JsonProperty("applies_to")]
        public string AppliesTo { get; set; } = "all";

        [JsonProperty("category")]
        public string? Category { get; set; }

        [JsonProperty("start_date")]
        public DateTime StartDate { get; set; }

        [JsonProperty("end_date")]
        public DateTime EndDate { get; set; }

        [JsonProperty("max_uses")]
        public int? MaxUses { get; set; }

        [JsonProperty("max_uses_per_user")]
        public int? MaxUsesPerUser { get; set; }

        [JsonProperty("current_uses")]
        public int CurrentUses { get; set; }

        [JsonProperty("min_purchase_amount")]
        public int? MinPurchaseAmount { get; set; }

        [JsonProperty("is_active")]
        public bool IsActive { get; set; } = true;

        [JsonProperty("banner_url")]
        public string? BannerUrl { get; set; }

        [JsonProperty("badge_text")]
        public string? BadgeText { get; set; }

        public string DiscountDisplay => SaleType == "percentage" ? $"{DiscountValue}% OFF" : $"${DiscountValue / 100.0:F2} OFF";
        public bool IsExpiringSoon => (EndDate - DateTime.UtcNow).TotalHours < 24;
        public string TimeRemaining
        {
            get
            {
                var span = EndDate - DateTime.UtcNow;
                if (span.TotalDays >= 1) return $"{(int)span.TotalDays}d left";
                if (span.TotalHours >= 1) return $"{(int)span.TotalHours}h left";
                return $"{(int)span.TotalMinutes}m left";
            }
        }
    }

    /// <summary>
    /// Sale price info for an item
    /// </summary>
    public class SalePriceInfo
    {
        [JsonProperty("sale_price")]
        public int SalePrice { get; set; }

        [JsonProperty("discount_percent")]
        public int DiscountPercent { get; set; }

        [JsonProperty("sale_id")]
        public string? SaleId { get; set; }

        [JsonProperty("sale_name")]
        public string? SaleName { get; set; }

        [JsonProperty("badge_text")]
        public string? BadgeText { get; set; }

        [JsonProperty("ends_at")]
        public DateTime? EndsAt { get; set; }

        public string SalePriceDisplay => $"${SalePrice / 100.0:F2}";
    }

    #endregion

    #region Recently Viewed

    /// <summary>
    /// Recently viewed store item
    /// </summary>
    public class RecentlyViewedItem
    {
        [JsonProperty("item_type")]
        public string ItemType { get; set; } = string.Empty;

        [JsonProperty("item_id")]
        public string ItemId { get; set; } = string.Empty;

        [JsonProperty("view_count")]
        public int ViewCount { get; set; }

        [JsonProperty("last_viewed_at")]
        public DateTime LastViewedAt { get; set; }

        // Populated by lookup
        public string? ItemName { get; set; }
        public string? PreviewImageUrl { get; set; }
        public int? PriceCents { get; set; }

        public string PriceDisplay => PriceCents.HasValue ? (PriceCents == 0 ? "Free" : $"${PriceCents.Value / 100.0:F2}") : "";
    }

    #endregion

    #region Store Item Details

    /// <summary>
    /// Complete store item details with all metadata
    /// </summary>
    public class StoreItemDetails
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("error")]
        public string? Error { get; set; }

        [JsonProperty("item")]
        public object? Item { get; set; }

        [JsonProperty("sale")]
        public SalePriceInfo? Sale { get; set; }

        [JsonProperty("is_owned")]
        public bool IsOwned { get; set; }

        [JsonProperty("is_in_cart")]
        public bool IsInCart { get; set; }

        [JsonProperty("is_in_wishlist")]
        public bool IsInWishlist { get; set; }
    }

    #endregion

    #region Checkout

    /// <summary>
    /// Result from cart checkout
    /// </summary>
    public class CartCheckoutResult
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("checkout_url")]
        public string? CheckoutUrl { get; set; }

        [JsonProperty("session_id")]
        public string? SessionId { get; set; }

        [JsonProperty("total_amount")]
        public int? TotalAmount { get; set; }

        [JsonProperty("item_count")]
        public int? ItemCount { get; set; }

        [JsonProperty("free_items_granted")]
        public int? FreeItemsGranted { get; set; }

        [JsonProperty("message")]
        public string? Message { get; set; }

        [JsonProperty("error")]
        public string? Error { get; set; }
    }

    #endregion

    #region Subscription Tiers

    /// <summary>
    /// Subscription tier levels
    /// </summary>
    public enum SubscriptionTier
    {
        Free = 0,
        Pro = 1,
        Elite = 2
    }

    /// <summary>
    /// Subscription tier details
    /// </summary>
    public class SubscriptionTierInfo
    {
        [JsonProperty("id")]
        public string Id { get; set; } = "free";

        [JsonProperty("name")]
        public string Name { get; set; } = "Free";

        [JsonProperty("display_name")]
        public string DisplayName { get; set; } = "Free";

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("features")]
        public List<string> Features { get; set; } = new();

        [JsonProperty("limits")]
        public TierLimits? Limits { get; set; }

        [JsonProperty("sort_order")]
        public int SortOrder { get; set; }

        [JsonProperty("is_active")]
        public bool IsActive { get; set; } = true;

        // Pricing
        public int MonthlyPriceCents => Limits?.MonthlyPriceCents ?? 0;
        public int YearlyPriceCents => Limits?.YearlyPriceCents ?? 0;
        public string MonthlyPriceDisplay => MonthlyPriceCents == 0 ? "Free" : $"${MonthlyPriceCents / 100.0:F2}/mo";
        public string YearlyPriceDisplay => YearlyPriceCents == 0 ? "Free" : $"${YearlyPriceCents / 100.0:F2}/yr";
        public int YearlySavings => (MonthlyPriceCents * 12) - YearlyPriceCents;
        public string YearlySavingsDisplay => YearlySavings > 0 ? $"Save ${YearlySavings / 100.0:F2}" : "";
    }

    /// <summary>
    /// Tier limits and pricing stored in JSONB
    /// </summary>
    public class TierLimits
    {
        [JsonProperty("max_dashboard_widgets")]
        public int MaxDashboardWidgets { get; set; } = 4;

        [JsonProperty("max_favorite_games")]
        public int MaxFavoriteGames { get; set; } = 10;

        [JsonProperty("cloud_sync")]
        public bool CloudSync { get; set; } = false;

        [JsonProperty("monthly_price_cents")]
        public int MonthlyPriceCents { get; set; } = 0;

        [JsonProperty("yearly_price_cents")]
        public int YearlyPriceCents { get; set; } = 0;
    }

    /// <summary>
    /// User's subscription benefits summary
    /// </summary>
    public class SubscriptionBenefits
    {
        [JsonProperty("user_tier")]
        public string UserTier { get; set; } = "free";

        [JsonProperty("tier_display_name")]
        public string TierDisplayName { get; set; } = "Free";

        [JsonProperty("tier_description")]
        public string? TierDescription { get; set; }

        [JsonProperty("features")]
        public List<string> Features { get; set; } = new();

        [JsonProperty("limits")]
        public TierLimits? Limits { get; set; }

        [JsonProperty("included_themes_count")]
        public int IncludedThemesCount { get; set; }

        [JsonProperty("included_frames_count")]
        public int IncludedFramesCount { get; set; }

        [JsonProperty("included_widgets_count")]
        public int IncludedWidgetsCount { get; set; }

        [JsonProperty("total_included_items")]
        public int TotalIncludedItems { get; set; }

        // Helper properties
        public bool IsFree => UserTier?.ToLower() == "free";
        public bool IsPro => UserTier?.ToLower() == "pro";
        public bool IsElite => UserTier?.ToLower() == "elite";
        public bool HasSubscription => !IsFree;

        public string TierBadgeColor => UserTier?.ToLower() switch
        {
            "pro" => "#6366F1",      // Indigo
            "elite" => "#D4AF37",    // Gold
            _ => "#6B7280"           // Gray
        };
    }

    /// <summary>
    /// Item access check result
    /// </summary>
    public class ItemAccessResult
    {
        [JsonProperty("can_access")]
        public bool CanAccess { get; set; }

        [JsonProperty("access_reason")]
        public string AccessReason { get; set; } = string.Empty;

        [JsonProperty("is_owned")]
        public bool IsOwned { get; set; }

        [JsonProperty("is_free")]
        public bool IsFree { get; set; }

        [JsonProperty("included_in_subscription")]
        public bool IncludedInSubscription { get; set; }

        [JsonProperty("requires_tier")]
        public string? RequiresTier { get; set; }

        [JsonProperty("user_tier")]
        public string UserTier { get; set; } = "free";

        [JsonProperty("price_cents")]
        public int PriceCents { get; set; }

        // Helper properties
        public bool NeedsPurchase => !CanAccess && !IncludedInSubscription && PriceCents > 0;
        public bool NeedsUpgrade => !CanAccess && RequiresTier != null;
        public string PriceDisplay => PriceCents == 0 ? "Free" : $"${PriceCents / 100.0:F2}";

        /// <summary>
        /// Gets the action button text for this item
        /// </summary>
        public string ActionButtonText
        {
            get
            {
                if (IsOwned) return "Owned";
                if (IncludedInSubscription) return "Use Now";
                if (IsFree) return "Get Free";
                if (NeedsUpgrade) return $"Upgrade to {RequiresTier}";
                return $"Buy {PriceDisplay}";
            }
        }

        /// <summary>
        /// Gets the access badge text
        /// </summary>
        public string? AccessBadge
        {
            get
            {
                if (IsOwned) return "OWNED";
                if (IncludedInSubscription) return $"{UserTier?.ToUpper()} PERK";
                if (IsFree) return "FREE";
                if (RequiresTier != null) return $"{RequiresTier?.ToUpper()} ONLY";
                return null;
            }
        }
    }

    #endregion
}
