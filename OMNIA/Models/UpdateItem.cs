using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace OMNIA.Models
{
    /// <summary>
    /// Types of updates supported in the Update Center
    /// </summary>
    public enum UpdateType
    {
        App,            // OMNIA application
        GpuDriver,      // GPU drivers (NVIDIA, AMD, Intel)
        Peripheral,     // Peripheral software (Logitech G Hub, Razer Synapse, etc.)
        Audio,          // Audio software (Focusrite, Blue Sherpa, etc.)
        Streaming,      // Streaming software (OBS, Elgato, etc.)
        Monitor,        // Monitor software (Dell Display Manager, etc.)
        System,         // System utilities
        Game            // Game launchers/clients
    }

    /// <summary>
    /// Status of an update item
    /// </summary>
    public enum UpdateStatus
    {
        Unknown,        // Not checked yet
        Checking,       // Currently checking
        UpToDate,       // Latest version installed
        UpdateAvailable,// Update available
        Downloading,    // Currently downloading
        Installing,     // Currently installing
        Failed,         // Check or download failed
        NotInstalled    // Software not installed (recommendation)
    }

    /// <summary>
    /// Priority level for updates
    /// </summary>
    public enum UpdatePriority
    {
        Critical,       // Security or critical fixes
        Important,      // Recommended updates
        Optional,       // Nice to have
        Informational   // Just FYI
    }

    /// <summary>
    /// Unified model for all types of updates
    /// </summary>
    public class UpdateItem : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(name);
            return true;
        }

        #region Identity

        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = string.Empty;
        public string Publisher { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public UpdateType Type { get; set; } = UpdateType.Peripheral;
        public UpdatePriority Priority { get; set; } = UpdatePriority.Optional;

        #endregion

        #region Version Info

        public string CurrentVersion { get; set; } = string.Empty;
        public string LatestVersion { get; set; } = string.Empty;
        public DateTime? ReleaseDate { get; set; }
        public string ReleaseNotes { get; set; } = string.Empty;
        public string[] ChangeLog { get; set; } = Array.Empty<string>();

        #endregion

        #region Download Info

        public string DownloadUrl { get; set; } = string.Empty;
        public long DownloadSizeBytes { get; set; }
        public string DownloadSizeDisplay => DownloadSizeBytes switch
        {
            < 1024 => $"{DownloadSizeBytes} B",
            < 1024 * 1024 => $"{DownloadSizeBytes / 1024.0:F1} KB",
            < 1024 * 1024 * 1024 => $"{DownloadSizeBytes / (1024.0 * 1024):F1} MB",
            _ => $"{DownloadSizeBytes / (1024.0 * 1024 * 1024):F2} GB"
        };

        #endregion

        #region Status

        private UpdateStatus _status = UpdateStatus.Unknown;
        public UpdateStatus Status
        {
            get => _status;
            set
            {
                if (SetProperty(ref _status, value))
                {
                    OnPropertyChanged(nameof(StatusText));
                    OnPropertyChanged(nameof(StatusColor));
                    OnPropertyChanged(nameof(IsActionable));
                    OnPropertyChanged(nameof(ShowDownloadButton));
                    OnPropertyChanged(nameof(ShowCheckButton));
                    OnPropertyChanged(nameof(IsChecking));
                }
            }
        }

        private double _progress;
        public double Progress
        {
            get => _progress;
            set => SetProperty(ref _progress, value);
        }

        private string _statusMessage = string.Empty;
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        #endregion

        #region Display Properties

        public string Icon => Type switch
        {
            UpdateType.App => "\uE895",           // App icon
            UpdateType.GpuDriver => "\uE7F4",     // GPU/Monitor icon
            UpdateType.Peripheral => "\uE962",    // Mouse/peripheral
            UpdateType.Audio => "\uE995",         // Speaker
            UpdateType.Streaming => "\uE714",     // Video
            UpdateType.Monitor => "\uE7F4",       // Monitor
            UpdateType.System => "\uE770",        // Settings
            UpdateType.Game => "\uE7FC",          // Game controller
            _ => "\uE896"                          // Download
        };

        public string TypeEmoji => Type switch
        {
            UpdateType.App => "🚀",
            UpdateType.GpuDriver => "🎮",
            UpdateType.Peripheral => "🖱️",
            UpdateType.Audio => "🎧",
            UpdateType.Streaming => "📹",
            UpdateType.Monitor => "🖥️",
            UpdateType.System => "⚙️",
            UpdateType.Game => "🎯",
            _ => "📦"
        };

        public string TypeDisplayName => Type switch
        {
            UpdateType.App => "Application",
            UpdateType.GpuDriver => "GPU Driver",
            UpdateType.Peripheral => "Peripheral",
            UpdateType.Audio => "Audio",
            UpdateType.Streaming => "Streaming",
            UpdateType.Monitor => "Monitor",
            UpdateType.System => "System",
            UpdateType.Game => "Game",
            _ => "Software"
        };

        public string StatusText => Status switch
        {
            UpdateStatus.Unknown => "Not Checked",
            UpdateStatus.Checking => "Checking...",
            UpdateStatus.UpToDate => "Up to Date",
            UpdateStatus.UpdateAvailable => "Update Available",
            UpdateStatus.Downloading => $"Downloading... {Progress:F0}%",
            UpdateStatus.Installing => "Installing...",
            UpdateStatus.Failed => "Failed",
            UpdateStatus.NotInstalled => "Not Installed",
            _ => "Unknown"
        };

        public string StatusColor => Status switch
        {
            UpdateStatus.UpToDate => "#10B981",        // Green
            UpdateStatus.UpdateAvailable => "#F59E0B", // Orange
            UpdateStatus.Downloading => "#3B82F6",     // Blue
            UpdateStatus.Installing => "#8B5CF6",      // Purple
            UpdateStatus.Failed => "#EF4444",          // Red
            UpdateStatus.NotInstalled => "#6B7280",    // Gray
            _ => "#6B7280"                              // Gray
        };

        public string PriorityBadge => Priority switch
        {
            UpdatePriority.Critical => "Critical",
            UpdatePriority.Important => "Important",
            UpdatePriority.Optional => "",
            _ => ""
        };

        public string PriorityColor => Priority switch
        {
            UpdatePriority.Critical => "#EF4444",
            UpdatePriority.Important => "#F59E0B",
            _ => "Transparent"
        };

        public bool ShowPriorityBadge => Priority == UpdatePriority.Critical || Priority == UpdatePriority.Important;

        public string VersionDisplay => !string.IsNullOrEmpty(CurrentVersion) && !string.IsNullOrEmpty(LatestVersion)
            ? $"{CurrentVersion} → {LatestVersion}"
            : !string.IsNullOrEmpty(LatestVersion)
                ? $"v{LatestVersion}"
                : !string.IsNullOrEmpty(CurrentVersion)
                    ? $"v{CurrentVersion}"
                    : "";

        public string ReleaseDateDisplay => ReleaseDate?.ToString("MMM d, yyyy") ?? "";

        public bool IsActionable => Status == UpdateStatus.UpdateAvailable || Status == UpdateStatus.NotInstalled;
        public bool ShowDownloadButton => Status == UpdateStatus.UpdateAvailable || Status == UpdateStatus.NotInstalled;
        public bool ShowCheckButton => Status == UpdateStatus.Unknown || Status == UpdateStatus.Failed || Status == UpdateStatus.UpToDate;
        public bool IsChecking => Status == UpdateStatus.Checking;
        public bool IsDownloading => Status == UpdateStatus.Downloading;
        public bool HasUpdate => Status == UpdateStatus.UpdateAvailable;

        #endregion

        #region Branding

        public string BrandKey { get; set; } = string.Empty;
        public string BrandLogoUri { get; set; } = string.Empty;
        public bool HasBrandLogo => !string.IsNullOrEmpty(BrandLogoUri);

        #endregion

        #region Tags/Features

        public bool IsGameReady { get; set; }      // For GPU drivers
        public bool IsWhqlCertified { get; set; } // For drivers
        public bool IsRecommended { get; set; }   // Recommended software
        public bool IsRequired { get; set; }      // Required for device
        public string[] GameOptimizations { get; set; } = Array.Empty<string>(); // Games this driver optimizes

        #endregion

        #region Factory Methods

        /// <summary>
        /// Create update item for OMNIA app
        /// </summary>
        public static UpdateItem CreateAppUpdate(string currentVersion, string? latestVersion, string? releaseNotes, string? downloadUrl)
        {
            var hasUpdate = !string.IsNullOrEmpty(latestVersion) && latestVersion != currentVersion;
            return new UpdateItem
            {
                Id = "omnia_app",
                Name = "OMNIA",
                Publisher = "OMNIA Team",
                Description = "Gaming Hub Application",
                Type = UpdateType.App,
                Priority = hasUpdate ? UpdatePriority.Important : UpdatePriority.Optional,
                CurrentVersion = currentVersion,
                LatestVersion = latestVersion ?? currentVersion,
                ReleaseNotes = releaseNotes ?? "",
                DownloadUrl = downloadUrl ?? "",
                Status = hasUpdate ? UpdateStatus.UpdateAvailable : UpdateStatus.UpToDate,
                BrandKey = "omnia"
            };
        }

        /// <summary>
        /// Create update item for GPU driver
        /// </summary>
        public static UpdateItem CreateGpuDriverUpdate(string gpuName, string vendor, string currentVersion, DriverVersion? latestDriver)
        {
            var hasUpdate = latestDriver != null &&
                           !string.Equals(currentVersion, latestDriver.Version, StringComparison.OrdinalIgnoreCase);

            return new UpdateItem
            {
                Id = $"gpu_driver_{vendor}",
                Name = $"{vendor.ToUpper()} Driver",
                Publisher = vendor switch
                {
                    "nvidia" => "NVIDIA Corporation",
                    "amd" => "AMD",
                    "intel" => "Intel Corporation",
                    _ => vendor
                },
                Description = gpuName,
                Type = UpdateType.GpuDriver,
                Priority = hasUpdate ? UpdatePriority.Important : UpdatePriority.Optional,
                CurrentVersion = currentVersion,
                LatestVersion = latestDriver?.Version ?? "",
                ReleaseDate = latestDriver?.ReleaseDate,
                DownloadUrl = latestDriver?.DownloadUrl ?? "",
                Status = latestDriver == null ? UpdateStatus.Unknown
                       : hasUpdate ? UpdateStatus.UpdateAvailable
                       : UpdateStatus.UpToDate,
                BrandKey = vendor,
                IsGameReady = latestDriver?.IsGameReady ?? false,
                IsWhqlCertified = latestDriver?.IsWhqlCertified ?? false,
                GameOptimizations = latestDriver?.GameOptimizations ?? Array.Empty<string>()
            };
        }

        /// <summary>
        /// Create update item for peripheral software
        /// </summary>
        public static UpdateItem CreatePeripheralSoftware(Services.AccessorySoftwareService.SoftwareInfo software, bool isInstalled = false)
        {
            return new UpdateItem
            {
                Id = $"peripheral_{software.Name.ToLowerInvariant().Replace(" ", "_")}",
                Name = software.Name,
                Publisher = software.SupportedBrands.Length > 0 ? software.SupportedBrands[0] : "",
                Description = software.Description,
                Type = UpdateType.Peripheral,
                Priority = UpdatePriority.Optional,
                DownloadUrl = software.DownloadUrl,
                Status = isInstalled ? UpdateStatus.UpToDate : UpdateStatus.NotInstalled,
                IsRecommended = true,
                BrandKey = software.IconKey
            };
        }

        /// <summary>
        /// Create update item from catalog software
        /// </summary>
        public static UpdateItem CreateFromCatalogSoftware(CatalogSoftware software)
        {
            var type = software.Category switch
            {
                "gpu_driver" => UpdateType.GpuDriver,
                "peripheral_software" => UpdateType.Peripheral,
                "streaming_software" => UpdateType.Streaming,
                "audio_software" => UpdateType.Audio,
                "rgb_software" => UpdateType.Peripheral,
                "monitoring_software" => UpdateType.System,
                "game_launcher" => UpdateType.Game,
                _ => UpdateType.System
            };

            return new UpdateItem
            {
                Id = software.Id,
                Name = software.Name,
                Publisher = software.Vendor,
                Description = software.Description ?? "",
                Type = type,
                Priority = software.IsRequired ? UpdatePriority.Important : UpdatePriority.Optional,
                CurrentVersion = software.InstalledVersion ?? "",
                LatestVersion = software.LatestVersion ?? "",
                ReleaseDate = software.LatestVersionDate,
                DownloadUrl = software.DownloadUrl,
                DownloadSizeBytes = (software.DownloadSizeMb ?? 0) * 1024 * 1024,
                Status = software.IsInstalled
                    ? (software.HasUpdate ? UpdateStatus.UpdateAvailable : UpdateStatus.UpToDate)
                    : UpdateStatus.NotInstalled,
                IsRecommended = software.IsRecommended,
                IsRequired = software.IsRequired,
                BrandLogoUri = software.LogoUrl ?? ""
            };
        }

        #endregion
    }
}
