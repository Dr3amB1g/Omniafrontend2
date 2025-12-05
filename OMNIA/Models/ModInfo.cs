using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace OMNIA.Models
{
    public enum ModManagerType
    {
        Vortex,
        ModOrganizer2,
        r2modman,
        SteamWorkshop,
        Thunderstore,
        CurseForge,
        NexusMods,
        Manual
    }

    public enum ModCategory
    {
        All,
        Gameplay,
        Graphics,
        UI,
        Audio,
        Fixes,
        Cheats,
        Utilities,
        Content,
        Overhaul
    }

    public class ModInfo : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ShortDescription { get; set; } = string.Empty;

        // Ratings and stats
        public double Rating { get; set; }
        public int RatingCount { get; set; }
        public long DownloadCount { get; set; }
        public string DownloadCountFormatted => FormatDownloads(DownloadCount);
        public string RatingFormatted => $"{Rating:F1}";

        // Category and tags
        public ModCategory Category { get; set; }
        public string CategoryName => Category.ToString();
        public string[] Tags { get; set; } = Array.Empty<string>();

        // Source information
        public ModManagerType Source { get; set; }
        public string SourceName => GetSourceName(Source);
        public string SourceUrl { get; set; } = string.Empty;
        public string DownloadUrl { get; set; } = string.Empty;

        // Game association
        public string GameId { get; set; } = string.Empty;
        public string GameName { get; set; } = string.Empty;

        // Installation status
        private bool _isInstalled;
        public bool IsInstalled
        {
            get => _isInstalled;
            set
            {
                if (_isInstalled != value)
                {
                    _isInstalled = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(InstallButtonText));
                    OnPropertyChanged(nameof(StatusText));
                }
            }
        }

        private bool _isEnabled = true;
        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                if (_isEnabled != value)
                {
                    _isEnabled = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(StatusText));
                    OnPropertyChanged(nameof(StatusColor));
                }
            }
        }

        public string InstallPath { get; set; } = string.Empty;
        public DateTime? InstalledDate { get; set; }
        public DateTime? LastUpdated { get; set; }
        public long FileSizeBytes { get; set; }
        public string FileSizeFormatted => FormatSize(FileSizeBytes);

        // UI helpers
        public string InstallButtonText => IsInstalled ? "Installed" : "Install";
        public string StatusText => !IsInstalled ? "Not Installed" : (IsEnabled ? "Enabled" : "Disabled");
        public string StatusColor => !IsInstalled ? "#6B7280" : (IsEnabled ? "#10B981" : "#F59E0B");

        // Icon/Image
        public string IconEmoji { get; set; } = "📦";
        public string IconColor { get; set; } = "#6366F1";
        public ImageSource? ThumbnailImage { get; set; }
        public string ThumbnailUrl { get; set; } = string.Empty;

        // Color value for XAML binding
        public Color IconColorValue
        {
            get
            {
                try
                {
                    return (Color)ColorConverter.ConvertFromString(IconColor);
                }
                catch
                {
                    return Colors.Purple;
                }
            }
        }

        // Mod compatibility/warnings
        public bool HasWarning { get; set; }
        public string WarningMessage { get; set; } = string.Empty;
        public bool IsOutdated { get; set; }
        public string LatestVersion { get; set; } = string.Empty;
        public bool HasUpdate => IsInstalled && !string.IsNullOrEmpty(LatestVersion) && LatestVersion != Version;

        // Dependencies
        public string[] Dependencies { get; set; } = Array.Empty<string>();
        public string[] Conflicts { get; set; } = Array.Empty<string>();

        private string FormatDownloads(long count)
        {
            if (count >= 1_000_000) return $"{count / 1_000_000.0:F1}M";
            if (count >= 1_000) return $"{count / 1_000.0:F1}K";
            return count.ToString();
        }

        private string FormatSize(long bytes)
        {
            if (bytes == 0) return "Unknown";
            string[] sizes = { "B", "KB", "MB", "GB" };
            int order = 0;
            double size = bytes;
            while (size >= 1024 && order < sizes.Length - 1)
            {
                order++;
                size /= 1024;
            }
            return $"{size:0.##} {sizes[order]}";
        }

        private string GetSourceName(ModManagerType source)
        {
            return source switch
            {
                ModManagerType.Vortex => "Vortex",
                ModManagerType.ModOrganizer2 => "Mod Organizer 2",
                ModManagerType.r2modman => "r2modman",
                ModManagerType.SteamWorkshop => "Steam Workshop",
                ModManagerType.Thunderstore => "Thunderstore",
                ModManagerType.CurseForge => "CurseForge",
                ModManagerType.NexusMods => "Nexus Mods",
                ModManagerType.Manual => "Manual",
                _ => "Unknown"
            };
        }
    }
}
