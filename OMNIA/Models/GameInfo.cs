using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace OMNIA.Models
{
    public enum GameLauncher
    {
        Steam,
        EpicGames,
        GOG,
        Xbox,
        Origin,
        Ubisoft,
        BattleNet,
        Rockstar,
        RiotClient,
        Paradox,
        AmazonGames,
        Itch,
        Humble,
        Other
    }

    public class GameInfo : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        public string Name { get; set; } = string.Empty;
        public string AppId { get; set; } = string.Empty;
        public string InstallPath { get; set; } = string.Empty;
        public string ExePath { get; set; } = string.Empty;
        public GameLauncher Launcher { get; set; }
        public string LauncherName => Launcher.ToString();

        // Cover art
        public string CoverImagePath { get; set; } = string.Empty;
        public ImageSource? CoverImage { get; set; }

        // Stats
        public long SizeBytes { get; set; }
        public string SizeFormatted => FormatSize(SizeBytes);
        public DateTime? LastPlayed { get; set; }

        private bool _isCurrentlyPlaying;
        public bool IsCurrentlyPlaying
        {
            get => _isCurrentlyPlaying;
            set
            {
                if (_isCurrentlyPlaying != value)
                {
                    _isCurrentlyPlaying = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(PlayStatusText));
                }
            }
        }

        public string PlayStatusText => IsCurrentlyPlaying ? "Currently Playing" : FormatLastPlayed(LastPlayed);
        public string LastPlayedText => FormatLastPlayed(LastPlayed);
        public int PlaytimeMinutes { get; set; }
        public string PlaytimeFormatted => FormatPlaytime(PlaytimeMinutes);

        // Launch
        public bool IsInstalled { get; set; }
        public string LaunchCommand { get; set; } = string.Empty;

        // Favorite
        private bool _isFavorite;
        public bool IsFavorite
        {
            get => _isFavorite;
            set
            {
                if (_isFavorite != value)
                {
                    _isFavorite = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(FavoriteIcon));
                }
            }
        }
        public string FavoriteIcon => IsFavorite ? "⭐" : "☆";

        // Categories/Tags
        private List<GameCategory> _categories = new List<GameCategory>();
        public List<GameCategory> Categories
        {
            get => _categories;
            set
            {
                _categories = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasCategories));
                OnPropertyChanged(nameof(CategoryDisplay));
            }
        }
        public bool HasCategories => _categories.Count > 0;
        public string CategoryDisplay => _categories.Count > 0
            ? string.Join(" ", _categories.Select(c => c.Icon))
            : "";

        // Workshop/Modding Support
        public bool HasWorkshopSupport { get; set; }

        // Update Tracking
        private bool _hasUpdate;
        public bool HasUpdate
        {
            get => _hasUpdate;
            set
            {
                if (_hasUpdate != value)
                {
                    _hasUpdate = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(UpdateIcon));
                }
            }
        }
        public string UpdateIcon => HasUpdate ? "🔄" : "";

        private string FormatSize(long bytes)
        {
            if (bytes == 0) return "Unknown";
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            int order = 0;
            double size = bytes;
            while (size >= 1024 && order < sizes.Length - 1)
            {
                order++;
                size /= 1024;
            }
            return $"{size:0.##} {sizes[order]}";
        }

        private string FormatLastPlayed(DateTime? date)
        {
            if (!date.HasValue) return "Never played";

            var span = DateTime.Now - date.Value;
            if (span.TotalSeconds < 10) return "Just now";
            if (span.TotalSeconds < 60) return $"{(int)span.TotalSeconds} seconds ago";
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} minute{((int)span.TotalMinutes == 1 ? "" : "s")} ago";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours} hour{((int)span.TotalHours == 1 ? "" : "s")} ago";
            if (span.TotalDays < 7) return $"{(int)span.TotalDays} day{((int)span.TotalDays == 1 ? "" : "s")} ago";
            if (span.TotalDays < 30) return $"{(int)(span.TotalDays / 7)} week{((int)(span.TotalDays / 7) == 1 ? "" : "s")} ago";
            return date.Value.ToString("MMM dd, yyyy");
        }

        private string FormatPlaytime(int minutes)
        {
            if (minutes == 0) return "0 hours";
            if (minutes < 60) return $"{minutes} min";
            var hours = minutes / 60;
            if (hours < 100) return $"{hours} hours";
            return $"{hours:N0} hours";
        }
    }
}
