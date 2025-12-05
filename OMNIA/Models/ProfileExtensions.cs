using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OMNIA.Models
{
    /// <summary>
    /// Supported social platforms for linking
    /// </summary>
    public enum SocialPlatform
    {
        Discord,
        Steam,
        Twitch,
        YouTube,
        Twitter,
        Xbox,
        PlayStation,
        Epic,
        BattleNet
    }

    /// <summary>
    /// Represents a linked social media account
    /// </summary>
    public class SocialLink
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("platform")]
        public SocialPlatform Platform { get; set; }

        [JsonProperty("username")]
        public string Username { get; set; } = string.Empty;

        [JsonProperty("url")]
        public string? Url { get; set; }

        [JsonProperty("is_verified")]
        public bool IsVerified { get; set; }

        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonProperty("display_order")]
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Gets the platform display name
        /// </summary>
        public string PlatformDisplayName => Platform switch
        {
            SocialPlatform.BattleNet => "Battle.net",
            SocialPlatform.YouTube => "YouTube",
            SocialPlatform.PlayStation => "PlayStation",
            _ => Platform.ToString()
        };

        /// <summary>
        /// Gets the platform icon for display
        /// </summary>
        public string PlatformIcon => Platform switch
        {
            SocialPlatform.Discord => "💜",
            SocialPlatform.Steam => "🎮",
            SocialPlatform.Twitch => "📺",
            SocialPlatform.YouTube => "🎥",
            SocialPlatform.Twitter => "𝕏",
            SocialPlatform.Xbox => "⚡",
            SocialPlatform.PlayStation => "🎮",
            SocialPlatform.Epic => "🎯",
            SocialPlatform.BattleNet => "⚔️",
            _ => "🔗"
        };
    }

    /// <summary>
    /// User's gaming preferences and play style
    /// </summary>
    public class GamingPreference
    {
        [JsonProperty("favorite_genres")]
        public List<string> FavoriteGenres { get; set; } = new();

        [JsonProperty("preferred_platforms")]
        public List<string> PreferredPlatforms { get; set; } = new();

        [JsonProperty("play_style")]
        public string? PlayStyle { get; set; }

        [JsonProperty("skill_level")]
        public string? SkillLevel { get; set; }

        /// <summary>
        /// Whether the user has set any preferences
        /// </summary>
        public bool HasPreferences =>
            FavoriteGenres.Count > 0 ||
            PreferredPlatforms.Count > 0 ||
            !string.IsNullOrEmpty(PlayStyle) ||
            !string.IsNullOrEmpty(SkillLevel);
    }

    /// <summary>
    /// Represents a game the user has marked as a favorite
    /// </summary>
    public class FavoriteGame
    {
        [JsonProperty("game_id")]
        public string GameId { get; set; } = string.Empty;

        [JsonProperty("game_name")]
        public string GameName { get; set; } = string.Empty;

        [JsonProperty("platform")]
        public string? Platform { get; set; }

        [JsonProperty("added_at")]
        public DateTime AddedAt { get; set; }

        [JsonProperty("hours_played")]
        public double? HoursPlayed { get; set; }

        /// <summary>
        /// Gets formatted hours played display
        /// </summary>
        public string HoursPlayedDisplay =>
            HoursPlayed.HasValue ? $"{HoursPlayed.Value:N1} hrs" : "Unknown";
    }

    /// <summary>
    /// Represents an achievement badge earned by the user
    /// </summary>
    public class UserBadge
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("badge_key")]
        public string BadgeKey { get; set; } = string.Empty;

        [JsonProperty("badge_name")]
        public string BadgeName { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("icon_url")]
        public string? IconUrl { get; set; }

        [JsonProperty("earned_at")]
        public DateTime EarnedAt { get; set; }

        [JsonProperty("is_displayed")]
        public bool IsDisplayed { get; set; }

        /// <summary>
        /// Gets how long ago the badge was earned
        /// </summary>
        public string EarnedAgo
        {
            get
            {
                var span = DateTime.UtcNow - EarnedAt;
                if (span.TotalDays >= 365) return $"{(int)(span.TotalDays / 365)}y ago";
                if (span.TotalDays >= 30) return $"{(int)(span.TotalDays / 30)}mo ago";
                if (span.TotalDays >= 1) return $"{(int)span.TotalDays}d ago";
                if (span.TotalHours >= 1) return $"{(int)span.TotalHours}h ago";
                return "Just now";
            }
        }
    }

    /// <summary>
    /// Extended profile information beyond basic user data
    /// </summary>
    public class ExtendedProfile
    {
        [JsonProperty("bio")]
        public string? Bio { get; set; }

        [JsonProperty("banner_url")]
        public string? BannerUrl { get; set; }

        [JsonProperty("status")]
        public string? Status { get; set; }

        [JsonProperty("status_message")]
        public string? StatusMessage { get; set; }

        [JsonProperty("country_code")]
        public string? CountryCode { get; set; }

        [JsonProperty("location")]
        public string? Location { get; set; }

        [JsonProperty("website")]
        public string? Website { get; set; }

        [JsonProperty("timezone")]
        public string? Timezone { get; set; }

        [JsonProperty("language")]
        public string? Language { get; set; }

        [JsonProperty("profile_visibility")]
        public string ProfileVisibility { get; set; } = "public";

        [JsonProperty("show_online_status")]
        public bool ShowOnlineStatus { get; set; } = true;

        [JsonProperty("show_activity")]
        public bool ShowActivity { get; set; } = true;

        [JsonProperty("is_public")]
        public bool IsPublic { get; set; } = true;

        [JsonProperty("birthday")]
        public DateTime? Birthday { get; set; }

        [JsonProperty("birthdate")]
        public DateTime? Birthdate { get; set; }

        /// <summary>
        /// Whether the profile has a custom banner
        /// </summary>
        public bool HasCustomBanner => !string.IsNullOrEmpty(BannerUrl);

        /// <summary>
        /// Whether the user has a custom status set
        /// </summary>
        public bool HasCustomStatus => !string.IsNullOrEmpty(StatusMessage);

        /// <summary>
        /// Gets the display status (status message or generic status)
        /// </summary>
        public string DisplayStatus =>
            !string.IsNullOrEmpty(StatusMessage) ? StatusMessage :
            !string.IsNullOrEmpty(Status) ? Status : "Online";

        /// <summary>
        /// Maximum length for bio text
        /// </summary>
        public const int MaxBioLength = 500;

        /// <summary>
        /// Maximum length for status message
        /// </summary>
        public const int MaxStatusLength = 128;
    }
}
