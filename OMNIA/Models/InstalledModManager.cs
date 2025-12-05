using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace OMNIA.Models
{
    public class InstalledModManager : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public ModManagerType Type { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string InstallPath { get; set; } = string.Empty;
        public string ExecutablePath { get; set; } = string.Empty;
        public string IconEmoji { get; set; } = "📦";
        public string IconColor { get; set; } = "#6366F1";
        public string Description { get; set; } = string.Empty;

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
                    OnPropertyChanged(nameof(StatusText));
                }
            }
        }

        private bool _isRunning;
        public bool IsRunning
        {
            get => _isRunning;
            set
            {
                if (_isRunning != value)
                {
                    _isRunning = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(StatusText));
                }
            }
        }

        public string StatusText => IsRunning ? "Running" : (IsInstalled ? "Installed" : "Not Found");
        public string StatusColor => IsRunning ? "#10B981" : (IsInstalled ? "#6366F1" : "#6B7280");

        // Supported games for this mod manager
        public string[] SupportedGames { get; set; } = Array.Empty<string>();
        public int InstalledModCount { get; set; }

        // Configuration paths
        public string ModsDirectory { get; set; } = string.Empty;
        public string DownloadsDirectory { get; set; } = string.Empty;
        public string ProfilesDirectory { get; set; } = string.Empty;

        // Website/help links
        public string WebsiteUrl { get; set; } = string.Empty;
        public string DownloadUrl { get; set; } = string.Empty;
    }

    public class SteamWorkshopGame
    {
        public string AppId { get; set; } = string.Empty;
        public string GameName { get; set; } = string.Empty;
        public bool HasWorkshop { get; set; }
        public string WorkshopPath { get; set; } = string.Empty;
        public int SubscribedModCount { get; set; }
        public long TotalModSize { get; set; }
        public string TotalModSizeFormatted => FormatSize(TotalModSize);

        private string FormatSize(long bytes)
        {
            if (bytes == 0) return "0 B";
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
    }
}
