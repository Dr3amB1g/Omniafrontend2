using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OMNIA.Models
{
    /// <summary>
    /// User notification from the backend
    /// </summary>
    public class Notification
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;

        [JsonProperty("type")]
        public string Type { get; set; } = string.Empty;  // "achievement", "friend_request", "sale", "system", etc.

        [JsonProperty("priority")]
        public string Priority { get; set; } = "normal";  // "low", "normal", "high", "urgent"

        [JsonProperty("title")]
        public string Title { get; set; } = string.Empty;

        [JsonProperty("message")]
        public string Message { get; set; } = string.Empty;

        [JsonProperty("action_url")]
        public string? ActionUrl { get; set; }

        [JsonProperty("image_url")]
        public string? ImageUrl { get; set; }

        [JsonProperty("is_read")]
        public bool IsRead { get; set; }

        [JsonProperty("is_dismissed")]
        public bool IsDismissed { get; set; }

        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonProperty("read_at")]
        public DateTime? ReadAt { get; set; }

        [JsonProperty("metadata")]
        public Dictionary<string, object>? Metadata { get; set; }

        /// <summary>
        /// Gets the icon for this notification type
        /// </summary>
        public string TypeIcon => Type switch
        {
            "achievement" => "\uE7C1",      // Trophy
            "friend_request" => "\uE77B",   // Person
            "sale" => "\uE7BF",             // Shop
            "system" => "\uE946",           // Settings
            "update" => "\uE777",           // Download
            "subscription" => "\uE734",     // Star
            "security" => "\uE72E",         // Shield
            "game" => "\uE7FC",             // Game
            _ => "\uE7E7"                   // Message
        };

        /// <summary>
        /// Gets the priority color
        /// </summary>
        public string PriorityColor => Priority switch
        {
            "urgent" => "#FF4444",
            "high" => "#FF9800",
            "normal" => "#4CAF50",
            "low" => "#9E9E9E",
            _ => "#4CAF50"
        };

        /// <summary>
        /// Gets relative time string
        /// </summary>
        public string RelativeTime
        {
            get
            {
                var span = DateTime.UtcNow - CreatedAt;
                if (span.TotalMinutes < 1) return "Just now";
                if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
                if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
                if (span.TotalDays < 7) return $"{(int)span.TotalDays}d ago";
                return CreatedAt.ToString("MMM d");
            }
        }
    }

    /// <summary>
    /// User notification preferences
    /// </summary>
    public class NotificationPreference
    {
        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;

        [JsonProperty("email_enabled")]
        public bool EmailEnabled { get; set; } = true;

        [JsonProperty("push_enabled")]
        public bool PushEnabled { get; set; } = true;

        [JsonProperty("in_app_enabled")]
        public bool InAppEnabled { get; set; } = true;

        [JsonProperty("achievement_notifications")]
        public bool AchievementNotifications { get; set; } = true;

        [JsonProperty("friend_notifications")]
        public bool FriendNotifications { get; set; } = true;

        [JsonProperty("sale_notifications")]
        public bool SaleNotifications { get; set; } = true;

        [JsonProperty("system_notifications")]
        public bool SystemNotifications { get; set; } = true;

        [JsonProperty("security_notifications")]
        public bool SecurityNotifications { get; set; } = true;

        [JsonProperty("quiet_hours_enabled")]
        public bool QuietHoursEnabled { get; set; }

        [JsonProperty("quiet_hours_start")]
        public string? QuietHoursStart { get; set; }  // "22:00"

        [JsonProperty("quiet_hours_end")]
        public string? QuietHoursEnd { get; set; }    // "08:00"
    }

    /// <summary>
    /// User's installed driver info
    /// </summary>
    public class InstalledDriver
    {
        public string DriverType { get; set; } = "gpu";
        public string Vendor { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string HardwareName { get; set; } = string.Empty;
        public DateTime? LastChecked { get; set; }
    }

    /// <summary>
    /// Driver update check result
    /// </summary>
    public class DriverUpdateStatus
    {
        public InstalledDriver? InstalledDriver { get; set; }
        public DriverVersion? LatestVersion { get; set; }
        public bool UpdateAvailable { get; set; }
        public string? DownloadUrl { get; set; }
        public List<string>? GameOptimizations { get; set; }
        public bool IsGameReady { get; set; }
    }

    /// <summary>
    /// Device catalog entry from backend
    /// </summary>
    public class DeviceCatalogEntry
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("vendor_id")]
        public string VendorId { get; set; } = string.Empty;

        [JsonProperty("product_id")]
        public string ProductId { get; set; } = string.Empty;

        [JsonProperty("brand")]
        public string Brand { get; set; } = string.Empty;  // "logitech", "razer", etc.

        [JsonProperty("brand_display_name")]
        public string BrandDisplayName { get; set; } = string.Empty;  // "Logitech", "Razer"

        [JsonProperty("model_name")]
        public string ModelName { get; set; } = string.Empty;  // "G502 X PLUS"

        [JsonProperty("category")]
        public string Category { get; set; } = string.Empty;  // "mouse", "keyboard", "headset"

        [JsonProperty("software_name")]
        public string? SoftwareName { get; set; }  // "Logitech G HUB"

        [JsonProperty("software_download_url")]
        public string? SoftwareDownloadUrl { get; set; }

        [JsonProperty("has_rgb")]
        public bool HasRgb { get; set; }

        [JsonProperty("is_wireless")]
        public bool IsWireless { get; set; }

        [JsonProperty("has_battery")]
        public bool HasBattery { get; set; }

        [JsonProperty("image_url")]
        public string? ImageUrl { get; set; }

        /// <summary>
        /// Gets category icon
        /// </summary>
        public string CategoryIcon => Category?.ToLower() switch
        {
            "mouse" => "\uE962",
            "keyboard" => "\uE765",
            "headset" => "\uE7F6",
            "controller" => "\uE7FC",
            "webcam" => "\uE714",
            "microphone" => "\uE720",
            "stream_deck" => "\uE80F",
            _ => "\uE772"
        };
    }

    /// <summary>
    /// Vendor ID lookup entry
    /// </summary>
    public class VendorInfo
    {
        [JsonProperty("vendor_id")]
        public string VendorId { get; set; } = string.Empty;

        [JsonProperty("vendor_name")]
        public string VendorName { get; set; } = string.Empty;

        [JsonProperty("display_name")]
        public string DisplayName { get; set; } = string.Empty;

        [JsonProperty("logo_url")]
        public string? LogoUrl { get; set; }
    }

    /// <summary>
    /// Game optimization profile from backend
    /// </summary>
    public class GameOptimizationProfile
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("game_name")]
        public string GameName { get; set; } = string.Empty;

        [JsonProperty("game_executable")]
        public string? GameExecutable { get; set; }

        [JsonProperty("steam_app_id")]
        public int? SteamAppId { get; set; }

        [JsonProperty("config_file_path")]
        public string? ConfigFilePath { get; set; }

        [JsonProperty("config_format")]
        public string? ConfigFormat { get; set; }  // "ini", "json", "xml"

        [JsonProperty("launch_options")]
        public string? LaunchOptions { get; set; }

        [JsonProperty("settings_low")]
        public Dictionary<string, object>? SettingsLow { get; set; }

        [JsonProperty("settings_medium")]
        public Dictionary<string, object>? SettingsMedium { get; set; }

        [JsonProperty("settings_high")]
        public Dictionary<string, object>? SettingsHigh { get; set; }

        [JsonProperty("settings_ultra")]
        public Dictionary<string, object>? SettingsUltra { get; set; }

        [JsonProperty("target_fps_low")]
        public int TargetFpsLow { get; set; }

        [JsonProperty("target_fps_medium")]
        public int TargetFpsMedium { get; set; }

        [JsonProperty("target_fps_high")]
        public int TargetFpsHigh { get; set; }

        [JsonProperty("target_fps_ultra")]
        public int TargetFpsUltra { get; set; }

        [JsonProperty("is_verified")]
        public bool IsVerified { get; set; }

        [JsonProperty("game_image_url")]
        public string? GameImageUrl { get; set; }

        /// <summary>
        /// Gets settings for a specific tier
        /// </summary>
        public Dictionary<string, object>? GetSettingsForTier(string tier) => tier?.ToLower() switch
        {
            "low" => SettingsLow,
            "medium" => SettingsMedium,
            "high" => SettingsHigh,
            "ultra" => SettingsUltra,
            _ => SettingsMedium
        };

        /// <summary>
        /// Gets target FPS for a specific tier
        /// </summary>
        public int GetTargetFpsForTier(string tier) => tier?.ToLower() switch
        {
            "low" => TargetFpsLow,
            "medium" => TargetFpsMedium,
            "high" => TargetFpsHigh,
            "ultra" => TargetFpsUltra,
            _ => TargetFpsMedium
        };
    }

    /// <summary>
    /// User's applied game optimization
    /// </summary>
    public class UserGameOptimization
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;

        [JsonProperty("profile_id")]
        public string ProfileId { get; set; } = string.Empty;

        [JsonProperty("tier_applied")]
        public string TierApplied { get; set; } = string.Empty;

        [JsonProperty("original_settings")]
        public Dictionary<string, object>? OriginalSettings { get; set; }

        [JsonProperty("applied_at")]
        public DateTime AppliedAt { get; set; }

        [JsonProperty("reverted_at")]
        public DateTime? RevertedAt { get; set; }

        public bool IsActive => RevertedAt == null;
    }

    // Note: SubscriptionStatus, ActiveSessionInfo, and LoginHistoryEntry classes
    // are defined in UserProfile.cs to avoid duplication
}
