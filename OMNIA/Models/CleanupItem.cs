using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace OMNIA.Models
{
    public enum CleanupCategory
    {
        DesktopShortcuts,
        TempFiles,
        RecycleBin,
        Downloads,
        Cache,
        OldLogs
    }

    public enum DesktopItemType
    {
        Folder,
        Shortcut,
        Executable,
        Document,
        Image,
        Video,
        Audio,
        Archive,
        System,
        Browser,
        Unknown
    }

    public class CleanupItem
    {
        public string Name { get; set; } = string.Empty;
        public CleanupCategory Category { get; set; }
        public string Path { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public string SizeFormatted => FormatBytes(SizeBytes);
        public DateTime LastModified { get; set; }
        public bool IsSelected { get; set; } = true;
        public string Icon => Category switch
        {
            CleanupCategory.DesktopShortcuts => "🔗",
            CleanupCategory.TempFiles => "📄",
            CleanupCategory.RecycleBin => "🗑️",
            CleanupCategory.Downloads => "📥",
            CleanupCategory.Cache => "💾",
            CleanupCategory.OldLogs => "📋",
            _ => "📁"
        };

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public class StartupProgram : INotifyPropertyChanged
    {
        private bool _isEnabled;

        public string Name { get; set; } = string.Empty;
        public string Publisher { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string StartupType { get; set; } = string.Empty; // Registry, Startup Folder, Task Scheduler, Service
        public long FileSizeBytes { get; set; }
        public bool IsOmnia { get; set; } = false; // Special flag for OMNIA itself
        public string CommandLine { get; set; } = string.Empty;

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
                }
            }
        }

        // Method to update state without triggering toggle
        public void SetEnabledState(bool enabled)
        {
            _isEnabled = enabled;
            OnPropertyChanged(nameof(IsEnabled));
            OnPropertyChanged(nameof(StatusText));
        }

        public string ImpactLevel { get; set; } = "Not measured"; // Low, Medium, High

        public string StatusText => IsEnabled ? "Enabled" : "Disabled";

        public string Location => StartupType switch
        {
            "Registry" => "Registry",
            "Startup Folder" => "Startup",
            "Task Scheduler" => "Task",
            "Service" => "Service",
            _ => "Unknown"
        };

        public string ImpactColor => ImpactLevel switch
        {
            "Low" => "#4CAF50",      // Green
            "Medium" => "#FF9800",   // Orange
            "High" => "#F44336",     // Red
            _ => "#9E9E9E"           // Gray for unknown
        };

        public string Icon => IsOmnia ? "🎮" : "⚙️";

        // Command properties (set by ViewModel)
        public System.Windows.Input.ICommand? ToggleCommand { get; set; }
        public System.Windows.Input.ICommand? OpenLocationCommand { get; set; }
        public System.Windows.Input.ICommand? PropertiesCommand { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class DesktopItem : INotifyPropertyChanged
    {
        private bool _isSelected;

        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public DesktopItemType Type { get; set; }
        public long SizeBytes { get; set; }
        public DateTime LastModified { get; set; }
        public bool IsFolder { get; set; }
        public bool IsShortcut { get; set; }
        public string? TargetPath { get; set; }
        public bool IsDuplicate { get; set; }
        public string? DuplicateHash { get; set; }

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        public string SizeFormatted => FormatBytes(SizeBytes);

        public string TypeDescription => Type switch
        {
            DesktopItemType.Folder => "Folder",
            DesktopItemType.Shortcut => "Shortcut",
            DesktopItemType.Executable => "Application",
            DesktopItemType.Document => "Document",
            DesktopItemType.Image => "Image",
            DesktopItemType.Video => "Video",
            DesktopItemType.Audio => "Audio",
            DesktopItemType.Archive => "Archive",
            DesktopItemType.System => "System Item",
            DesktopItemType.Browser => "Browser",
            _ => "File"
        };

        public string Icon => Type switch
        {
            DesktopItemType.Folder => "📁",
            DesktopItemType.Shortcut => "🔗",
            DesktopItemType.Executable => "⚙️",
            DesktopItemType.Document => "📄",
            DesktopItemType.Image => "🖼️",
            DesktopItemType.Video => "🎬",
            DesktopItemType.Audio => "🎵",
            DesktopItemType.Archive => "📦",
            DesktopItemType.System => "⚡",
            DesktopItemType.Browser => "🌐",
            _ => "📋"
        };

        public string Category => Type switch
        {
            DesktopItemType.Folder => "Folder",
            DesktopItemType.Shortcut => "Shortcut",
            DesktopItemType.Executable => "Executable",
            DesktopItemType.Document => "Document",
            DesktopItemType.Image => "Image",
            DesktopItemType.Video => "Image",
            DesktopItemType.Audio => "Other",
            DesktopItemType.Archive => "Other",
            DesktopItemType.System => "Other",
            DesktopItemType.Browser => "Other",
            _ => "Other"
        };

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes == 0) return "0 B";
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public class StorageCategory
    {
        public string Name { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public double Percentage { get; set; }
        public double RemainingPercentage => Math.Max(0, 100 - Percentage);
        public string SizeFormatted => FormatBytes(SizeBytes);
        public string Color { get; set; } = "#4A90E2";

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public class PCStorageInfo : INotifyPropertyChanged
    {
        private bool _isExpanded = false;
        private bool _isAnalyzing = false;
        private double _scanProgress = 0;
        private string _scanStatusText = string.Empty;

        public string DriveLetter { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string DriveName => string.IsNullOrWhiteSpace(Label) ? DriveLetter : $"{Label} ({DriveLetter})";
        public long TotalSpace { get; set; }
        public long FreeSpace { get; set; }
        public long UsedSpace => TotalSpace - FreeSpace;
        public double UsedPercentage => TotalSpace > 0 ? (double)UsedSpace / TotalSpace * 100 : 0;
        public double FreePercentage => TotalSpace > 0 ? (double)FreeSpace / TotalSpace * 100 : 0;
        public string TotalSpaceFormatted => FormatBytes(TotalSpace);
        public string FreeSpaceFormatted => FormatBytes(FreeSpace);
        public string UsedSpaceFormatted => FormatBytes(UsedSpace);

        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded != value)
                {
                    _isExpanded = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsAnalyzing
        {
            get => _isAnalyzing;
            set
            {
                if (_isAnalyzing != value)
                {
                    _isAnalyzing = value;
                    OnPropertyChanged();
                }
            }
        }

        public double ScanProgress
        {
            get => _scanProgress;
            set
            {
                if (Math.Abs(_scanProgress - value) > 0.01)
                {
                    _scanProgress = value;
                    OnPropertyChanged();
                }
            }
        }

        public string ScanStatusText
        {
            get => _scanStatusText;
            set
            {
                if (_scanStatusText != value)
                {
                    _scanStatusText = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _scanEstimatedTime = string.Empty;
        public string ScanEstimatedTime
        {
            get => _scanEstimatedTime;
            set
            {
                if (_scanEstimatedTime != value)
                {
                    _scanEstimatedTime = value;
                    OnPropertyChanged();
                }
            }
        }

        public ObservableCollection<StorageCategory> Categories { get; set; } = new ObservableCollection<StorageCategory>();
        public DeepAnalysisResult? DeepAnalysis { get; set; }

        public bool HasCategories => Categories != null && Categories.Count > 0;
        public bool HasDeepAnalysis => DeepAnalysis != null;

        public event PropertyChangedEventHandler? PropertyChanged;

        public void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    // Deep Analysis Models
    public class DeepAnalysisResult
    {
        public long TotalFilesScanned { get; set; }
        public long TotalDirectoriesScanned { get; set; }
        public DateTime ScanCompletedAt { get; set; }
        public TimeSpan ScanDuration { get; set; }

        // Formatted properties for display
        public string TotalFilesScannedFormatted => TotalFilesScanned.ToString("N0");
        public string TotalDirectoriesScannedFormatted => TotalDirectoriesScanned.ToString("N0");
        public string ScanDurationFormatted
        {
            get
            {
                if (ScanDuration.TotalHours >= 1)
                    return $"{ScanDuration.Hours}h {ScanDuration.Minutes}m {ScanDuration.Seconds}s";
                else if (ScanDuration.TotalMinutes >= 1)
                    return $"{ScanDuration.Minutes}m {ScanDuration.Seconds}s";
                else
                    return $"{ScanDuration.Seconds}s";
            }
        }

        // Category breakdown with detailed file counts
        public List<CategoryDetail> CategoryDetails { get; set; } = new List<CategoryDetail>();

        // Large files (>100MB)
        public List<LargeFileInfo> LargeFiles { get; set; } = new List<LargeFileInfo>();

        // Old/unused files (not accessed in 6+ months)
        public List<OldFileInfo> OldFiles { get; set; } = new List<OldFileInfo>();

        // Duplicate files
        public List<DuplicateGroup> DuplicateGroups { get; set; } = new List<DuplicateGroup>();

        // Top largest folders
        public List<FolderSizeInfo> LargestFolders { get; set; } = new List<FolderSizeInfo>();

        // Summary statistics
        public long TotalLargeFilesSize { get; set; }
        public long TotalOldFilesSize { get; set; }
        public long TotalDuplicatesSize { get; set; }
        public long PotentialSpaceSavings => TotalOldFilesSize + TotalDuplicatesSize;

        public string TotalLargeFilesSizeFormatted => FormatBytes(TotalLargeFilesSize);
        public string TotalOldFilesSizeFormatted => FormatBytes(TotalOldFilesSize);
        public string TotalDuplicatesSizeFormatted => FormatBytes(TotalDuplicatesSize);
        public string PotentialSpaceSavingsFormatted => FormatBytes(PotentialSpaceSavings);

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public class CategoryDetail
    {
        public string Name { get; set; } = string.Empty;
        public long FileCount { get; set; }
        public long TotalSizeBytes { get; set; }
        public double Percentage { get; set; }
        public string Icon { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public List<string> TopExtensions { get; set; } = new List<string>();
        public List<string> TopLocations { get; set; } = new List<string>();

        public string TotalSizeFormatted => FormatBytes(TotalSizeBytes);
        public string FileCountFormatted => FileCount.ToString("N0");

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public class LargeFileInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public string Extension { get; set; } = string.Empty;
        public DateTime LastModified { get; set; }
        public DateTime LastAccessed { get; set; }

        public string SizeFormatted => FormatBytes(SizeBytes);
        public string Directory => System.IO.Path.GetDirectoryName(Path) ?? "";

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public class OldFileInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public DateTime LastAccessed { get; set; }
        public int DaysSinceAccessed { get; set; }

        public string SizeFormatted => FormatBytes(SizeBytes);
        public string LastAccessedFormatted => $"{DaysSinceAccessed} days ago";

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public class DuplicateGroup
    {
        public string Hash { get; set; } = string.Empty;
        public List<DuplicateFileInfo> Files { get; set; } = new List<DuplicateFileInfo>();
        public long FileSize { get; set; }
        public long TotalWastedSpace => (Files.Count - 1) * FileSize;

        public string FileSizeFormatted => FormatBytes(FileSize);
        public string TotalWastedSpaceFormatted => FormatBytes(TotalWastedSpace);
        public int DuplicateCount => Files.Count - 1;

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }

    public class DuplicateFileInfo
    {
        public string Path { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public DateTime LastModified { get; set; }
    }

    public class FolderSizeInfo
    {
        public string Path { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public long FileCount { get; set; }

        public string SizeFormatted => FormatBytes(SizeBytes);
        public string FileCountFormatted => FileCount.ToString("N0");

        private static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }
}
