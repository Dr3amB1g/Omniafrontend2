using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OMNIA.Models
{
    #region Brand Categories

    /// <summary>
    /// Categories for brand assets
    /// </summary>
    public enum BrandCategory
    {
        Platform,      // Steam, Epic, Discord, etc.
        Accessory,     // Logitech, Razer, Corsair, etc.
        Hardware,      // ASUS, MSI, Gigabyte, etc.
        Audio,         // Blue, Audio-Technica, Sennheiser, etc.
        Streaming,     // Elgato, OBS, etc.
        Monitor,       // BenQ, Samsung, LG, etc.
        Gpu,           // NVIDIA, AMD, Intel
        Storage,       // Samsung, WD, Seagate, etc.
        Cooling,       // Noctua, Corsair, be quiet!, etc.
        Other
    }

    #endregion

    #region Brand Asset Models

    /// <summary>
    /// Represents a brand with its logos and styling
    /// </summary>
    public class BrandAsset
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("brand_key")]
        public string BrandKey { get; set; } = string.Empty;

        [JsonProperty("brand_name")]
        public string BrandName { get; set; } = string.Empty;

        [JsonProperty("category")]
        public string Category { get; set; } = string.Empty;

        // Logo URLs (from Supabase Storage)
        [JsonProperty("logo_url")]
        public string? LogoUrl { get; set; }

        [JsonProperty("logo_dark_url")]
        public string? LogoDarkUrl { get; set; }

        [JsonProperty("logo_light_url")]
        public string? LogoLightUrl { get; set; }

        [JsonProperty("icon_url")]
        public string? IconUrl { get; set; }

        [JsonProperty("banner_url")]
        public string? BannerUrl { get; set; }

        // Brand info
        [JsonProperty("website_url")]
        public string? WebsiteUrl { get; set; }

        [JsonProperty("support_url")]
        public string? SupportUrl { get; set; }

        [JsonProperty("software_download_url")]
        public string? SoftwareDownloadUrl { get; set; }

        // Styling
        [JsonProperty("primary_color")]
        public string? PrimaryColor { get; set; }

        [JsonProperty("secondary_color")]
        public string? SecondaryColor { get; set; }

        // Status
        [JsonProperty("is_active")]
        public bool IsActive { get; set; } = true;

        [JsonProperty("is_verified")]
        public bool IsVerified { get; set; }

        [JsonProperty("display_order")]
        public int DisplayOrder { get; set; }

        // Timestamps
        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public DateTime UpdatedAt { get; set; }

        /// <summary>
        /// Gets the best logo URL for the current theme
        /// </summary>
        public string GetLogoForTheme(bool isDarkTheme)
        {
            if (isDarkTheme && !string.IsNullOrEmpty(LogoDarkUrl))
                return LogoDarkUrl;
            if (!isDarkTheme && !string.IsNullOrEmpty(LogoLightUrl))
                return LogoLightUrl;
            return LogoUrl ?? IconUrl ?? string.Empty;
        }

        /// <summary>
        /// Gets the category display name
        /// </summary>
        public string CategoryDisplayName => Category?.ToLower() switch
        {
            "platform" => "Gaming Platform",
            "accessory" => "Peripheral",
            "hardware" => "Hardware",
            "audio" => "Audio",
            "streaming" => "Streaming",
            "monitor" => "Monitor",
            "gpu" => "Graphics",
            "storage" => "Storage",
            "cooling" => "Cooling",
            _ => Category ?? "Other"
        };

        /// <summary>
        /// Whether this brand has software to download
        /// </summary>
        public bool HasSoftware => !string.IsNullOrEmpty(SoftwareDownloadUrl);
    }

    /// <summary>
    /// Simplified brand info for device listings
    /// </summary>
    public class BrandInfo
    {
        [JsonProperty("brand_key")]
        public string BrandKey { get; set; } = string.Empty;

        [JsonProperty("brand_name")]
        public string BrandName { get; set; } = string.Empty;

        [JsonProperty("logo_url")]
        public string? LogoUrl { get; set; }

        [JsonProperty("icon_url")]
        public string? IconUrl { get; set; }

        [JsonProperty("primary_color")]
        public string? PrimaryColor { get; set; }

        /// <summary>
        /// Gets the best available logo
        /// </summary>
        public string DisplayLogo => LogoUrl ?? IconUrl ?? string.Empty;
    }

    #endregion

    #region Theme Assets

    /// <summary>
    /// Asset types for theme previews
    /// </summary>
    public enum ThemeAssetType
    {
        Preview,        // Main preview image
        Banner,         // Wide banner
        Thumbnail,      // Small thumbnail
        Background      // Background image
    }

    /// <summary>
    /// Represents a theme preview image or asset
    /// </summary>
    public class ThemeAsset
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("theme_id")]
        public string ThemeId { get; set; } = string.Empty;

        [JsonProperty("asset_type")]
        public string AssetType { get; set; } = string.Empty;

        [JsonProperty("asset_url")]
        public string AssetUrl { get; set; } = string.Empty;

        [JsonProperty("width")]
        public int? Width { get; set; }

        [JsonProperty("height")]
        public int? Height { get; set; }

        [JsonProperty("file_size_bytes")]
        public int? FileSizeBytes { get; set; }

        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets the file size in a human-readable format
        /// </summary>
        public string FileSizeDisplay
        {
            get
            {
                if (!FileSizeBytes.HasValue) return "";
                var kb = FileSizeBytes.Value / 1024.0;
                if (kb < 1024) return $"{kb:F1} KB";
                var mb = kb / 1024.0;
                return $"{mb:F1} MB";
            }
        }

        /// <summary>
        /// Gets the dimensions display string
        /// </summary>
        public string DimensionsDisplay =>
            Width.HasValue && Height.HasValue ? $"{Width}x{Height}" : "";
    }

    #endregion

    #region Caching Models

    /// <summary>
    /// Cached brand asset with expiration
    /// </summary>
    public class CachedBrandAsset
    {
        public BrandAsset Brand { get; set; } = new();
        public DateTime CachedAt { get; set; }
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// Default cache duration in days
        /// </summary>
        public const int DefaultCacheDays = 7;

        /// <summary>
        /// Whether the cache entry has expired
        /// </summary>
        public bool IsExpired => DateTime.UtcNow > ExpiresAt;

        /// <summary>
        /// Creates a new cached brand asset
        /// </summary>
        public static CachedBrandAsset Create(BrandAsset brand, int cacheDays = DefaultCacheDays)
        {
            return new CachedBrandAsset
            {
                Brand = brand,
                CachedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(cacheDays)
            };
        }
    }

    /// <summary>
    /// Local brand asset cache for offline support
    /// </summary>
    public class BrandAssetCache
    {
        [JsonProperty("brands")]
        public Dictionary<string, CachedBrandAsset> Brands { get; set; } = new();

        [JsonProperty("last_full_sync")]
        public DateTime? LastFullSync { get; set; }

        [JsonProperty("version")]
        public int Version { get; set; } = 1;

        /// <summary>
        /// Gets a brand from cache if not expired
        /// </summary>
        public BrandAsset? GetBrand(string brandKey)
        {
            if (Brands.TryGetValue(brandKey, out var cached) && !cached.IsExpired)
                return cached.Brand;
            return null;
        }

        /// <summary>
        /// Adds or updates a brand in cache
        /// </summary>
        public void SetBrand(BrandAsset brand)
        {
            Brands[brand.BrandKey] = CachedBrandAsset.Create(brand);
        }

        /// <summary>
        /// Removes expired entries from cache
        /// </summary>
        public int CleanupExpired()
        {
            var expired = new List<string>();
            foreach (var kvp in Brands)
            {
                if (kvp.Value.IsExpired)
                    expired.Add(kvp.Key);
            }
            foreach (var key in expired)
                Brands.Remove(key);
            return expired.Count;
        }
    }

    #endregion

    #region Storage URLs

    /// <summary>
    /// Helper class for constructing Supabase Storage URLs
    /// </summary>
    public static class StorageUrls
    {
        /// <summary>
        /// Base storage URL (set from Supabase project URL)
        /// </summary>
        public static string BaseUrl { get; set; } = string.Empty;

        /// <summary>
        /// Storage bucket name for public assets
        /// </summary>
        public const string PublicBucket = "public";

        /// <summary>
        /// Gets the URL for a brand logo
        /// </summary>
        public static string GetBrandLogoUrl(string brandKey, string variant = "logo")
        {
            return $"{BaseUrl}/storage/v1/object/public/{PublicBucket}/logos/brands/{brandKey}/{variant}.png";
        }

        /// <summary>
        /// Gets the URL for an accessory brand logo
        /// </summary>
        public static string GetAccessoryLogoUrl(string brandKey)
        {
            return $"{BaseUrl}/storage/v1/object/public/{PublicBucket}/logos/accessories/{brandKey}.png";
        }

        /// <summary>
        /// Gets the URL for a hardware brand logo
        /// </summary>
        public static string GetHardwareLogoUrl(string brandKey)
        {
            return $"{BaseUrl}/storage/v1/object/public/{PublicBucket}/logos/hardware/{brandKey}.png";
        }

        /// <summary>
        /// Gets the URL for a theme preview image
        /// </summary>
        public static string GetThemePreviewUrl(string themeId, string assetType = "preview")
        {
            return $"{BaseUrl}/storage/v1/object/public/{PublicBucket}/themes/previews/{themeId}/{assetType}.png";
        }

        /// <summary>
        /// Gets the URL for a store product image
        /// </summary>
        public static string GetStoreProductUrl(string productId, string imageType = "main")
        {
            return $"{BaseUrl}/storage/v1/object/public/{PublicBucket}/store/products/{productId}/{imageType}.png";
        }

        /// <summary>
        /// Initializes the base URL from project configuration
        /// </summary>
        public static void Initialize(string supabaseUrl)
        {
            BaseUrl = supabaseUrl.TrimEnd('/');
        }
    }

    #endregion
}
