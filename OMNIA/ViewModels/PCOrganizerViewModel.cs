using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using OMNIA.Models;
using OMNIA.Services;
using OMNIA.Utils;

namespace OMNIA.ViewModels
{
    public class PCOrganizerViewModel : ViewModelBase
    {
        private readonly PCOrganizerService _organizerService;
        private readonly System.Windows.Threading.Dispatcher _dispatcher;

        public ObservableCollection<CleanupItem> CleanupItems { get; } = new ObservableCollection<CleanupItem>();
        public ObservableCollection<StartupProgram> StartupPrograms { get; } = new ObservableCollection<StartupProgram>();
        public ObservableCollection<PCStorageInfo> Drives { get; } = new ObservableCollection<PCStorageInfo>();

        private bool _isScanning;
        public bool IsScanning
        {
            get => _isScanning;
            set
            {
                _isScanning = value;
                OnPropertyChanged();
            }
        }

        private string _statusText = string.Empty;
        public string StatusText
        {
            get => _statusText;
            set
            {
                _statusText = value;
                OnPropertyChanged();
            }
        }

        private bool _isStartupManagerExpanded;
        public bool IsStartupManagerExpanded
        {
            get => _isStartupManagerExpanded;
            set
            {
                _isStartupManagerExpanded = value;
                OnPropertyChanged();
                StartupManagerExpandedChanged?.Invoke(this, value);
            }
        }

        public event EventHandler<bool>? StartupManagerExpandedChanged;

        private long _totalCleanupSize;
        public long TotalCleanupSize
        {
            get => _totalCleanupSize;
            set
            {
                _totalCleanupSize = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TotalCleanupSizeFormatted));
            }
        }

        public string TotalCleanupSizeFormatted => FormatBytes(TotalCleanupSize);

        private int _selectedItemsCount;
        public int SelectedItemsCount
        {
            get => _selectedItemsCount;
            set
            {
                _selectedItemsCount = value;
                OnPropertyChanged();
            }
        }

        private bool _isCleanupItemsExpanded = false;
        public bool IsCleanupItemsExpanded
        {
            get => _isCleanupItemsExpanded;
            set
            {
                _isCleanupItemsExpanded = value;
                OnPropertyChanged();
            }
        }

        private bool _isStartupProgramsExpanded = false;
        public bool IsStartupProgramsExpanded
        {
            get => _isStartupProgramsExpanded;
            set
            {
                _isStartupProgramsExpanded = value;
                OnPropertyChanged();
            }
        }

        private bool _isDesktopItemsExpanded = false;
        public bool IsDesktopItemsExpanded
        {
            get => _isDesktopItemsExpanded;
            set
            {
                _isDesktopItemsExpanded = value;
                OnPropertyChanged();
            }
        }

        // Expand states for each category
        private bool _isFoldersExpanded = false;
        public bool IsFoldersExpanded
        {
            get => _isFoldersExpanded;
            set
            {
                _isFoldersExpanded = value;
                OnPropertyChanged();
            }
        }

        private bool _isDocumentsExpanded = false;
        public bool IsDocumentsExpanded
        {
            get => _isDocumentsExpanded;
            set
            {
                _isDocumentsExpanded = value;
                OnPropertyChanged();
            }
        }

        private bool _isImagesExpanded = false;
        public bool IsImagesExpanded
        {
            get => _isImagesExpanded;
            set
            {
                _isImagesExpanded = value;
                OnPropertyChanged();
            }
        }

        private bool _isShortcutsExpanded = false;
        public bool IsShortcutsExpanded
        {
            get => _isShortcutsExpanded;
            set
            {
                _isShortcutsExpanded = value;
                OnPropertyChanged();
            }
        }

        private bool _isExecutablesExpanded = false;
        public bool IsExecutablesExpanded
        {
            get => _isExecutablesExpanded;
            set
            {
                _isExecutablesExpanded = value;
                OnPropertyChanged();
            }
        }

        private bool _isOtherItemsExpanded = false;
        public bool IsOtherItemsExpanded
        {
            get => _isOtherItemsExpanded;
            set
            {
                _isOtherItemsExpanded = value;
                OnPropertyChanged();
            }
        }

        private bool _isCategorizedListExpanded = false;
        public bool IsCategorizedListExpanded
        {
            get => _isCategorizedListExpanded;
            set
            {
                _isCategorizedListExpanded = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<DesktopItem> DesktopItems { get; } = new ObservableCollection<DesktopItem>();

        // Grouped collections by category - now as live collections that update automatically
        public ObservableCollection<DesktopItem> Folders { get; } = new ObservableCollection<DesktopItem>();
        public ObservableCollection<DesktopItem> Documents { get; } = new ObservableCollection<DesktopItem>();
        public ObservableCollection<DesktopItem> Images { get; } = new ObservableCollection<DesktopItem>();
        public ObservableCollection<DesktopItem> Shortcuts { get; } = new ObservableCollection<DesktopItem>();
        public ObservableCollection<DesktopItem> Executables { get; } = new ObservableCollection<DesktopItem>();
        public ObservableCollection<DesktopItem> OtherItems { get; } = new ObservableCollection<DesktopItem>();

        // Category statistics - now calculated from the actual collections
        public int FoldersCount => Folders?.Count ?? 0;
        public int DocumentsCount => Documents?.Count ?? 0;
        public int ImagesCount => Images?.Count ?? 0;
        public int ShortcutsCount => Shortcuts?.Count ?? 0;
        public int ExecutablesCount => Executables?.Count ?? 0;
        public int OtherItemsCount => OtherItems?.Count ?? 0;

        public long FoldersSize => Folders?.Sum(i => i.SizeBytes) ?? 0;
        public long DocumentsSize => Documents?.Sum(i => i.SizeBytes) ?? 0;
        public long ImagesSize => Images?.Sum(i => i.SizeBytes) ?? 0;
        public long ShortcutsSize => Shortcuts?.Sum(i => i.SizeBytes) ?? 0;
        public long ExecutablesSize => Executables?.Sum(i => i.SizeBytes) ?? 0;
        public long OtherItemsSize => OtherItems?.Sum(i => i.SizeBytes) ?? 0;

        public string FoldersSizeFormatted => FormatBytes(FoldersSize);
        public string DocumentsSizeFormatted => FormatBytes(DocumentsSize);
        public string ImagesSizeFormatted => FormatBytes(ImagesSize);
        public string ShortcutsSizeFormatted => FormatBytes(ShortcutsSize);
        public string ExecutablesSizeFormatted => FormatBytes(ExecutablesSize);
        public string OtherItemsSizeFormatted => FormatBytes(OtherItemsSize);

        // Category percentages for visual chart - based on COUNT not SIZE to match macOS style
        public double FoldersPercentage => TotalDesktopItems > 0 ? (FoldersCount * 100.0 / TotalDesktopItems) : 0;
        public double DocumentsPercentage => TotalDesktopItems > 0 ? (DocumentsCount * 100.0 / TotalDesktopItems) : 0;
        public double ImagesPercentage => TotalDesktopItems > 0 ? (ImagesCount * 100.0 / TotalDesktopItems) : 0;
        public double ShortcutsPercentage => TotalDesktopItems > 0 ? (ShortcutsCount * 100.0 / TotalDesktopItems) : 0;
        public double ExecutablesPercentage => TotalDesktopItems > 0 ? (ExecutablesCount * 100.0 / TotalDesktopItems) : 0;
        public double OtherItemsPercentage => TotalDesktopItems > 0 ? (OtherItemsCount * 100.0 / TotalDesktopItems) : 0;

        private long _totalDesktopSize;
        public long TotalDesktopSize
        {
            get => _totalDesktopSize;
            set
            {
                _totalDesktopSize = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TotalDesktopSizeFormatted));
                RefreshCategoryStats();
            }
        }

        public string TotalDesktopSizeFormatted => FormatBytes(TotalDesktopSize);

        private int _totalDesktopItems;
        public int TotalDesktopItems
        {
            get => _totalDesktopItems;
            set
            {
                _totalDesktopItems = value;
                OnPropertyChanged();
            }
        }

        public ICommand ScanCommand { get; }
        public ICommand CleanupCommand { get; }
        public ICommand RefreshStorageCommand { get; }
        public ICommand AnalyzeDriveCommand { get; }
        public ICommand DeepAnalyzeDriveCommand { get; }
        public ICommand ToggleDriveDetailsCommand { get; }
        public ICommand ToggleCleanupItemsCommand { get; }
        public ICommand ToggleStartupProgramsCommand { get; }
        public ICommand ToggleDesktopItemsCommand { get; }
        public ICommand DeleteItemCommand { get; }
        public ICommand PreviewItemCommand { get; }
        public ICommand ToggleStartupProgramCommand { get; }
        public ICommand SelectAllFoldersCommand { get; }
        public ICommand SelectAllDocumentsCommand { get; }
        public ICommand SelectAllImagesCommand { get; }
        public ICommand SelectAllShortcutsCommand { get; }
        public ICommand SelectAllExecutablesCommand { get; }
        public ICommand SelectAllOtherCommand { get; }
        public ICommand DeleteSelectedCommand { get; }
        public ICommand ToggleFoldersCommand { get; }
        public ICommand ToggleDocumentsCommand { get; }
        public ICommand ToggleImagesCommand { get; }
        public ICommand ToggleShortcutsCommand { get; }
        public ICommand ToggleExecutablesCommand { get; }
        public ICommand ToggleOtherItemsCommand { get; }
        public ICommand ToggleCategorizedListCommand { get; }
        public ICommand ScanDesktopCommand { get; }
        public ICommand RefreshStartupCommand { get; }
        public ICommand AddStartupCommand { get; }
        public ICommand RemoveStartupCommand { get; }
        public ICommand OpenTaskManagerCommand { get; }
        public ICommand ToggleStartupManagerCommand { get; }

        // Deep Analysis Delete Commands
        public ICommand DeleteLargeFileCommand { get; }
        public ICommand DeleteOldFileCommand { get; }
        public ICommand DeleteDuplicateGroupCommand { get; }
        public ICommand DeleteLargeFolderCommand { get; }
        public ICommand OpenFileLocationCommand { get; }

        // Deep Analysis Section Expansion States
        private bool _isLargeFilesExpanded = true;
        public bool IsLargeFilesExpanded
        {
            get => _isLargeFilesExpanded;
            set { _isLargeFilesExpanded = value; OnPropertyChanged(); }
        }

        private bool _isLargeFoldersExpanded = true;
        public bool IsLargeFoldersExpanded
        {
            get => _isLargeFoldersExpanded;
            set { _isLargeFoldersExpanded = value; OnPropertyChanged(); }
        }

        private bool _isDuplicatesExpanded = true;
        public bool IsDuplicatesExpanded
        {
            get => _isDuplicatesExpanded;
            set { _isDuplicatesExpanded = value; OnPropertyChanged(); }
        }

        private bool _isOldFilesExpanded = true;
        public bool IsOldFilesExpanded
        {
            get => _isOldFilesExpanded;
            set { _isOldFilesExpanded = value; OnPropertyChanged(); }
        }

        // ═══════════════════════════════════════════════════════════════════════
        // DASHBOARD PROPERTIES (NEW UI)
        // ═══════════════════════════════════════════════════════════════════════

        private int _selectedTabIndex = 0;
        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set { _selectedTabIndex = value; OnPropertyChanged(); }
        }

        // Primary Drive Summary for Dashboard
        public double PrimaryDriveUsedPercentage => Drives.FirstOrDefault()?.UsedPercentage ?? 0;
        public string PrimaryDriveSummary => Drives.FirstOrDefault() is { } d
            ? $"{d.UsedSpaceFormatted} of {d.TotalSpaceFormatted} used on {d.DriveLetter}"
            : "No drives detected";

        // Startup Summary for Dashboard
        public int EnabledStartupCount => StartupPrograms.Count(p => p.IsEnabled);
        public int HighImpactStartupCount => StartupPrograms.Count(p => p.IsEnabled && p.ImpactLevel == "High");

        // Health Score Calculation
        public int HealthScore
        {
            get
            {
                int score = 100;

                // Deduct for high drive usage
                var primaryDrive = Drives.FirstOrDefault();
                if (primaryDrive != null)
                {
                    if (primaryDrive.UsedPercentage > 90) score -= 30;
                    else if (primaryDrive.UsedPercentage > 80) score -= 20;
                    else if (primaryDrive.UsedPercentage > 70) score -= 10;
                }

                // Deduct for high impact startups
                score -= Math.Min(HighImpactStartupCount * 5, 20);

                // Deduct for many desktop items
                if (TotalDesktopItems > 50) score -= 10;
                else if (TotalDesktopItems > 30) score -= 5;

                // Deduct for large files/duplicates found
                var totalLargeFiles = Drives.Sum(d => d.DeepAnalysis?.LargeFiles.Count ?? 0);
                var totalDuplicates = Drives.Sum(d => d.DeepAnalysis?.DuplicateGroups.Count ?? 0);
                score -= Math.Min(totalLargeFiles, 10);
                score -= Math.Min(totalDuplicates * 2, 10);

                return Math.Max(0, Math.Min(100, score));
            }
        }

        public string HealthStatus
        {
            get
            {
                var score = HealthScore;
                if (score >= 90) return "Excellent - Your PC is well optimized";
                if (score >= 70) return "Good - Minor improvements possible";
                if (score >= 50) return "Fair - Some cleanup recommended";
                return "Needs Attention - Optimization recommended";
            }
        }

        public System.Windows.Media.Brush HealthScoreColor
        {
            get
            {
                var score = HealthScore;
                if (score >= 90) return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 175, 80));   // Green
                if (score >= 70) return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(139, 195, 74)); // Light Green
                if (score >= 50) return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 152, 0));  // Orange
                return new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(244, 67, 54)); // Red
            }
        }

        // Health ring offset for progress display (100 - score)
        public double HealthScoreOffset => 100 - HealthScore;

        // Recommendations
        public int RecommendationCount
        {
            get
            {
                int count = 0;
                if (HasLargeFilesRecommendation) count++;
                if (HasDuplicatesRecommendation) count++;
                if (HasHighImpactStartupRecommendation) count++;
                return count;
            }
        }

        public bool HasLargeFilesRecommendation => Drives.Any(d => d.DeepAnalysis?.LargeFiles.Count > 0);
        public bool HasDuplicatesRecommendation => Drives.Any(d => d.DeepAnalysis?.DuplicateGroups.Count > 0);
        public bool HasHighImpactStartupRecommendation => HighImpactStartupCount > 0;
        public bool HasNoRecommendations => RecommendationCount == 0;

        public int LargeFilesCount => Drives.Sum(d => d.DeepAnalysis?.LargeFiles.Count ?? 0);
        public string LargeFilesTotalSize => FormatBytes(Drives.Sum(d => d.DeepAnalysis?.TotalLargeFilesSize ?? 0));

        public int DuplicateGroupsCount => Drives.Sum(d => d.DeepAnalysis?.DuplicateGroups.Count ?? 0);
        public string DuplicatesTotalSize => FormatBytes(Drives.Sum(d => d.DeepAnalysis?.TotalDuplicatesSize ?? 0));

        // Tab Navigation Commands
        public ICommand GoToStorageTabCommand { get; }
        public ICommand GoToStartupTabCommand { get; }
        public ICommand GoToDesktopTabCommand { get; }
        public ICommand AnalyzeDrivesCommand { get; }

        public PCOrganizerViewModel()
        {
            _organizerService = new PCOrganizerService();
            _dispatcher = Application.Current.Dispatcher;

            ScanCommand = new RelayCommand(async _ => await ScanForCleanup());
            CleanupCommand = new RelayCommand(async _ => await PerformCleanup(), _ => SelectedItemsCount > 0);
            RefreshStorageCommand = new RelayCommand(_ => LoadStorageInfo());
            AnalyzeDriveCommand = new RelayCommand(async param => await AnalyzeDrive(param as PCStorageInfo));
            DeepAnalyzeDriveCommand = new RelayCommand(async param => await DeepAnalyzeDrive(param as PCStorageInfo));
            ToggleDriveDetailsCommand = new RelayCommand(param => ToggleDriveDetails(param as PCStorageInfo));
            ToggleCleanupItemsCommand = new RelayCommand(_ => IsCleanupItemsExpanded = !IsCleanupItemsExpanded);
            ToggleStartupProgramsCommand = new RelayCommand(_ => IsStartupProgramsExpanded = !IsStartupProgramsExpanded);
            ToggleDesktopItemsCommand = new RelayCommand(_ => IsDesktopItemsExpanded = !IsDesktopItemsExpanded);
            DeleteItemCommand = new RelayCommand(async param => await DeleteDesktopItem(param as DesktopItem));
            PreviewItemCommand = new RelayCommand(param => PreviewFolder(param as DesktopItem));
            ToggleStartupProgramCommand = new RelayCommand(param => ToggleStartupProgram(param as StartupProgram));
            SelectAllFoldersCommand = new RelayCommand(_ => SelectAllInCategory("Folder"));
            SelectAllDocumentsCommand = new RelayCommand(_ => SelectAllInCategory("Document"));
            SelectAllImagesCommand = new RelayCommand(_ => SelectAllInCategory("Image"));
            SelectAllShortcutsCommand = new RelayCommand(_ => SelectAllInCategory("Shortcut"));
            SelectAllExecutablesCommand = new RelayCommand(_ => SelectAllInCategory("Executable"));
            SelectAllOtherCommand = new RelayCommand(_ => SelectAllInCategory("Other"));
            DeleteSelectedCommand = new RelayCommand(async _ => await DeleteSelectedItems());
            ToggleFoldersCommand = new RelayCommand(_ => IsFoldersExpanded = !IsFoldersExpanded);
            ToggleDocumentsCommand = new RelayCommand(_ => IsDocumentsExpanded = !IsDocumentsExpanded);
            ToggleImagesCommand = new RelayCommand(_ => IsImagesExpanded = !IsImagesExpanded);
            ToggleShortcutsCommand = new RelayCommand(_ => IsShortcutsExpanded = !IsShortcutsExpanded);
            ToggleExecutablesCommand = new RelayCommand(_ => IsExecutablesExpanded = !IsExecutablesExpanded);
            ToggleOtherItemsCommand = new RelayCommand(_ => IsOtherItemsExpanded = !IsOtherItemsExpanded);
            ToggleCategorizedListCommand = new RelayCommand(_ => IsCategorizedListExpanded = !IsCategorizedListExpanded);
            ScanDesktopCommand = new RelayCommand(async _ => await ScanForDesktop());
            RefreshStartupCommand = new RelayCommand(async _ => await RefreshStartupPrograms());
            AddStartupCommand = new RelayCommand(async _ => await AddStartupProgram());
            RemoveStartupCommand = new RelayCommand(async param => await RemoveStartupProgram(param as StartupProgram));
            OpenTaskManagerCommand = new RelayCommand(_ => OpenTaskManager());
            ToggleStartupManagerCommand = new RelayCommand(_ => ToggleStartupManager());

            // Deep Analysis Delete Commands
            DeleteLargeFileCommand = new RelayCommand(async param => await DeleteLargeFile(param));
            DeleteOldFileCommand = new RelayCommand(async param => await DeleteOldFile(param));
            DeleteDuplicateGroupCommand = new RelayCommand(async param => await DeleteDuplicateGroup(param));
            DeleteLargeFolderCommand = new RelayCommand(async param => await DeleteLargeFolder(param));
            OpenFileLocationCommand = new RelayCommand(param => OpenFileLocation(param as string));

            // Tab Navigation Commands
            GoToStorageTabCommand = new RelayCommand(_ => SelectedTabIndex = 1);
            GoToStartupTabCommand = new RelayCommand(_ => SelectedTabIndex = 3);
            GoToDesktopTabCommand = new RelayCommand(_ => SelectedTabIndex = 2);
            AnalyzeDrivesCommand = new RelayCommand(_ => AnalyzeAllDrives());

            StatusText = "Ready to optimize your PC";

            // Auto-load on initialization
            Task.Run(async () =>
            {
                await Task.Delay(500);
                _dispatcher.Invoke(() =>
                {
                    LoadStorageInfo();
                    _ = ScanForCleanup();
                });
            });
        }

        private async Task ScanForCleanup()
        {
            IsScanning = true;
            StatusText = "Scanning for items to clean up...";

            await Task.Run(() =>
            {
                var items = _organizerService.ScanForCleanup();
                var startupPrograms = _organizerService.GetStartupPrograms();

                _dispatcher.Invoke(() =>
                {
                    CleanupItems.Clear();
                    foreach (var item in items)
                    {
                        CleanupItems.Add(item);
                    }

                    StartupPrograms.Clear();
                    foreach (var program in startupPrograms)
                    {
                        StartupPrograms.Add(program);
                    }

                    StatusText = $"Found {CleanupItems.Count} items to clean";
                    IsScanning = false;
                });
            });
        }

        private async Task PerformCleanup()
        {
            var selectedItems = CleanupItems.Where(i => i.IsSelected).ToList();
            if (selectedItems.Count == 0)
            {
                MessageBox.Show("Please select items to clean up.", "No Items Selected", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to delete {selectedItems.Count} items?\n\nThis action cannot be undone.",
                "Confirm Cleanup",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            StatusText = "Cleaning up selected items...";

            await Task.Run(() =>
            {
                var success = _organizerService.DeleteCleanupItems(selectedItems);

                _dispatcher.Invoke(() =>
                {
                    if (success)
                    {
                        // Remove deleted items from the collection
                        foreach (var item in selectedItems)
                        {
                            CleanupItems.Remove(item);
                        }

                        CalculateTotals();
                        StatusText = $"Successfully cleaned up {selectedItems.Count} items";
                        MessageBox.Show($"Successfully cleaned up {selectedItems.Count} items!", "Cleanup Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        StatusText = "Some items could not be deleted";
                        MessageBox.Show("Some items could not be deleted. They may be in use.", "Cleanup Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }

                    LoadStorageInfo();
                });
            });
        }

        private void LoadStorageInfo()
        {
            Task.Run(() =>
            {
                var drives = _organizerService.GetStorageInfo();

                _dispatcher.Invoke(() =>
                {
                    Drives.Clear();
                    foreach (var drive in drives)
                    {
                        Drives.Add(drive);
                    }
                });
            });
        }

        private void CalculateTotals()
        {
            TotalCleanupSize = CleanupItems.Sum(i => i.SizeBytes);
            SelectedItemsCount = CleanupItems.Count(i => i.IsSelected);
            TotalDesktopSize = DesktopItems.Sum(i => i.SizeBytes);
        }

        private async Task AnalyzeDrive(PCStorageInfo? driveInfo)
        {
            if (driveInfo == null)
                return;

            // If already analyzed (has categories), just toggle the view
            if (driveInfo.Categories.Count > 0)
            {
                driveInfo.IsExpanded = !driveInfo.IsExpanded;
                return;
            }

            // If not analyzed yet, expand and start scanning
            if (!driveInfo.IsExpanded)
            {
                driveInfo.IsExpanded = true;
            }
            else
            {
                // Already expanded but no categories - collapse
                driveInfo.IsExpanded = false;
                return;
            }

            // Start the analysis
            driveInfo.IsAnalyzing = true;
            driveInfo.ScanProgress = 0;
            driveInfo.ScanStatusText = "Initializing scan...";
            StatusText = $"Analyzing {driveInfo.DriveLetter} storage...";

            await Task.Run(() =>
            {
                var categories = _organizerService.AnalyzeDriveStorage(driveInfo, (progress, status) =>
                {
                    _dispatcher.Invoke(() =>
                    {
                        driveInfo.ScanProgress = progress;
                        driveInfo.ScanStatusText = status;
                    });
                });

                _dispatcher.Invoke(() =>
                {
                    driveInfo.Categories.Clear();
                    foreach (var category in categories)
                    {
                        driveInfo.Categories.Add(category);
                    }

                    driveInfo.IsAnalyzing = false;
                    driveInfo.ScanProgress = 100;
                    driveInfo.ScanStatusText = "Scan complete!";
                    StatusText = $"Analysis complete for {driveInfo.DriveLetter}";

                    // Notify that HasCategories changed
                    driveInfo.OnPropertyChanged(nameof(driveInfo.HasCategories));

                    // Keep expanded to show results
                    // driveInfo.IsExpanded stays true
                });
            });
        }

        private async Task DeepAnalyzeDrive(PCStorageInfo? driveInfo)
        {
            if (driveInfo == null)
                return;

            var result = MessageBox.Show(
                $"Deep Analysis will perform a comprehensive scan of {driveInfo.DriveLetter} to:\n\n" +
                "• Identify ALL files and folders with complete categorization\n" +
                "• Find large files (>100MB) taking up significant space\n" +
                "• Detect duplicate files wasting storage\n" +
                "• Locate old/unused files (not accessed in 6+ months)\n" +
                "• Show top largest folders\n\n" +
                "This process may take several minutes depending on drive size.\n\n" +
                "Do you want to continue?",
                "Deep Drive Analysis",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            // Start the deep analysis
            driveInfo.IsAnalyzing = true;
            driveInfo.ScanProgress = 0;
            driveInfo.ScanStatusText = "Starting deep analysis...";
            StatusText = $"Performing deep analysis on {driveInfo.DriveLetter}...";

            await Task.Run(() =>
            {
                var analysisResult = _organizerService.DeepAnalyzeDriveStorage(driveInfo, (progress, status, estimatedTime) =>
                {
                    _dispatcher.Invoke(() =>
                    {
                        driveInfo.ScanProgress = progress;
                        driveInfo.ScanStatusText = status;
                        driveInfo.ScanEstimatedTime = estimatedTime;
                    });
                });

                _dispatcher.Invoke(() =>
                {
                    driveInfo.DeepAnalysis = analysisResult;
                    driveInfo.IsAnalyzing = false;
                    driveInfo.ScanProgress = 100;
                    driveInfo.ScanStatusText = "Deep analysis complete!";
                    StatusText = $"Deep analysis complete for {driveInfo.DriveLetter}";

                    // Notify that HasDeepAnalysis changed
                    driveInfo.OnPropertyChanged(nameof(driveInfo.HasDeepAnalysis));

                    // Show results summary
                    ShowDeepAnalysisResults(driveInfo, analysisResult);
                });
            });
        }

        private void ShowDeepAnalysisResults(PCStorageInfo driveInfo, DeepAnalysisResult result)
        {
            var summary = $"Deep Analysis Results for {driveInfo.DriveLetter}\n\n" +
                          $"✓ Scanned: {result.TotalFilesScanned:N0} files in {result.TotalDirectoriesScanned:N0} directories\n" +
                          $"⏱ Duration: {result.ScanDuration.TotalMinutes:F1} minutes\n\n" +
                          $"📊 Key Findings:\n" +
                          $"• Large Files (>100MB): {result.LargeFiles.Count} files using {result.TotalLargeFilesSizeFormatted}\n" +
                          $"• Old Files (6+ months): {result.OldFiles.Count} files using {result.TotalOldFilesSizeFormatted}\n" +
                          $"• Duplicate Files: {result.DuplicateGroups.Count} groups wasting {result.TotalDuplicatesSizeFormatted}\n\n" +
                          $"💡 Potential Space Savings: {result.PotentialSpaceSavingsFormatted}\n\n" +
                          "View the detailed results in the Storage Overview panel.";

            MessageBox.Show(summary, "Deep Analysis Complete", MessageBoxButton.OK, MessageBoxImage.Information);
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

        private static long GetDirectorySize(System.IO.DirectoryInfo dir)
        {
            long size = 0;
            try
            {
                // Add file sizes
                System.IO.FileInfo[] files = dir.GetFiles();
                foreach (System.IO.FileInfo file in files)
                {
                    size += file.Length;
                }

                // Add subdirectory sizes
                System.IO.DirectoryInfo[] subdirs = dir.GetDirectories();
                foreach (System.IO.DirectoryInfo subdir in subdirs)
                {
                    size += GetDirectorySize(subdir);
                }
            }
            catch { }
            return size;
        }

        private async Task DeleteDesktopItem(DesktopItem? item)
        {
            if (item == null)
                return;

            var result = MessageBox.Show(
                $"Are you sure you want to move '{item.Name}' to the Recycle Bin?\n\nYou can restore it later from the Recycle Bin if needed.",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            StatusText = $"Deleting {item.Name}...";

            await Task.Run(() =>
            {
                bool success;
                if (item.IsFolder)
                {
                    success = _organizerService.DeleteDirectoryToRecycleBin(item.Path);
                }
                else
                {
                    success = _organizerService.DeleteToRecycleBin(item.Path);
                }

                _dispatcher.Invoke(() =>
                {
                    if (success)
                    {
                        DesktopItems.Remove(item);
                        RemoveItemFromCategory(item);
                        CalculateTotals();
                        RefreshCategoryStats();
                        StatusText = $"Successfully deleted {item.Name}";
                        MessageBox.Show($"'{item.Name}' has been moved to the Recycle Bin.", "Delete Successful", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        StatusText = "Failed to delete item";
                        MessageBox.Show($"Could not delete '{item.Name}'. It may be in use.", "Delete Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                });
            });
        }

        private void PreviewFolder(DesktopItem? item)
        {
            if (item == null)
                return;

            try
            {
                // Open the folder or file in Windows Explorer
                if (item.IsFolder)
                {
                    // Open folder in Explorer
                    System.Diagnostics.Process.Start("explorer.exe", item.Path);
                }
                else
                {
                    // Open file with default application or show it in Explorer
                    if (System.IO.File.Exists(item.Path))
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = item.Path,
                            UseShellExecute = true
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Could not open item: {ex.Message}",
                    "Open Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async Task ScanForDesktop()
        {
            IsScanning = true;
            StatusText = "Scanning desktop...";

            await Task.Run(() =>
            {
                var desktopItems = _organizerService.ScanDesktopItems();

                _dispatcher.Invoke(() =>
                {
                    DesktopItems.Clear();
                    Folders.Clear();
                    Documents.Clear();
                    Images.Clear();
                    Shortcuts.Clear();
                    Executables.Clear();
                    OtherItems.Clear();

                    foreach (var item in desktopItems)
                    {
                        DesktopItems.Add(item);
                        AddItemToCategory(item);
                    }

                    TotalDesktopSize = DesktopItems.Sum(i => i.SizeBytes);
                    TotalDesktopItems = DesktopItems.Count;
                    RefreshCategoryStats();
                    StatusText = $"Found {DesktopItems.Count} desktop items";
                    IsScanning = false;
                });
            });
        }

        private void ToggleStartupProgram(StartupProgram? program)
        {
            if (program == null)
                return;

            if (program.IsOmnia)
            {
                var result = MessageBox.Show(
                    "OMNIA is recommended to start with Windows for the best gaming experience.\n\nAre you sure you want to disable it?",
                    "Disable OMNIA Startup?",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes)
                {
                    // User cancelled - don't change anything
                    return;
                }
            }

            // Toggle the program's enabled state
            var success = _organizerService.ToggleStartupProgram(program);

            if (success)
            {
                // The service has already updated program.IsEnabled
                // The UI will automatically update via binding
                StatusText = program.IsEnabled
                    ? $"Enabled {program.Name} at startup"
                    : $"Disabled {program.Name} at startup";
            }
            else
            {
                MessageBox.Show(
                    $"Could not toggle {program.Name}. You may need administrator privileges.",
                    "Toggle Failed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void AddItemToCategory(DesktopItem item)
        {
            switch (item.Category)
            {
                case "Folder":
                    Folders.Add(item);
                    break;
                case "Document":
                    Documents.Add(item);
                    break;
                case "Image":
                    Images.Add(item);
                    break;
                case "Shortcut":
                    Shortcuts.Add(item);
                    break;
                case "Executable":
                    Executables.Add(item);
                    break;
                default:
                    OtherItems.Add(item);
                    break;
            }
        }

        private void SelectAllInCategory(string category)
        {
            var itemsInCategory = DesktopItems.Where(i => i.Category == category);
            var allSelected = itemsInCategory.All(i => i.IsSelected);

            foreach (var item in itemsInCategory)
            {
                item.IsSelected = !allSelected; // Toggle: if all selected, deselect all, otherwise select all
            }
        }

        private async Task DeleteSelectedItems()
        {
            var selectedItems = DesktopItems.Where(i => i.IsSelected).ToList();

            if (!selectedItems.Any())
            {
                MessageBox.Show("Please select items to delete.", "No Items Selected", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to move {selectedItems.Count} item(s) to the Recycle Bin?\n\nYou can restore them later from the Recycle Bin if needed.",
                "Confirm Deletion",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                StatusText = $"Deleting {selectedItems.Count} items...";
                int successCount = 0;

                foreach (var item in selectedItems.ToList())  // ToList() to avoid collection modification issues
                {
                    bool success;

                    if (item.IsFolder)
                    {
                        success = await Task.Run(() => _organizerService.DeleteDirectoryToRecycleBin(item.Path));
                    }
                    else
                    {
                        success = await Task.Run(() => _organizerService.DeleteToRecycleBin(item.Path));
                    }

                    if (success)
                    {
                        successCount++;
                        DesktopItems.Remove(item);
                        RemoveItemFromCategory(item);
                    }
                }

                CalculateTotals();
                RefreshCategoryStats();
                StatusText = $"Successfully deleted {successCount} of {selectedItems.Count} items";

                if (successCount == selectedItems.Count)
                {
                    MessageBox.Show($"All {successCount} item(s) have been moved to the Recycle Bin.", "Deletion Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"{successCount} of {selectedItems.Count} item(s) have been moved to the Recycle Bin.\n\n{selectedItems.Count - successCount} item(s) could not be deleted (may be in use).", "Deletion Partial", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void RefreshCategoryStats()
        {
            OnPropertyChanged(nameof(FoldersCount));
            OnPropertyChanged(nameof(DocumentsCount));
            OnPropertyChanged(nameof(ImagesCount));
            OnPropertyChanged(nameof(ShortcutsCount));
            OnPropertyChanged(nameof(ExecutablesCount));
            OnPropertyChanged(nameof(OtherItemsCount));
            OnPropertyChanged(nameof(FoldersSize));
            OnPropertyChanged(nameof(DocumentsSize));
            OnPropertyChanged(nameof(ImagesSize));
            OnPropertyChanged(nameof(ShortcutsSize));
            OnPropertyChanged(nameof(ExecutablesSize));
            OnPropertyChanged(nameof(OtherItemsSize));
            OnPropertyChanged(nameof(FoldersSizeFormatted));
            OnPropertyChanged(nameof(DocumentsSizeFormatted));
            OnPropertyChanged(nameof(ImagesSizeFormatted));
            OnPropertyChanged(nameof(ShortcutsSizeFormatted));
            OnPropertyChanged(nameof(ExecutablesSizeFormatted));
            OnPropertyChanged(nameof(OtherItemsSizeFormatted));
            OnPropertyChanged(nameof(FoldersPercentage));
            OnPropertyChanged(nameof(DocumentsPercentage));
            OnPropertyChanged(nameof(ImagesPercentage));
            OnPropertyChanged(nameof(ShortcutsPercentage));
            OnPropertyChanged(nameof(ExecutablesPercentage));
            OnPropertyChanged(nameof(OtherItemsPercentage));
        }

        private void RemoveItemFromCategory(DesktopItem item)
        {
            switch (item.Category)
            {
                case "Folder":
                    Folders.Remove(item);
                    break;
                case "Document":
                    Documents.Remove(item);
                    break;
                case "Image":
                    Images.Remove(item);
                    break;
                case "Shortcut":
                    Shortcuts.Remove(item);
                    break;
                case "Executable":
                    Executables.Remove(item);
                    break;
                case "Other":
                    OtherItems.Remove(item);
                    break;
            }
        }

        private void ToggleDriveDetails(PCStorageInfo? driveInfo)
        {
            if (driveInfo == null)
                return;

            driveInfo.IsExpanded = !driveInfo.IsExpanded;
        }

        private void OpenTaskManager()
        {
            try
            {
                // Open the OMNIA-styled Task Manager window with embedded system utility
                var taskManagerWindow = new Views.TaskManagerWindow();
                taskManagerWindow.ShowDialog();
                StatusText = "Opened Advanced Settings";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Could not open Advanced Settings.\n\nError: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                StatusText = "Failed to open Advanced Settings";
            }
        }

        private void ToggleStartupManager()
        {
            IsStartupManagerExpanded = !IsStartupManagerExpanded;
            StatusText = IsStartupManagerExpanded ? "Loading OMNIA Startup Manager..." : "Ready to optimize your PC";
        }

        private async Task RefreshStartupPrograms()
        {
            IsScanning = true;
            StatusText = "Refreshing startup programs...";

            await Task.Run(() =>
            {
                var programs = _organizerService.GetStartupPrograms();

                _dispatcher.Invoke(() =>
                {
                    StartupPrograms.Clear();
                    foreach (var program in programs)
                    {
                        StartupPrograms.Add(program);
                    }

                    StatusText = $"Found {StartupPrograms.Count} startup programs";
                    IsScanning = false;
                });
            });
        }

        private async Task AddStartupProgram()
        {
            // Use OpenFileDialog to select an executable
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Select Program to Add to Startup",
                Filter = "Executable Files (*.exe)|*.exe|All Files (*.*)|*.*",
                Multiselect = false
            };

            var result = dialog.ShowDialog();
            if (result != true)
                return;

            var filePath = dialog.FileName;
            var fileName = System.IO.Path.GetFileNameWithoutExtension(filePath);

            StatusText = $"Adding {fileName} to startup...";

            await Task.Run(() =>
            {
                var success = _organizerService.AddStartupProgram(fileName, filePath);

                _dispatcher.Invoke(() =>
                {
                    if (success)
                    {
                        StatusText = $"Successfully added {fileName} to startup";
                        MessageBox.Show(
                            $"'{fileName}' has been added to startup programs.\n\nIt will start automatically when you log in to Windows.",
                            "Added to Startup",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);

                        // Refresh the list to show the new program
                        _ = RefreshStartupPrograms();
                    }
                    else
                    {
                        StatusText = "Failed to add program to startup";
                        MessageBox.Show(
                            $"Could not add '{fileName}' to startup.\n\nYou may need administrator privileges.",
                            "Add Failed",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    }
                });
            });
        }

        private async Task RemoveStartupProgram(StartupProgram? program)
        {
            if (program == null)
                return;

            if (program.IsOmnia)
            {
                MessageBox.Show(
                    "OMNIA cannot be removed using this method.\n\nIf you want to disable OMNIA from startup, use the toggle button instead.",
                    "Cannot Remove OMNIA",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to permanently remove '{program.Name}' from startup?\n\nThis will delete the startup entry completely (not just disable it).\n\nYou can re-add it later if needed.",
                "Confirm Removal",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            StatusText = $"Removing {program.Name} from startup...";

            await Task.Run(() =>
            {
                var success = _organizerService.RemoveStartupProgram(program);

                _dispatcher.Invoke(() =>
                {
                    if (success)
                    {
                        StartupPrograms.Remove(program);
                        StatusText = $"Successfully removed {program.Name} from startup";
                        MessageBox.Show(
                            $"'{program.Name}' has been removed from startup programs.",
                            "Removed from Startup",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                    }
                    else
                    {
                        StatusText = "Failed to remove program from startup";
                        MessageBox.Show(
                            $"Could not remove '{program.Name}' from startup.\n\nYou may need administrator privileges.",
                            "Removal Failed",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    }
                });
            });
        }

        #region Deep Analysis Delete Methods

        private async Task DeleteLargeFile(object? param)
        {
            if (param is not LargeFileInfo fileInfo)
                return;

            var result = MessageBox.Show(
                $"Are you sure you want to delete '{fileInfo.Name}'?\n\nSize: {fileInfo.SizeFormatted}\nLocation: {fileInfo.Directory}\n\nThe file will be moved to the Recycle Bin.",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            StatusText = $"Deleting {fileInfo.Name}...";

            await Task.Run(() =>
            {
                var success = _organizerService.DeleteToRecycleBin(fileInfo.Path);

                _dispatcher.Invoke(() =>
                {
                    if (success)
                    {
                        // Find and update the drive's deep analysis
                        var drive = Drives.FirstOrDefault(d => d.DeepAnalysis?.LargeFiles.Contains(fileInfo) == true);
                        if (drive?.DeepAnalysis != null)
                        {
                            drive.DeepAnalysis.LargeFiles.Remove(fileInfo);
                            drive.DeepAnalysis.TotalLargeFilesSize -= fileInfo.SizeBytes;
                            drive.OnPropertyChanged(nameof(drive.DeepAnalysis));
                        }

                        StatusText = $"Successfully deleted {fileInfo.Name}";
                        LoadStorageInfo(); // Refresh storage to show updated free space
                    }
                    else
                    {
                        StatusText = "Failed to delete file";
                        MessageBox.Show($"Could not delete '{fileInfo.Name}'. It may be in use.", "Delete Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                });
            });
        }

        private async Task DeleteOldFile(object? param)
        {
            if (param is not OldFileInfo fileInfo)
                return;

            var result = MessageBox.Show(
                $"Are you sure you want to delete '{fileInfo.Name}'?\n\nSize: {fileInfo.SizeFormatted}\nLast accessed: {fileInfo.LastAccessedFormatted}\n\nThe file will be moved to the Recycle Bin.",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            StatusText = $"Deleting {fileInfo.Name}...";

            await Task.Run(() =>
            {
                var success = _organizerService.DeleteToRecycleBin(fileInfo.Path);

                _dispatcher.Invoke(() =>
                {
                    if (success)
                    {
                        var drive = Drives.FirstOrDefault(d => d.DeepAnalysis?.OldFiles.Contains(fileInfo) == true);
                        if (drive?.DeepAnalysis != null)
                        {
                            drive.DeepAnalysis.OldFiles.Remove(fileInfo);
                            drive.DeepAnalysis.TotalOldFilesSize -= fileInfo.SizeBytes;
                            drive.OnPropertyChanged(nameof(drive.DeepAnalysis));
                        }

                        StatusText = $"Successfully deleted {fileInfo.Name}";
                        LoadStorageInfo();
                    }
                    else
                    {
                        StatusText = "Failed to delete file";
                        MessageBox.Show($"Could not delete '{fileInfo.Name}'. It may be in use.", "Delete Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                });
            });
        }

        private async Task DeleteDuplicateGroup(object? param)
        {
            if (param is not DuplicateGroup group)
                return;

            if (group.Files.Count < 2)
                return;

            // Show selection dialog for which files to delete (keep one, delete the rest)
            var filesToDelete = group.Files.Skip(1).ToList(); // Keep first, delete rest by default
            var fileList = string.Join("\n", filesToDelete.Select(f => $"  - {f.Name} ({System.IO.Path.GetDirectoryName(f.Path)})"));

            var result = MessageBox.Show(
                $"Delete {filesToDelete.Count} duplicate(s) of '{group.Files[0].Name}'?\n\nKeeping:\n  - {group.Files[0].Name} ({System.IO.Path.GetDirectoryName(group.Files[0].Path)})\n\nDeleting:\n{fileList}\n\nSpace to recover: {group.TotalWastedSpaceFormatted}",
                "Delete Duplicates",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            StatusText = $"Deleting {filesToDelete.Count} duplicate files...";
            int deletedCount = 0;

            await Task.Run(() =>
            {
                foreach (var file in filesToDelete)
                {
                    if (_organizerService.DeleteToRecycleBin(file.Path))
                        deletedCount++;
                }

                _dispatcher.Invoke(() =>
                {
                    if (deletedCount > 0)
                    {
                        var drive = Drives.FirstOrDefault(d => d.DeepAnalysis?.DuplicateGroups.Contains(group) == true);
                        if (drive?.DeepAnalysis != null)
                        {
                            // Remove deleted files from the group
                            foreach (var file in filesToDelete)
                            {
                                group.Files.Remove(file);
                            }
                            drive.DeepAnalysis.TotalDuplicatesSize -= group.FileSize * deletedCount;

                            // If only one file left, remove the group entirely
                            if (group.Files.Count <= 1)
                            {
                                drive.DeepAnalysis.DuplicateGroups.Remove(group);
                            }

                            drive.OnPropertyChanged(nameof(drive.DeepAnalysis));
                        }

                        StatusText = $"Successfully deleted {deletedCount} duplicate file(s)";
                        LoadStorageInfo();
                    }
                    else
                    {
                        StatusText = "Failed to delete duplicate files";
                        MessageBox.Show("Could not delete duplicate files. They may be in use.", "Delete Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                });
            });
        }

        private async Task DeleteLargeFolder(object? param)
        {
            if (param is not FolderSizeInfo folderInfo)
                return;

            var result = MessageBox.Show(
                $"Are you sure you want to delete the folder '{folderInfo.Name}'?\n\nSize: {folderInfo.SizeFormatted}\nFiles: {folderInfo.FileCountFormatted}\nPath: {folderInfo.Path}\n\nWARNING: This will delete ALL contents of this folder!\n\nThe folder will be moved to the Recycle Bin.",
                "Confirm Delete Folder",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            StatusText = $"Deleting folder {folderInfo.Name}...";

            await Task.Run(() =>
            {
                var success = _organizerService.DeleteDirectoryToRecycleBin(folderInfo.Path);

                _dispatcher.Invoke(() =>
                {
                    if (success)
                    {
                        var drive = Drives.FirstOrDefault(d => d.DeepAnalysis?.LargestFolders.Contains(folderInfo) == true);
                        if (drive?.DeepAnalysis != null)
                        {
                            drive.DeepAnalysis.LargestFolders.Remove(folderInfo);
                            drive.OnPropertyChanged(nameof(drive.DeepAnalysis));
                        }

                        StatusText = $"Successfully deleted {folderInfo.Name}";
                        LoadStorageInfo();
                    }
                    else
                    {
                        StatusText = "Failed to delete folder";
                        MessageBox.Show($"Could not delete '{folderInfo.Name}'. Some files may be in use.", "Delete Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                });
            });
        }

        private void OpenFileLocation(string? path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            try
            {
                // Select the file in Explorer
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{path}\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not open location: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region Dashboard Methods

        private void AnalyzeAllDrives()
        {
            foreach (var drive in Drives)
            {
                if (drive.DeepAnalysis == null)
                {
                    _ = DeepAnalyzeDrive(drive);
                    break; // Analyze one at a time
                }
            }
        }

        public void RefreshDashboardProperties()
        {
            OnPropertyChanged(nameof(PrimaryDriveUsedPercentage));
            OnPropertyChanged(nameof(PrimaryDriveSummary));
            OnPropertyChanged(nameof(EnabledStartupCount));
            OnPropertyChanged(nameof(HighImpactStartupCount));
            OnPropertyChanged(nameof(HealthScore));
            OnPropertyChanged(nameof(HealthStatus));
            OnPropertyChanged(nameof(HealthScoreColor));
            OnPropertyChanged(nameof(RecommendationCount));
            OnPropertyChanged(nameof(HasLargeFilesRecommendation));
            OnPropertyChanged(nameof(HasDuplicatesRecommendation));
            OnPropertyChanged(nameof(HasHighImpactStartupRecommendation));
            OnPropertyChanged(nameof(HasNoRecommendations));
            OnPropertyChanged(nameof(LargeFilesCount));
            OnPropertyChanged(nameof(LargeFilesTotalSize));
            OnPropertyChanged(nameof(DuplicateGroupsCount));
            OnPropertyChanged(nameof(DuplicatesTotalSize));
        }

        #endregion
    }
}
