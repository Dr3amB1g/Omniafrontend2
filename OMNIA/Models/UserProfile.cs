using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OMNIA.Models
{
    /// <summary>
    /// User profile data from Supabase
    /// </summary>
    public class UserProfile
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("username")]
        public string? Username { get; set; }

        [JsonProperty("display_name")]
        public string? DisplayName { get; set; }

        [JsonProperty("avatar_url")]
        public string? AvatarUrl { get; set; }

        [JsonProperty("subscription_tier")]
        public string SubscriptionTier { get; set; } = "free";

        [JsonProperty("subscription_expires_at")]
        public DateTime? SubscriptionExpiresAt { get; set; }

        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public DateTime UpdatedAt { get; set; }

        [JsonProperty("last_active_at")]
        public DateTime? LastActiveAt { get; set; }

        [JsonProperty("total_sessions")]
        public int TotalSessions { get; set; }

        [JsonProperty("active_theme_id")]
        public string ActiveThemeId { get; set; } = "default";

        [JsonProperty("two_factor_enabled")]
        public bool TwoFactorEnabled { get; set; }

        // Computed properties
        public bool IsPro => SubscriptionTier == "pro" || SubscriptionTier == "premium";
        public bool IsPremium => SubscriptionTier == "premium";

        public bool IsSubscriptionActive =>
            IsPro && SubscriptionExpiresAt.HasValue && SubscriptionExpiresAt.Value > DateTime.UtcNow;

        public string DisplayNameOrUsername =>
            !string.IsNullOrEmpty(DisplayName) ? DisplayName :
            !string.IsNullOrEmpty(Username) ? Username : "User";
    }

    /// <summary>
    /// Authentication session data
    /// </summary>
    public class AuthSession
    {
        [JsonProperty("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonProperty("refresh_token")]
        public string RefreshToken { get; set; } = string.Empty;

        [JsonProperty("expires_in")]
        public int ExpiresIn { get; set; }

        [JsonProperty("expires_at")]
        public long? ExpiresAt { get; set; }

        [JsonProperty("token_type")]
        public string TokenType { get; set; } = "bearer";

        [JsonProperty("user")]
        public AuthUser? User { get; set; }

        /// <summary>
        /// Check if token is expired. If ExpiresAt is not set, check if token is older than 1 hour (JWT default)
        /// </summary>
        public bool IsExpired
        {
            get
            {
                if (ExpiresAt.HasValue)
                {
                    return DateTimeOffset.FromUnixTimeSeconds(ExpiresAt.Value) < DateTimeOffset.UtcNow;
                }
                // If ExpiresAt is not set, assume expired to force refresh
                return true;
            }
        }
    }

    /// <summary>
    /// Supabase auth user data
    /// </summary>
    public class AuthUser
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("email")]
        public string? Email { get; set; }

        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public DateTime? UpdatedAt { get; set; }

        [JsonProperty("email_confirmed_at")]
        public DateTime? EmailConfirmedAt { get; set; }

        public bool IsEmailConfirmed => EmailConfirmedAt.HasValue;
    }

    /// <summary>
    /// Auth response wrapper
    /// </summary>
    public class AuthResponse
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public AuthSession? Session { get; set; }
        public AuthUser? User { get; set; }
    }

    /// <summary>
    /// Subscription status from the check-subscription Edge Function
    /// </summary>
    public class SubscriptionStatus
    {
        [JsonProperty("user_id")]
        public string UserId { get; set; } = string.Empty;

        [JsonProperty("subscription_tier")]
        public string SubscriptionTier { get; set; } = "free";

        [JsonProperty("is_active")]
        public bool IsActive { get; set; }

        [JsonProperty("status")]
        public string? Status { get; set; }

        [JsonProperty("current_period_end")]
        public DateTime? CurrentPeriodEnd { get; set; }

        [JsonProperty("cancel_at_period_end")]
        public bool CancelAtPeriodEnd { get; set; }

        [JsonProperty("trial_end")]
        public DateTime? TrialEnd { get; set; }

        [JsonProperty("is_trial")]
        public bool IsTrial { get; set; }

        [JsonProperty("features")]
        public string[]? Features { get; set; }
    }

    /// <summary>
    /// Result from creating a Stripe checkout session
    /// </summary>
    public class CheckoutResult
    {
        [JsonProperty("session_id")]
        public string? SessionId { get; set; }

        [JsonProperty("url")]
        public string? Url { get; set; }

        [JsonProperty("error")]
        public string? Error { get; set; }

        public bool Success => !string.IsNullOrEmpty(Url) && string.IsNullOrEmpty(Error);
    }

    /// <summary>
    /// Result from subscription management operations
    /// </summary>
    public class ManageSubscriptionResult
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("message")]
        public string? Message { get; set; }

        [JsonProperty("error")]
        public string? Error { get; set; }

        [JsonProperty("subscription")]
        public SubscriptionDetails? Subscription { get; set; }
    }

    /// <summary>
    /// Detailed subscription information
    /// </summary>
    public class SubscriptionDetails
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("status")]
        public string Status { get; set; } = string.Empty;

        [JsonProperty("current_period_end")]
        public DateTime? CurrentPeriodEnd { get; set; }

        [JsonProperty("cancel_at_period_end")]
        public bool CancelAtPeriodEnd { get; set; }

        [JsonProperty("canceled_at")]
        public DateTime? CanceledAt { get; set; }
    }

    /// <summary>
    /// Feature flag with user access status
    /// </summary>
    public class UserFeature
    {
        [JsonProperty("feature_key")]
        public string FeatureKey { get; set; } = string.Empty;

        [JsonProperty("feature_name")]
        public string FeatureName { get; set; } = string.Empty;

        [JsonProperty("has_access")]
        public bool HasAccess { get; set; }

        [JsonProperty("source")]
        public string? Source { get; set; }  // "tier", "override", "default"
    }
}
