using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace OMNIA.Models
{
    #region Software Catalog

    /// <summary>
    /// Software category types
    /// </summary>
    public enum SoftwareCategory
    {
        GpuDriver,
        PeripheralSoftware,
        StreamingSoftware,
        AudioSoftware,
        RgbSoftware,
        MonitoringSoftware,
        GameLauncher,
        Utility
    }

    /// <summary>
    /// Represents a software application in the catalog
    /// </summary>
    public class CatalogSoftware
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("vendor")]
        public string Vendor { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("category")]
        public string Category { get; set; } = string.Empty;

        [JsonProperty("latest_version")]
        public string? LatestVersion { get; set; }

        [JsonProperty("latest_version_date")]
        public DateTime? LatestVersionDate { get; set; }

        [JsonProperty("download_url")]
        public string DownloadUrl { get; set; } = string.Empty;

        [JsonProperty("download_size_mb")]
        public int? DownloadSizeMb { get; set; }

        [JsonProperty("min_windows_version")]
        public string? MinWindowsVersion { get; set; }

        [JsonProperty("supports_windows_11")]
        public bool SupportsWindows11 { get; set; } = true;

        [JsonProperty("requires_account")]
        public bool RequiresAccount { get; set; }

        [JsonProperty("is_free")]
        public bool IsFree { get; set; } = true;

        [JsonProperty("registry_key")]
        public string? RegistryKey { get; set; }

        [JsonProperty("install_path_pattern")]
        public string? InstallPathPattern { get; set; }

        [JsonProperty("executable_name")]
        public string? ExecutableName { get; set; }

        [JsonProperty("process_name")]
        public string? ProcessName { get; set; }

        [JsonProperty("supports_rgb")]
        public bool SupportsRgb { get; set; }

        [JsonProperty("supports_macros")]
        public bool SupportsMacros { get; set; }

        [JsonProperty("supports_profiles")]
        public bool SupportsProfiles { get; set; }

        [JsonProperty("supports_cloud_sync")]
        public bool SupportsCloudSync { get; set; }

        [JsonProperty("supports_firmware_update")]
        public bool SupportsFirmwareUpdate { get; set; }

        [JsonProperty("supported_vendors")]
        public string[]? SupportedVendors { get; set; }

        [JsonProperty("icon_url")]
        public string? IconUrl { get; set; }

        [JsonProperty("logo_url")]
        public string? LogoUrl { get; set; }

        [JsonProperty("is_recommended")]
        public bool IsRecommended { get; set; } = true;

        [JsonProperty("is_required")]
        public bool IsRequired { get; set; }

        [JsonProperty("notes")]
        public string? Notes { get; set; }

        // Local detection status
        public bool IsInstalled { get; set; }
        public string? InstalledVersion { get; set; }
        public bool IsRunning { get; set; }
        public bool HasUpdate => !string.IsNullOrEmpty(LatestVersion) &&
                                 !string.IsNullOrEmpty(InstalledVersion) &&
                                 InstalledVersion != LatestVersion;

        public string CategoryDisplayName => Category switch
        {
            "gpu_driver" => "GPU Driver",
            "peripheral_software" => "Peripheral Software",
            "streaming_software" => "Streaming",
            "audio_software" => "Audio",
            "rgb_software" => "RGB Control",
            "monitoring_software" => "Monitoring",
            "game_launcher" => "Game Launcher",
            "utility" => "Utility",
            _ => Category
        };

        public string DownloadSizeDisplay => DownloadSizeMb.HasValue ? $"{DownloadSizeMb} MB" : "";
    }

    #endregion

    #region Device Catalog (Enhanced)

    /// <summary>
    /// Device categories
    /// </summary>
    public enum DeviceCategory
    {
        Mouse,
        Keyboard,
        Headset,
        Controller,
        Webcam,
        Microphone,
        Speaker,
        Monitor,
        CaptureCard,
        StreamDeck,
        VrHeadset,
        RacingWheel,
        FlightStick,
        Other
    }

    /// <summary>
    /// Represents a device in the catalog with full details
    /// </summary>
    public class CatalogDevice
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("vendor_id")]
        public string VendorId { get; set; } = string.Empty;

        [JsonProperty("product_id")]
        public string ProductId { get; set; } = string.Empty;

        [JsonProperty("brand")]
        public string Brand { get; set; } = string.Empty;

        [JsonProperty("brand_display_name")]
        public string BrandDisplayName { get; set; } = string.Empty;

        [JsonProperty("model_name")]
        public string ModelName { get; set; } = string.Empty;

        [JsonProperty("category")]
        public string Category { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string? Description { get; set; }

        [JsonProperty("image_url")]
        public string? ImageUrl { get; set; }

        [JsonProperty("product_page_url")]
        public string? ProductPageUrl { get; set; }

        [JsonProperty("software_name")]
        public string? SoftwareName { get; set; }

        [JsonProperty("software_download_url")]
        public string? SoftwareDownloadUrl { get; set; }

        [JsonProperty("firmware_check_url")]
        public string? FirmwareCheckUrl { get; set; }

        [JsonProperty("latest_firmware_version")]
        public string? LatestFirmwareVersion { get; set; }

        [JsonProperty("has_rgb")]
        public bool HasRgb { get; set; }

        [JsonProperty("is_wireless")]
        public bool IsWireless { get; set; }

        [JsonProperty("has_battery")]
        public bool HasBattery { get; set; }

        [JsonProperty("supports_onboard_memory")]
        public bool SupportsOnboardMemory { get; set; }

        [JsonProperty("release_year")]
        public int? ReleaseYear { get; set; }

        [JsonProperty("msrp_usd")]
        public decimal? MsrpUsd { get; set; }

        [JsonProperty("is_discontinued")]
        public bool IsDiscontinued { get; set; }

        // Local status
        public bool IsConnected { get; set; }
        public bool SoftwareInstalled { get; set; }
        public string? CurrentFirmware { get; set; }
        public bool HasFirmwareUpdate => !string.IsNullOrEmpty(LatestFirmwareVersion) &&
                                          !string.IsNullOrEmpty(CurrentFirmware) &&
                                          CurrentFirmware != LatestFirmwareVersion;

        public string FullName => $"{BrandDisplayName} {ModelName}";
        public string CategoryDisplayName => Category switch
        {
            "mouse" => "Mouse",
            "keyboard" => "Keyboard",
            "headset" => "Headset",
            "controller" => "Controller",
            "webcam" => "Webcam",
            "microphone" => "Microphone",
            "speaker" => "Speaker",
            "monitor" => "Monitor",
            "capture_card" => "Capture Card",
            "stream_deck" => "Stream Deck",
            "vr_headset" => "VR Headset",
            "racing_wheel" => "Racing Wheel",
            "flight_stick" => "Flight Stick",
            _ => "Other"
        };

        public string CategoryIcon => Category switch
        {
            "mouse" => "\uE962",      // Mouse icon
            "keyboard" => "\uE92E",   // Keyboard icon
            "headset" => "\uE95B",    // Headset icon
            "controller" => "\uE7FC", // Controller icon
            "webcam" => "\uE8B8",     // Camera icon
            "microphone" => "\uE720", // Microphone icon
            "speaker" => "\uE995",    // Speaker icon
            "monitor" => "\uE7F4",    // Monitor icon
            "capture_card" => "\uE8A9", // Video icon
            "stream_deck" => "\uE912", // Grid icon
            "vr_headset" => "\uEC94", // VR icon
            _ => "\uE964"             // Device icon
        };

        public bool NeedsSoftware => !string.IsNullOrEmpty(SoftwareName) && !SoftwareInstalled;
    }

    #endregion

    #region Catalog Update Results

    /// <summary>
    /// Detected device with software recommendation
    /// </summary>
    public class DetectedDeviceWithSoftware
    {
        public CatalogDevice Device { get; set; } = new();
        public CatalogSoftware? RecommendedSoftware { get; set; }
        public bool SoftwareInstalled { get; set; }
        public bool NeedsSoftware => RecommendedSoftware != null && !SoftwareInstalled;
    }

    /// <summary>
    /// Summary of user's detected hardware and software status
    /// </summary>
    public class HardwareSoftwareSummary
    {
        public List<DetectedDeviceWithSoftware> DetectedDevices { get; set; } = new();
        public List<CatalogSoftware> InstalledSoftware { get; set; } = new();
        public List<CatalogSoftware> MissingSoftware { get; set; } = new();
        public DriverVersion? CurrentGpuDriver { get; set; }
        public DriverVersion? LatestGpuDriver { get; set; }
        public string GpuVendor { get; set; } = string.Empty;

        public bool HasMissingSoftware => MissingSoftware.Count > 0;
        public bool HasGpuDriverUpdate => LatestGpuDriver != null && CurrentGpuDriver != null &&
                                           LatestGpuDriver.Version != CurrentGpuDriver.Version;
        public int TotalDevices => DetectedDevices.Count;
        public int DevicesNeedingSoftware => DetectedDevices.Count(d => d.NeedsSoftware);
    }

    #endregion
}
