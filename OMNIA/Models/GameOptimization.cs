using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;

namespace OMNIA.Models
{
    #region Backend Optimization Profiles

    /// <summary>
    /// Game optimization profile from Supabase backend (game_optimization_profiles table)
    /// </summary>
    public class BackendGameOptimizationProfile
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("game_name")]
        public string GameName { get; set; } = string.Empty;

        [JsonProperty("game_executable")]
        public string? GameExecutable { get; set; }

        [JsonProperty("steam_app_id")]
        public int? SteamAppId { get; set; }

        [JsonProperty("epic_app_id")]
        public string? EpicAppId { get; set; }

        [JsonProperty("igdb_id")]
        public int? IgdbId { get; set; }

        [JsonProperty("config_file_path")]
        public string? ConfigFilePath { get; set; }

        [JsonProperty("config_file_name")]
        public string? ConfigFileName { get; set; }

        [JsonProperty("config_format")]
        public string? ConfigFormat { get; set; } // ini, json, xml

        [JsonProperty("settings_low")]
        public Dictionary<string, object>? SettingsLow { get; set; }

        [JsonProperty("settings_medium")]
        public Dictionary<string, object>? SettingsMedium { get; set; }

        [JsonProperty("settings_high")]
        public Dictionary<string, object>? SettingsHigh { get; set; }

        [JsonProperty("settings_ultra")]
        public Dictionary<string, object>? SettingsUltra { get; set; }

        [JsonProperty("launch_options")]
        public string? LaunchOptions { get; set; }

        [JsonProperty("nvidia_profile_settings")]
        public Dictionary<string, object>? NvidiaProfileSettings { get; set; }

        [JsonProperty("amd_profile_settings")]
        public Dictionary<string, object>? AmdProfileSettings { get; set; }

        [JsonProperty("target_fps_low")]
        public int? TargetFpsLow { get; set; }

        [JsonProperty("target_fps_medium")]
        public int? TargetFpsMedium { get; set; }

        [JsonProperty("target_fps_high")]
        public int? TargetFpsHigh { get; set; }

        [JsonProperty("target_fps_ultra")]
        public int? TargetFpsUltra { get; set; }

        [JsonProperty("community_votes")]
        public int CommunityVotes { get; set; }

        [JsonProperty("avg_fps_improvement")]
        public decimal? AvgFpsImprovement { get; set; }

        [JsonProperty("times_applied")]
        public int TimesApplied { get; set; }

        [JsonProperty("is_verified")]
        public bool IsVerified { get; set; }

        [JsonProperty("created_at")]
        public DateTime CreatedAt { get; set; }

        [JsonProperty("updated_at")]
        public DateTime UpdatedAt { get; set; }

        // Helper properties
        public bool HasLowPreset => SettingsLow != null && SettingsLow.Count > 0;
        public bool HasMediumPreset => SettingsMedium != null && SettingsMedium.Count > 0;
        public bool HasHighPreset => SettingsHigh != null && SettingsHigh.Count > 0;
        public bool HasUltraPreset => SettingsUltra != null && SettingsUltra.Count > 0;

        public string FpsImprovementDisplay => AvgFpsImprovement.HasValue
            ? $"+{AvgFpsImprovement.Value:F0}% FPS"
            : "";

        public string VotesDisplay => CommunityVotes > 0
            ? $"{CommunityVotes:N0} votes"
            : "";

        public string TimesAppliedDisplay => TimesApplied > 0
            ? $"Applied {TimesApplied:N0} times"
            : "";
    }

    #endregion

    #region Hardware Analysis

    /// <summary>
    /// Complete hardware specification analysis
    /// </summary>
    public class HardwareProfile : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // CPU
        public string CpuName { get; set; } = "Unknown";
        public int CpuCores { get; set; }
        public int CpuThreads { get; set; }
        public double CpuBaseClock { get; set; } // MHz
        public double CpuBoostClock { get; set; } // MHz
        public int CpuScore { get; set; } // 0-100 performance score

        // GPU
        public string GpuName { get; set; } = "Unknown";
        public double GpuMemoryMB { get; set; }
        public string GpuDriver { get; set; } = "Unknown";
        public int GpuScore { get; set; } // 0-100 performance score
        public bool IsNvidia => GpuName.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
                                GpuName.Contains("GeForce", StringComparison.OrdinalIgnoreCase);
        public bool IsAmd => GpuName.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                            GpuName.Contains("Radeon", StringComparison.OrdinalIgnoreCase);
        public bool IsIntel => GpuName.Contains("Intel", StringComparison.OrdinalIgnoreCase);

        // RAM
        public double RamTotalMB { get; set; }
        public double RamSpeedMHz { get; set; }
        public int RamScore { get; set; } // 0-100

        // Storage
        public bool HasSsd { get; set; }
        public double StorageSpeedMBs { get; set; }

        // Display
        public int DisplayWidth { get; set; }
        public int DisplayHeight { get; set; }
        public int DisplayRefreshRate { get; set; }
        public string DisplayResolution => $"{DisplayWidth}x{DisplayHeight}";

        // Overall
        private HardwareTier _tier = HardwareTier.Medium;
        public HardwareTier Tier
        {
            get => _tier;
            set { _tier = value; OnPropertyChanged(); OnPropertyChanged(nameof(TierName)); OnPropertyChanged(nameof(TierColor)); OnPropertyChanged(nameof(TierDescription)); }
        }

        public string TierName => Tier switch
        {
            HardwareTier.Low => "Entry Level",
            HardwareTier.Medium => "Mid-Range",
            HardwareTier.High => "High-End",
            HardwareTier.Ultra => "Enthusiast",
            _ => "Unknown"
        };

        public string TierColor => Tier switch
        {
            HardwareTier.Low => "#FF9800",
            HardwareTier.Medium => "#2196F3",
            HardwareTier.High => "#4CAF50",
            HardwareTier.Ultra => "#9C27B0",
            _ => "#9E9E9E"
        };

        public string TierEmoji => Tier switch
        {
            HardwareTier.Low => "🎮",
            HardwareTier.Medium => "⚡",
            HardwareTier.High => "🔥",
            HardwareTier.Ultra => "🚀",
            _ => "🎮"
        };

        public string TierDescription => Tier switch
        {
            HardwareTier.Low => "Suitable for Low-Medium settings at 1080p",
            HardwareTier.Medium => "Suitable for Medium-High settings at 1080p",
            HardwareTier.High => "Suitable for High-Ultra settings at 1080p-1440p",
            HardwareTier.Ultra => "Suitable for Ultra settings at 1440p-4K",
            _ => "Hardware analysis required"
        };

        private int _overallScore;
        public int OverallScore
        {
            get => _overallScore;
            set { _overallScore = value; OnPropertyChanged(); }
        }

        public string GpuMemoryFormatted => $"{GpuMemoryMB / 1024:F0} GB VRAM";
        public string RamFormatted => $"{RamTotalMB / 1024:F0} GB RAM";
        public string CpuCoresFormatted => $"{CpuCores}C/{CpuThreads}T";

        public DateTime LastAnalyzed { get; set; } = DateTime.Now;
    }

    public enum HardwareTier
    {
        Low,      // Can run games at Low-Medium 1080p
        Medium,   // Can run games at Medium-High 1080p
        High,     // Can run games at High-Ultra 1080p/1440p
        Ultra     // Can run games at Ultra 1440p/4K
    }

    #endregion

    #region Optimization Profiles

    /// <summary>
    /// User-selectable optimization profile
    /// </summary>
    public enum OptimizationProfile
    {
        Performance,  // Max FPS, competitive settings
        Balanced,     // Balance between FPS and quality
        Quality,      // Best visuals possible
        Recommended   // OMNIA's smart recommendation
    }

    /// <summary>
    /// Game graphics setting levels
    /// </summary>
    public enum SettingLevel
    {
        Off = 0,
        Low = 1,
        Medium = 2,
        High = 3,
        Ultra = 4,
        Custom = 5
    }

    /// <summary>
    /// Standard graphics settings that most games have
    /// </summary>
    public class GraphicsSettings : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // Resolution
        public int ResolutionWidth { get; set; } = 1920;
        public int ResolutionHeight { get; set; } = 1080;
        public string Resolution => $"{ResolutionWidth}x{ResolutionHeight}";

        // Display Mode
        public string DisplayMode { get; set; } = "Fullscreen"; // Fullscreen, Windowed, Borderless

        // Frame Rate
        public int TargetFps { get; set; } = 60;
        public bool VSync { get; set; } = false;
        public bool UnlimitedFps { get; set; } = true;

        // Quality Presets
        public SettingLevel OverallQuality { get; set; } = SettingLevel.High;
        public SettingLevel TextureQuality { get; set; } = SettingLevel.High;
        public SettingLevel ShadowQuality { get; set; } = SettingLevel.High;
        public SettingLevel AntiAliasing { get; set; } = SettingLevel.Medium;
        public SettingLevel PostProcessing { get; set; } = SettingLevel.High;
        public SettingLevel EffectsQuality { get; set; } = SettingLevel.High;
        public SettingLevel ViewDistance { get; set; } = SettingLevel.High;
        public SettingLevel FoliageQuality { get; set; } = SettingLevel.Medium;

        // Advanced
        public bool RayTracing { get; set; } = false;
        public bool DLSS { get; set; } = false;
        public bool FSR { get; set; } = false;
        public int RenderScale { get; set; } = 100; // Percentage
        public bool MotionBlur { get; set; } = false;
        public bool DepthOfField { get; set; } = true;
        public bool Bloom { get; set; } = true;
        public bool AmbientOcclusion { get; set; } = true;

        // Performance metrics estimates
        public int EstimatedFps { get; set; }
        public string FpsEstimate => EstimatedFps > 0 ? $"~{EstimatedFps} FPS" : "Unknown";
    }

    #endregion

    #region Game-Specific Optimization

    /// <summary>
    /// Game optimization info - ties a game to its optimal settings
    /// </summary>
    public class GameOptimizationInfo : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public string GameId { get; set; } = string.Empty;
        public string GameName { get; set; } = string.Empty;
        public string GamePath { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty; // Steam, Epic, GOG, etc.
        public string CoverImagePath { get; set; } = string.Empty;

        // Cover image for display
        private System.Windows.Media.ImageSource? _coverImage;
        public System.Windows.Media.ImageSource? CoverImage
        {
            get => _coverImage;
            set { _coverImage = value; OnPropertyChanged(); }
        }

        // Backend profile info
        public string BackendProfileId { get; set; } = string.Empty;
        public bool HasVerifiedProfile { get; set; }
        public string RecommendedLaunchOptions { get; set; } = string.Empty;

        // Config file info
        public string ConfigFilePath { get; set; } = string.Empty;
        public string ConfigFileType { get; set; } = "ini"; // ini, xml, json, cfg, registry
        public bool HasKnownConfig { get; set; }

        // Current state
        private bool _isOptimized;
        public bool IsOptimized
        {
            get => _isOptimized;
            set { _isOptimized = value; OnPropertyChanged(); OnPropertyChanged(nameof(OptimizationStatus)); OnPropertyChanged(nameof(StatusColor)); }
        }

        private OptimizationProfile _currentProfile = OptimizationProfile.Recommended;
        public OptimizationProfile CurrentProfile
        {
            get => _currentProfile;
            set { _currentProfile = value; OnPropertyChanged(); OnPropertyChanged(nameof(ProfileName)); }
        }

        public string ProfileName => CurrentProfile switch
        {
            OptimizationProfile.Performance => "Performance",
            OptimizationProfile.Balanced => "Balanced",
            OptimizationProfile.Quality => "Quality",
            OptimizationProfile.Recommended => "Recommended",
            _ => "Unknown"
        };

        public string OptimizationStatus => IsOptimized
            ? $"Optimized ({ProfileName})"
            : HasVerifiedProfile ? "Verified Profile" : "Not Optimized";
        public string StatusColor => IsOptimized
            ? "#4CAF50"
            : HasVerifiedProfile ? "#2196F3" : "#FF9800";

        // Display property for showing verified badge
        public string VerifiedBadge => HasVerifiedProfile ? "✓" : "";
        public bool ShowVerifiedBadge => HasVerifiedProfile;

        // Current game settings (before optimization)
        public GraphicsSettings? CurrentSettings { get; set; }

        // Settings for each profile
        public GraphicsSettings? PerformanceSettings { get; set; }
        public GraphicsSettings? BalancedSettings { get; set; }
        public GraphicsSettings? QualitySettings { get; set; }
        public GraphicsSettings? RecommendedSettings { get; set; }

        // Selected preview preset (for interactive comparison)
        private string _selectedPreviewPreset = "Balanced";
        public string SelectedPreviewPreset
        {
            get => _selectedPreviewPreset;
            set
            {
                _selectedPreviewPreset = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(PreviewSettings));
                OnPropertyChanged(nameof(PreviewFps));
                OnPropertyChanged(nameof(IsPreviewQuality));
                OnPropertyChanged(nameof(IsPreviewBalanced));
                OnPropertyChanged(nameof(IsPreviewPerformance));
            }
        }

        public bool IsPreviewQuality => SelectedPreviewPreset == "Quality";
        public bool IsPreviewBalanced => SelectedPreviewPreset == "Balanced";
        public bool IsPreviewPerformance => SelectedPreviewPreset == "Performance";

        public GraphicsSettings? PreviewSettings => SelectedPreviewPreset switch
        {
            "Quality" => QualitySettings,
            "Performance" => PerformanceSettings,
            _ => BalancedSettings
        };

        public int PreviewFps => SelectedPreviewPreset switch
        {
            "Quality" => EstimatedFpsQuality,
            "Performance" => EstimatedFpsPerformance,
            _ => EstimatedFpsBalanced
        };

        // Applied settings
        public GraphicsSettings? AppliedSettings { get; set; }
        public DateTime? LastOptimized { get; set; }

        // Optimization state
        private bool _isOptimizing;
        public bool IsOptimizing
        {
            get => _isOptimizing;
            set { _isOptimizing = value; OnPropertyChanged(); }
        }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }

        private bool _isExpanded;
        public bool IsExpanded
        {
            get => _isExpanded;
            set { _isExpanded = value; OnPropertyChanged(); }
        }

        // Performance estimates
        public int EstimatedFpsPerformance { get; set; }
        public int EstimatedFpsBalanced { get; set; }
        public int EstimatedFpsQuality { get; set; }
        public int EstimatedFpsRecommended { get; set; }

        public GraphicsSettings? GetSettingsForProfile(OptimizationProfile profile) => profile switch
        {
            OptimizationProfile.Performance => PerformanceSettings,
            OptimizationProfile.Balanced => BalancedSettings,
            OptimizationProfile.Quality => QualitySettings,
            OptimizationProfile.Recommended => RecommendedSettings,
            _ => RecommendedSettings
        };
    }

    /// <summary>
    /// Known game configuration template
    /// </summary>
    public class GameConfigTemplate
    {
        public string GameId { get; set; } = string.Empty;
        public string GameName { get; set; } = string.Empty;
        public List<string> ExecutableNames { get; set; } = new(); // To identify the game
        public string ConfigPathPattern { get; set; } = string.Empty; // e.g., "%LOCALAPPDATA%/GameName/config.ini"
        public string ConfigType { get; set; } = "ini"; // ini, xml, json, cfg
        public Dictionary<string, string> SettingMappings { get; set; } = new(); // Our setting name -> game's setting name
        public Dictionary<string, Dictionary<SettingLevel, string>> SettingValues { get; set; } = new(); // Setting -> Level -> Value
        public bool SupportsRayTracing { get; set; }
        public bool SupportsDLSS { get; set; }
        public bool SupportsFSR { get; set; }
    }

    #endregion

    #region Optimization Results & History

    /// <summary>
    /// Result of an optimization operation
    /// </summary>
    public class OptimizationOperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string GameName { get; set; } = string.Empty;
        public OptimizationProfile Profile { get; set; }
        public int SettingsChanged { get; set; }
        public string ConfigPath { get; set; } = string.Empty;
        public string? BackupPath { get; set; }
        public List<SettingChange> Changes { get; set; } = new();
        public int EstimatedFpsGain { get; set; }
    }

    /// <summary>
    /// Individual setting change record
    /// </summary>
    public class SettingChange
    {
        public string SettingName { get; set; } = string.Empty;
        public string OldValue { get; set; } = string.Empty;
        public string NewValue { get; set; } = string.Empty;
    }

    /// <summary>
    /// Gaming session performance record
    /// </summary>
    public class GamingSessionRecord : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public string GameId { get; set; } = string.Empty;
        public string GameName { get; set; } = string.Empty;
        public DateTime SessionStart { get; set; }
        public DateTime SessionEnd { get; set; }
        public TimeSpan Duration => SessionEnd - SessionStart;
        public string DurationFormatted => $"{Duration.Hours:D2}:{Duration.Minutes:D2}";

        // Performance metrics
        public double AverageFps { get; set; }
        public double MinFps { get; set; }
        public double MaxFps { get; set; }
        public double Fps1Percent { get; set; } // 1% low
        public double AverageCpuUsage { get; set; }
        public double AverageGpuUsage { get; set; }
        public double PeakCpuTemp { get; set; }
        public double PeakGpuTemp { get; set; }
        public double AverageRamUsage { get; set; }

        // Optimization state at time of session
        public bool WasOptimized { get; set; }
        public OptimizationProfile? ProfileUsed { get; set; }

        // Comparison
        public double FpsImprovement { get; set; } // Compared to non-optimized
        public string FpsImprovementFormatted => FpsImprovement > 0 ? $"+{FpsImprovement:F0}%" : $"{FpsImprovement:F0}%";
        public string FpsImprovementColor => FpsImprovement > 0 ? "#4CAF50" : FpsImprovement < 0 ? "#F44336" : "#9E9E9E";
    }

    #endregion

    #region Quick Optimization Presets

    /// <summary>
    /// System-wide quick optimization action
    /// </summary>
    public class QuickOptimizationAction : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty; // System, Memory, Network, Graphics

        private bool _isEnabled;
        public bool IsEnabled
        {
            get => _isEnabled;
            set { _isEnabled = value; OnPropertyChanged(); OnPropertyChanged(nameof(StatusText)); OnPropertyChanged(nameof(StatusColor)); }
        }

        public string StatusText => IsEnabled ? "Enabled" : "Disabled";
        public string StatusColor => IsEnabled ? "#4CAF50" : "#9E9E9E";

        private bool _isApplying;
        public bool IsApplying
        {
            get => _isApplying;
            set { _isApplying = value; OnPropertyChanged(); }
        }

        public int PerformanceImpact { get; set; } // 1-10 scale
        public string ImpactDescription => PerformanceImpact switch
        {
            >= 8 => "High Impact",
            >= 5 => "Medium Impact",
            _ => "Low Impact"
        };

        public Action? EnableAction { get; set; }
        public Action? DisableAction { get; set; }
        public Func<bool>? CheckStatus { get; set; }
    }

    #endregion

    #region UI Display Models

    /// <summary>
    /// Real-time performance metric for display
    /// </summary>
    public class PerformanceMetricDisplay : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public string Name { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;

        private double _value;
        public double Value
        {
            get => _value;
            set { _value = value; OnPropertyChanged(); OnPropertyChanged(nameof(ValueFormatted)); OnPropertyChanged(nameof(StatusColor)); }
        }

        public string Unit { get; set; } = string.Empty;
        public string ValueFormatted => $"{Value:F0}{Unit}";

        public double MaxValue { get; set; } = 100;
        public double WarningThreshold { get; set; } = 70;
        public double CriticalThreshold { get; set; } = 90;

        public string StatusColor
        {
            get
            {
                if (Value >= CriticalThreshold) return "#F44336";
                if (Value >= WarningThreshold) return "#FF9800";
                return "#4CAF50";
            }
        }

        private double _trend; // Positive = improving, Negative = declining
        public double Trend
        {
            get => _trend;
            set { _trend = value; OnPropertyChanged(); OnPropertyChanged(nameof(TrendIcon)); OnPropertyChanged(nameof(TrendColor)); }
        }

        public string TrendIcon => Trend > 0 ? "▲" : Trend < 0 ? "▼" : "●";
        public string TrendColor => Trend > 0 ? "#4CAF50" : Trend < 0 ? "#F44336" : "#9E9E9E";
    }

    /// <summary>
    /// Profile card for UI display
    /// </summary>
    public class OptimizationProfileCard : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public OptimizationProfile Profile { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Color { get; set; } = "#2196F3";

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); OnPropertyChanged(nameof(BorderColor)); }
        }

        public string BorderColor => IsSelected ? Color : "Transparent";

        // Estimated outcomes
        public int EstimatedFps { get; set; }
        public string QualityLevel { get; set; } = "Medium";
        public string FpsEstimate => $"~{EstimatedFps} FPS";
    }

    #endregion
}
