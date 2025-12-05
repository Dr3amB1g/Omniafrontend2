using System;
using Newtonsoft.Json;

namespace OMNIA.Models
{
    /// <summary>
    /// Profile visibility levels
    /// </summary>
    public enum VisibilityLevel
    {
        /// <summary>Visible to everyone</summary>
        Public,
        /// <summary>Visible only to friends</summary>
        FriendsOnly,
        /// <summary>Visible only to the user</summary>
        Private
    }

    /// <summary>
    /// Color blind accessibility modes
    /// </summary>
    public enum ColorBlindMode
    {
        /// <summary>No color blind adjustments</summary>
        None,
        /// <summary>Red-green color blindness (most common)</summary>
        Deuteranopia,
        /// <summary>Red color blindness</summary>
        Protanopia,
        /// <summary>Blue-yellow color blindness</summary>
        Tritanopia
    }

    /// <summary>
    /// Supported account providers for OAuth linking
    /// </summary>
    public enum AccountProvider
    {
        Google,
        Discord,
        Steam,
        Twitch,
        Xbox,
        PlayStation
    }

    /// <summary>
    /// User notification preferences
    /// </summary>
    public class NotificationPreferences
    {
        [JsonProperty("email_notifications")]
        public bool EmailNotifications { get; set; } = true;

        [JsonProperty("email_marketing")]
        public bool EmailMarketing { get; set; } = true;

        [JsonProperty("email_product_updates")]
        public bool EmailProductUpdates { get; set; } = true;

        [JsonProperty("email_security_alerts")]
        public bool EmailSecurityAlerts { get; set; } = true;

        [JsonProperty("push_notifications")]
        public bool PushNotifications { get; set; } = true;

        [JsonProperty("push_enabled")]
        public bool PushEnabled { get; set; } = true;

        [JsonProperty("push_game_updates")]
        public bool PushGameUpdates { get; set; } = true;

        [JsonProperty("push_friend_activity")]
        public bool PushFriendActivity { get; set; } = true;

        [JsonProperty("push_achievements")]
        public bool PushAchievements { get; set; } = true;

        [JsonProperty("push_promotions")]
        public bool PushPromotions { get; set; } = false;

        [JsonProperty("game_updates")]
        public bool GameUpdates { get; set; } = true;

        [JsonProperty("friend_activity")]
        public bool FriendActivity { get; set; } = true;

        [JsonProperty("promotions")]
        public bool Promotions { get; set; } = false;

        [JsonProperty("security_alerts")]
        public bool SecurityAlerts { get; set; } = true;

        [JsonProperty("in_app_notifications")]
        public bool InAppNotifications { get; set; } = true;

        [JsonProperty("sound_enabled")]
        public bool SoundEnabled { get; set; } = true;

        /// <summary>
        /// Whether any notifications are enabled
        /// </summary>
        public bool HasAnyEnabled =>
            EmailNotifications || PushNotifications ||
            GameUpdates || FriendActivity ||
            Promotions || SecurityAlerts;

        /// <summary>
        /// Disables all optional notifications (keeps security alerts)
        /// </summary>
        public void DisableAll()
        {
            EmailNotifications = false;
            EmailMarketing = false;
            EmailProductUpdates = false;
            PushNotifications = false;
            PushEnabled = false;
            PushGameUpdates = false;
            PushFriendActivity = false;
            PushAchievements = false;
            PushPromotions = false;
            GameUpdates = false;
            FriendActivity = false;
            Promotions = false;
            InAppNotifications = false;
            SoundEnabled = false;
            // SecurityAlerts and EmailSecurityAlerts remain true for safety
        }
    }

    /// <summary>
    /// User privacy settings
    /// </summary>
    public class PrivacySettings
    {
        [JsonProperty("profile_visibility")]
        public VisibilityLevel ProfileVisibility { get; set; } = VisibilityLevel.Public;

        [JsonProperty("show_online_status")]
        public bool ShowOnlineStatus { get; set; } = true;

        [JsonProperty("show_activity")]
        public bool ShowActivity { get; set; } = true;

        [JsonProperty("show_game_stats")]
        public bool ShowGameStats { get; set; } = true;

        [JsonProperty("show_game_library")]
        public bool ShowGameLibrary { get; set; } = true;

        [JsonProperty("show_achievements")]
        public bool ShowAchievements { get; set; } = true;

        [JsonProperty("allow_friend_requests")]
        public bool AllowFriendRequests { get; set; } = true;

        [JsonProperty("allow_messages")]
        public string AllowMessages { get; set; } = "everyone";

        [JsonProperty("show_in_search")]
        public bool ShowInSearch { get; set; } = true;

        [JsonProperty("data_collection_consent")]
        public bool DataCollectionConsent { get; set; } = true;

        /// <summary>
        /// Whether the profile is publicly visible
        /// </summary>
        public bool IsPublic => ProfileVisibility == VisibilityLevel.Public;

        /// <summary>
        /// Whether the profile is completely private
        /// </summary>
        public bool IsPrivate => ProfileVisibility == VisibilityLevel.Private;

        /// <summary>
        /// Gets the visibility display text
        /// </summary>
        public string VisibilityDisplayText => ProfileVisibility switch
        {
            VisibilityLevel.Public => "Public - Anyone can view",
            VisibilityLevel.FriendsOnly => "Friends Only",
            VisibilityLevel.Private => "Private - Only you",
            _ => ProfileVisibility.ToString()
        };
    }

    /// <summary>
    /// User accessibility settings
    /// </summary>
    public class AccessibilitySettings
    {
        [JsonProperty("reduced_motion")]
        public bool ReducedMotion { get; set; } = false;

        [JsonProperty("reduce_motion")]
        public bool ReduceMotion { get; set; } = false;

        [JsonProperty("reduce_transparency")]
        public bool ReduceTransparency { get; set; } = false;

        [JsonProperty("high_contrast")]
        public bool HighContrast { get; set; } = false;

        [JsonProperty("large_text")]
        public bool LargeText { get; set; } = false;

        [JsonProperty("font_size")]
        public string FontSize { get; set; } = "medium";

        [JsonProperty("screen_reader_support")]
        public bool ScreenReaderSupport { get; set; } = false;

        [JsonProperty("screen_reader_optimized")]
        public bool ScreenReaderOptimized { get; set; } = false;

        [JsonProperty("keyboard_navigation")]
        public bool KeyboardNavigation { get; set; } = true;

        [JsonProperty("color_blind_mode")]
        public ColorBlindMode ColorBlindMode { get; set; } = ColorBlindMode.None;

        /// <summary>
        /// Whether any accessibility settings are enabled
        /// </summary>
        public bool HasAnyEnabled =>
            ReducedMotion || ReduceMotion || HighContrast || LargeText ||
            ScreenReaderSupport || ScreenReaderOptimized || ColorBlindMode != ColorBlindMode.None;

        /// <summary>
        /// Gets the color blind mode display text
        /// </summary>
        public string ColorBlindModeDisplayText => ColorBlindMode switch
        {
            ColorBlindMode.None => "Off",
            ColorBlindMode.Deuteranopia => "Deuteranopia (Red-Green)",
            ColorBlindMode.Protanopia => "Protanopia (Red)",
            ColorBlindMode.Tritanopia => "Tritanopia (Blue-Yellow)",
            _ => ColorBlindMode.ToString()
        };

        /// <summary>
        /// Resets all accessibility settings to defaults
        /// </summary>
        public void ResetToDefaults()
        {
            ReducedMotion = false;
            ReduceMotion = false;
            ReduceTransparency = false;
            HighContrast = false;
            LargeText = false;
            FontSize = "medium";
            ScreenReaderSupport = false;
            ScreenReaderOptimized = false;
            KeyboardNavigation = true;
            ColorBlindMode = ColorBlindMode.None;
        }
    }

    /// <summary>
    /// Combined user settings from the database
    /// </summary>
    public class UserSettings
    {
        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;

        // Notification settings
        [JsonProperty("notifications_enabled")]
        public bool NotificationsEnabled { get; set; } = true;

        [JsonProperty("email_notifications")]
        public bool EmailNotifications { get; set; } = true;

        [JsonProperty("game_update_alerts")]
        public bool GameUpdateAlerts { get; set; } = true;

        [JsonProperty("friend_activity_notifications")]
        public bool FriendActivityNotifications { get; set; } = true;

        [JsonProperty("security_alerts")]
        public bool SecurityAlerts { get; set; } = true;

        // Privacy settings
        [JsonProperty("profile_visibility")]
        public string ProfileVisibility { get; set; } = "public";

        [JsonProperty("show_online_status")]
        public bool ShowOnlineStatus { get; set; } = true;

        [JsonProperty("show_game_activity")]
        public bool ShowGameActivity { get; set; } = true;

        [JsonProperty("share_game_stats")]
        public bool ShareGameStats { get; set; } = false;

        // Accessibility settings
        [JsonProperty("reduce_motion")]
        public bool ReduceMotion { get; set; } = false;

        [JsonProperty("high_contrast")]
        public bool HighContrast { get; set; } = false;

        [JsonProperty("large_text")]
        public bool LargeText { get; set; } = false;

        [JsonProperty("screen_reader_optimized")]
        public bool ScreenReaderOptimized { get; set; } = false;

        [JsonProperty("color_blind_mode")]
        public string? ColorBlindMode { get; set; }

        // Timestamps
        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>
    /// Represents a linked third-party account
    /// </summary>
    public class LinkedAccount
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("provider")]
        public AccountProvider Provider { get; set; }

        [JsonProperty("provider_user_id")]
        public string ProviderUserId { get; set; } = string.Empty;

        [JsonProperty("provider_username")]
        public string? ProviderUsername { get; set; }

        [JsonProperty("linked_at")]
        public DateTime LinkedAt { get; set; }

        [JsonProperty("is_verified")]
        public bool IsVerified { get; set; }

        /// <summary>
        /// Gets the provider display name
        /// </summary>
        public string ProviderDisplayName => Provider switch
        {
            AccountProvider.PlayStation => "PlayStation Network",
            AccountProvider.Xbox => "Xbox Live",
            _ => Provider.ToString()
        };

        /// <summary>
        /// Gets the display username (provider username or ID)
        /// </summary>
        public string DisplayUsername =>
            !string.IsNullOrEmpty(ProviderUsername) ? ProviderUsername : ProviderUserId;

        /// <summary>
        /// Gets how long ago the account was linked
        /// </summary>
        public string LinkedAgo
        {
            get
            {
                var span = DateTime.UtcNow - LinkedAt;
                if (span.TotalDays >= 365) return $"{(int)(span.TotalDays / 365)} years ago";
                if (span.TotalDays >= 30) return $"{(int)(span.TotalDays / 30)} months ago";
                if (span.TotalDays >= 1) return $"{(int)span.TotalDays} days ago";
                return "Today";
            }
        }

        /// <summary>
        /// Gets the provider icon glyph (Segoe MDL2 Assets)
        /// </summary>
        public string ProviderIconGlyph => Provider switch
        {
            AccountProvider.Google => "\uE774",
            AccountProvider.Discord => "\uE8BD",
            AccountProvider.Steam => "\uE7FC",
            AccountProvider.Twitch => "\uE714",
            AccountProvider.Xbox => "\uE990",
            AccountProvider.PlayStation => "\uE7FC",
            _ => "\uE71B"
        };
    }
}
