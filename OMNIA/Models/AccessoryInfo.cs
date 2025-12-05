using System;

namespace OMNIA.Models
{
    public enum AccessoryType
    {
        Mouse,
        Keyboard,
        Headset,
        Webcam,
        Microphone,
        Controller,
        Monitor,
        Speakers,
        StreamDeck,
        Other
    }

    public class AccessoryInfo
    {
        public string Name { get; set; } = string.Empty;
        public AccessoryType Type { get; set; }
        public string TypeName => Type.ToString();
        public string Manufacturer { get; set; } = string.Empty;
        public string DeviceId { get; set; } = string.Empty;
        public bool IsConnected { get; set; }
        public string ConnectionType { get; set; } = string.Empty; // USB, Bluetooth, Wireless, etc.
        public string Status => IsConnected ? "Connected" : "Disconnected";

        // Additional info
        public string Driver { get; set; } = string.Empty;
        public DateTime? LastConnected { get; set; }

        // VID/PID for device catalog lookup
        public string? VendorId { get; set; }
        public string? ProductId { get; set; }

        // Enhanced info from backend device catalog
        public string? ModelName { get; set; }
        public string? SoftwareName { get; set; }
        public string? SoftwareDownloadUrl { get; set; }
        public bool HasRgb { get; set; }
        public bool IsWireless { get; set; }
        public bool HasBattery { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsEnrichedFromCatalog { get; set; }

        // Brand info (from BrandAssetService)
        public string? BrandKey { get; set; }
        public string? BrandLogoUri { get; set; }

        // Icon based on type
        public string Icon => Type switch
        {
            AccessoryType.Mouse => "🖱️",
            AccessoryType.Keyboard => "⌨️",
            AccessoryType.Headset => "🎧",
            AccessoryType.Webcam => "📷",
            AccessoryType.Microphone => "🎤",
            AccessoryType.Controller => "🎮",
            AccessoryType.Monitor => "🖥️",
            AccessoryType.Speakers => "🔊",
            AccessoryType.StreamDeck => "🎛️",
            _ => "🔌"
        };

        /// <summary>
        /// Gets display text for companion software
        /// </summary>
        public string? SoftwareDisplay => !string.IsNullOrEmpty(SoftwareName)
            ? $"Configure with {SoftwareName}"
            : null;
    }
}
