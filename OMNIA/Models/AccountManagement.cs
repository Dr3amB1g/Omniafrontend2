using System;
using Newtonsoft.Json;

namespace OMNIA.Models
{
    /// <summary>
    /// Status of an account deletion request
    /// </summary>
    public enum DeletionStatus
    {
        /// <summary>Deletion is scheduled but not yet processed</summary>
        Pending,
        /// <summary>User cancelled the deletion request</summary>
        Cancelled,
        /// <summary>Account has been permanently deleted</summary>
        Completed
    }

    /// <summary>
    /// Status of a data export request
    /// </summary>
    public enum ExportStatus
    {
        /// <summary>Export request received, waiting to process</summary>
        Pending,
        /// <summary>Export is currently being generated</summary>
        Processing,
        /// <summary>Export is ready for download</summary>
        Ready,
        /// <summary>Export download link has expired</summary>
        Expired
    }

    /// <summary>
    /// Represents an active login session
    /// </summary>
    public class ActiveSession
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("device_info")]
        public string? DeviceInfo { get; set; }

        [JsonProperty("ip_address")]
        public string? IpAddress { get; set; }

        [JsonProperty("location")]
        public string? Location { get; set; }

        [JsonProperty("login_at")]
        public DateTime LoginAt { get; set; }

        [JsonProperty("last_active_at")]
        public DateTime LastActiveAt { get; set; }

        [JsonProperty("is_current")]
        public bool IsCurrent { get; set; }

        /// <summary>
        /// Gets how long ago this session was last active
        /// </summary>
        public string LastActiveAgo
        {
            get
            {
                var span = DateTime.UtcNow - LastActiveAt;
                if (span.TotalMinutes < 5) return "Active now";
                if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
                if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
                return $"{(int)span.TotalDays}d ago";
            }
        }

        /// <summary>
        /// Gets a display string for the session location
        /// </summary>
        public string LocationDisplay => Location ?? "Unknown location";

        /// <summary>
        /// Gets a display string for the device
        /// </summary>
        public string DeviceDisplay => DeviceInfo ?? "Unknown device";

        /// <summary>
        /// Gets formatted last active time
        /// </summary>
        public string LastActiveFormatted => LastActiveAgo;
    }

    /// <summary>
    /// Represents a historical login attempt
    /// </summary>
    public class LoginHistoryEntry
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("login_at")]
        public DateTime LoginAt { get; set; }

        [JsonProperty("ip_address")]
        public string? IpAddress { get; set; }

        [JsonProperty("location")]
        public string? Location { get; set; }

        [JsonProperty("device_info")]
        public string? DeviceInfo { get; set; }

        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("failure_reason")]
        public string? FailureReason { get; set; }

        /// <summary>
        /// Gets formatted login time
        /// </summary>
        public string LoginTimeDisplay => LoginAt.ToString("MMM dd, yyyy HH:mm");

        /// <summary>
        /// Gets the status text for display
        /// </summary>
        public string StatusText => Success ? "Successful" : "Failed";

        /// <summary>
        /// Gets the status color for display
        /// </summary>
        public string StatusColor => Success ? "#4CAF50" : "#F44336";

        /// <summary>
        /// Gets formatted timestamp for display
        /// </summary>
        public string TimestampFormatted => LoginTimeDisplay;
    }

    /// <summary>
    /// Represents two-factor authentication setup data
    /// </summary>
    public class TwoFactorSetup
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("totp")]
        public TotpData? Totp { get; set; }

        [JsonProperty("friendly_name")]
        public string? FriendlyName { get; set; }

        [JsonProperty("factor_type")]
        public string FactorType { get; set; } = "totp";

        /// <summary>
        /// Gets the QR code URI for authenticator apps
        /// </summary>
        public string? QrCodeUri => Totp?.QrCode;

        /// <summary>
        /// Gets the secret key for manual entry
        /// </summary>
        public string? Secret => Totp?.Secret;
    }

    /// <summary>
    /// TOTP data for 2FA setup
    /// </summary>
    public class TotpData
    {
        [JsonProperty("qr_code")]
        public string? QrCode { get; set; }

        [JsonProperty("secret")]
        public string? Secret { get; set; }

        [JsonProperty("uri")]
        public string? Uri { get; set; }
    }

    /// <summary>
    /// Represents a request to delete an account
    /// </summary>
    public class DeletionRequest
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("requested_at")]
        public DateTime RequestedAt { get; set; }

        [JsonProperty("scheduled_deletion_at")]
        public DateTime ScheduledDeletionAt { get; set; }

        [JsonProperty("reason")]
        public string? Reason { get; set; }

        [JsonProperty("status")]
        public DeletionStatus Status { get; set; } = DeletionStatus.Pending;

        /// <summary>
        /// Grace period in days before deletion is executed
        /// </summary>
        public const int GracePeriodDays = 30;

        /// <summary>
        /// Whether the deletion can still be cancelled
        /// </summary>
        public bool CanCancel =>
            Status == DeletionStatus.Pending &&
            DateTime.UtcNow < ScheduledDeletionAt;

        /// <summary>
        /// Gets the number of days remaining before deletion
        /// </summary>
        public int DaysRemaining
        {
            get
            {
                var remaining = (ScheduledDeletionAt - DateTime.UtcNow).TotalDays;
                return remaining > 0 ? (int)Math.Ceiling(remaining) : 0;
            }
        }

        /// <summary>
        /// Gets the status display text
        /// </summary>
        public string StatusDisplay => Status switch
        {
            DeletionStatus.Pending => $"Scheduled ({DaysRemaining} days remaining)",
            DeletionStatus.Cancelled => "Cancelled",
            DeletionStatus.Completed => "Completed",
            _ => Status.ToString()
        };
    }

    /// <summary>
    /// Represents a request to export user data
    /// </summary>
    public class DataExportRequest
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("requested_at")]
        public DateTime RequestedAt { get; set; }

        [JsonProperty("status")]
        public ExportStatus Status { get; set; } = ExportStatus.Pending;

        [JsonProperty("download_url")]
        public string? DownloadUrl { get; set; }

        [JsonProperty("expires_at")]
        public DateTime? ExpiresAt { get; set; }

        /// <summary>
        /// Whether the export is ready for download
        /// </summary>
        public bool IsReady => Status == ExportStatus.Ready && !IsExpired;

        /// <summary>
        /// Whether the download link has expired
        /// </summary>
        public bool IsExpired =>
            ExpiresAt.HasValue && DateTime.UtcNow > ExpiresAt.Value;

        /// <summary>
        /// Whether the export is still processing
        /// </summary>
        public bool IsProcessing =>
            Status == ExportStatus.Pending || Status == ExportStatus.Processing;

        /// <summary>
        /// Gets the status display text
        /// </summary>
        public string StatusDisplay => Status switch
        {
            ExportStatus.Pending => "Pending",
            ExportStatus.Processing => "Processing...",
            ExportStatus.Ready when IsExpired => "Expired",
            ExportStatus.Ready => "Ready to download",
            ExportStatus.Expired => "Expired",
            _ => Status.ToString()
        };

        /// <summary>
        /// Gets the time until the download expires
        /// </summary>
        public string ExpiresIn
        {
            get
            {
                if (!ExpiresAt.HasValue || IsExpired) return "Expired";
                var span = ExpiresAt.Value - DateTime.UtcNow;
                if (span.TotalHours < 1) return $"{(int)span.TotalMinutes} minutes";
                if (span.TotalDays < 1) return $"{(int)span.TotalHours} hours";
                return $"{(int)span.TotalDays} days";
            }
        }
    }

    /// <summary>
    /// Result from requesting a data export via edge function
    /// </summary>
    public class DataExportResult
    {
        [JsonProperty("success")]
        public bool Success { get; set; }

        [JsonProperty("request_id")]
        public string? RequestId { get; set; }

        [JsonProperty("status")]
        public ExportStatus Status { get; set; } = ExportStatus.Pending;

        [JsonProperty("message")]
        public string? Message { get; set; }

        [JsonProperty("download_url")]
        public string? DownloadUrl { get; set; }

        [JsonProperty("expires_at")]
        public DateTime? ExpiresAt { get; set; }

        [JsonProperty("error")]
        public string? Error { get; set; }

        /// <summary>
        /// Whether the export is ready for download
        /// </summary>
        public bool IsReady => Success && Status == ExportStatus.Ready && !string.IsNullOrEmpty(DownloadUrl);
    }
}
