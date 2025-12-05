using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Threading;
using OMNIA.Models;
using OMNIA.Services;
using OMNIA.Utils;

namespace OMNIA.ViewModels
{
    public class UpdatesViewModel : ViewModelBase
    {
        private readonly SupabaseService _supabaseService;
        private readonly AccessorySoftwareService _softwareService;
        private readonly BrandAssetService _brandAssetService;
        private readonly Dispatcher _dispatcher;

        #region Collections

        public ObservableCollection<UpdateItem> AllUpdates { get; } = new();
        public ObservableCollection<UpdateItem> AvailableUpdates { get; } = new();
        public ObservableCollection<UpdateItem> UpToDateItems { get; } = new();
        public ObservableCollection<UpdateItem> RecommendedSoftware { get; } = new();

        #endregion

        #region Properties

        private bool _isLoading = true;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        private bool _isChecking;
        public bool IsChecking
        {
            get => _isChecking;
            set => SetProperty(ref _isChecking, value);
        }

        private string _loadingMessage = "Initializing...";
        public string LoadingMessage
        {
            get => _loadingMessage;
            set => SetProperty(ref _loadingMessage, value);
        }

        private string _statusText = "Checking for updates...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private string _lastChecked = "Never";
        public string LastChecked
        {
            get => _lastChecked;
            set => SetProperty(ref _lastChecked, value);
        }

        // Stats
        private int _totalUpdatesAvailable;
        public int TotalUpdatesAvailable
        {
            get => _totalUpdatesAvailable;
            set => SetProperty(ref _totalUpdatesAvailable, value);
        }

        private int _totalUpToDate;
        public int TotalUpToDate
        {
            get => _totalUpToDate;
            set => SetProperty(ref _totalUpToDate, value);
        }

        private int _totalRecommended;
        public int TotalRecommended
        {
            get => _totalRecommended;
            set => SetProperty(ref _totalRecommended, value);
        }

        private int _criticalUpdates;
        public int CriticalUpdates
        {
            get => _criticalUpdates;
            set => SetProperty(ref _criticalUpdates, value);
        }

        // Overall status
        private bool _allUpToDate;
        public bool AllUpToDate
        {
            get => _allUpToDate;
            set => SetProperty(ref _allUpToDate, value);
        }

        private string _overallStatusText = "Checking...";
        public string OverallStatusText
        {
            get => _overallStatusText;
            set => SetProperty(ref _overallStatusText, value);
        }

        private string _overallStatusColor = "#6B7280";
        public string OverallStatusColor
        {
            get => _overallStatusColor;
            set => SetProperty(ref _overallStatusColor, value);
        }

        // GPU Info
        private string _gpuName = "Detecting...";
        public string GpuName
        {
            get => _gpuName;
            set => SetProperty(ref _gpuName, value);
        }

        private string _gpuVendor = "";
        public string GpuVendor
        {
            get => _gpuVendor;
            set => SetProperty(ref _gpuVendor, value);
        }

        private string _currentDriverVersion = "";
        public string CurrentDriverVersion
        {
            get => _currentDriverVersion;
            set => SetProperty(ref _currentDriverVersion, value);
        }

        // App Info
        private string _currentAppVersion = "1.0.0";
        public string CurrentAppVersion
        {
            get => _currentAppVersion;
            set => SetProperty(ref _currentAppVersion, value);
        }

        // Filter
        private string _selectedFilter = "All";
        public string SelectedFilter
        {
            get => _selectedFilter;
            set
            {
                if (SetProperty(ref _selectedFilter, value))
                {
                    ApplyFilter();
                }
            }
        }

        public List<string> FilterOptions { get; } = new()
        {
            "All",
            "Updates Available",
            "Up to Date",
            "Recommended"
        };

        #endregion

        #region Constructor

        public UpdatesViewModel()
        {
            _supabaseService = App.SupabaseService;
            _softwareService = new AccessorySoftwareService();
            _brandAssetService = App.BrandAssetService;
            _dispatcher = Dispatcher.CurrentDispatcher;

            // Get app version
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            CurrentAppVersion = version != null ? $"{version.Major}.{version.Minor}.{version.Build}" : "1.0.0";

            // Detect GPU
            DetectGpuInfo();

            // Start checking for updates
            Task.Run(() => CheckAllUpdatesAsync());
        }

        #endregion

        #region GPU Detection

        private void DetectGpuInfo()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var name = obj["Name"]?.ToString() ?? "";
                    var driverVersion = obj["DriverVersion"]?.ToString() ?? "";

                    if (name.Contains("Microsoft", StringComparison.OrdinalIgnoreCase))
                        continue;

                    GpuName = name;
                    CurrentDriverVersion = driverVersion;

                    if (name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase))
                        GpuVendor = "nvidia";
                    else if (name.Contains("AMD", StringComparison.OrdinalIgnoreCase) ||
                             name.Contains("Radeon", StringComparison.OrdinalIgnoreCase))
                        GpuVendor = "amd";
                    else if (name.Contains("Intel", StringComparison.OrdinalIgnoreCase))
                        GpuVendor = "intel";

                    if (!string.IsNullOrEmpty(GpuVendor))
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GPU detection error: {ex.Message}");
                GpuName = "Detection failed";
            }
        }

        #endregion

        #region Update Checking

        public async Task CheckAllUpdatesAsync()
        {
            if (IsChecking) return;

            _dispatcher.Invoke(() =>
            {
                IsLoading = true;
                IsChecking = true;
                AllUpdates.Clear();
                AvailableUpdates.Clear();
                UpToDateItems.Clear();
                RecommendedSoftware.Clear();
            });

            try
            {
                // Check OMNIA app update
                _dispatcher.Invoke(() => LoadingMessage = "Checking OMNIA updates...");
                await CheckAppUpdateAsync();

                // Check GPU driver update
                _dispatcher.Invoke(() => LoadingMessage = "Checking GPU drivers...");
                await CheckGpuDriverAsync();

                // Load peripheral software recommendations
                _dispatcher.Invoke(() => LoadingMessage = "Loading software recommendations...");
                await LoadPeripheralSoftwareAsync();

                // Load catalog software
                _dispatcher.Invoke(() => LoadingMessage = "Checking software updates...");
                await LoadCatalogSoftwareAsync();

                // Load brand logos
                _dispatcher.Invoke(() => LoadingMessage = "Loading brand assets...");
                await LoadBrandLogosAsync();

                // Update stats
                _dispatcher.Invoke(() =>
                {
                    UpdateStats();
                    LastChecked = DateTime.Now.ToString("h:mm tt");
                    IsLoading = false;
                    IsChecking = false;
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CheckAllUpdates error: {ex.Message}");
                _dispatcher.Invoke(() =>
                {
                    StatusText = "Error checking updates";
                    IsLoading = false;
                    IsChecking = false;
                });
            }
        }

        private async Task CheckAppUpdateAsync()
        {
            try
            {
                var result = await _supabaseService.CheckForAppUpdateAsync(CurrentAppVersion);

                var appUpdate = UpdateItem.CreateAppUpdate(
                    CurrentAppVersion,
                    result.UpdateAvailable ? result.LatestVersion : CurrentAppVersion,
                    result.ReleaseNotes,
                    result.DownloadUrl
                );

                // Try to get brand logo
                appUpdate.BrandLogoUri = await _brandAssetService.GetLogoUriAsync("omnia");

                _dispatcher.Invoke(() => AllUpdates.Add(appUpdate));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CheckAppUpdate error: {ex.Message}");

                // Add app item even if check failed
                var appUpdate = new UpdateItem
                {
                    Id = "omnia_app",
                    Name = "OMNIA",
                    Publisher = "OMNIA Team",
                    Description = "Gaming Hub Application",
                    Type = UpdateType.App,
                    CurrentVersion = CurrentAppVersion,
                    Status = UpdateStatus.Failed,
                    StatusMessage = "Could not check for updates"
                };
                _dispatcher.Invoke(() => AllUpdates.Add(appUpdate));
            }
        }

        private async Task CheckGpuDriverAsync()
        {
            if (string.IsNullOrEmpty(GpuVendor))
            {
                var driverUpdate = new UpdateItem
                {
                    Id = "gpu_driver_unknown",
                    Name = "GPU Driver",
                    Publisher = "Unknown",
                    Description = GpuName,
                    Type = UpdateType.GpuDriver,
                    Status = UpdateStatus.Unknown,
                    StatusMessage = "Could not detect GPU"
                };
                _dispatcher.Invoke(() => AllUpdates.Add(driverUpdate));
                return;
            }

            try
            {
                var latestDriver = await _supabaseService.GetLatestDriverVersionAsync(GpuVendor);
                var driverUpdate = UpdateItem.CreateGpuDriverUpdate(GpuName, GpuVendor, CurrentDriverVersion, latestDriver);

                // Get brand logo
                driverUpdate.BrandLogoUri = await _brandAssetService.GetLogoUriAsync(GpuVendor);

                _dispatcher.Invoke(() => AllUpdates.Add(driverUpdate));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CheckGpuDriver error: {ex.Message}");

                var driverUpdate = new UpdateItem
                {
                    Id = $"gpu_driver_{GpuVendor}",
                    Name = $"{GpuVendor.ToUpper()} Driver",
                    Publisher = GpuVendor,
                    Description = GpuName,
                    Type = UpdateType.GpuDriver,
                    CurrentVersion = CurrentDriverVersion,
                    Status = UpdateStatus.Failed,
                    StatusMessage = "Could not check for updates"
                };
                _dispatcher.Invoke(() => AllUpdates.Add(driverUpdate));
            }
        }

        private async Task LoadPeripheralSoftwareAsync()
        {
            try
            {
                // Get detected accessories and their software
                var accessoriesService = new AccessoriesService();
                var accessories = accessoriesService.GetConnectedAccessories();
                _softwareService.EnrichAccessoriesWithSoftware(accessories);

                // Get unique recommended software
                var requiredSoftware = _softwareService.GetRequiredSoftware(accessories);

                foreach (var software in requiredSoftware)
                {
                    var updateItem = UpdateItem.CreatePeripheralSoftware(software, isInstalled: false);

                    // Get brand logo
                    if (!string.IsNullOrEmpty(software.IconKey))
                    {
                        updateItem.BrandLogoUri = await _brandAssetService.GetLogoUriAsync(software.IconKey);
                    }

                    _dispatcher.Invoke(() =>
                    {
                        AllUpdates.Add(updateItem);
                        RecommendedSoftware.Add(updateItem);
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadPeripheralSoftware error: {ex.Message}");
            }
        }

        private async Task LoadCatalogSoftwareAsync()
        {
            try
            {
                // Get recommended software from catalog
                var categories = new[] { "peripheral_software", "streaming_software", "audio_software" };

                foreach (var category in categories)
                {
                    try
                    {
                        var software = await _supabaseService.GetSoftwareByCategoryAsync(category);
                        var recommended = software.Where(s => s.IsRecommended && !string.IsNullOrEmpty(s.DownloadUrl)).Take(3);

                        foreach (var sw in recommended)
                        {
                            // Skip if already added from peripheral software
                            if (AllUpdates.Any(u => u.Name.Equals(sw.Name, StringComparison.OrdinalIgnoreCase)))
                                continue;

                            var updateItem = UpdateItem.CreateFromCatalogSoftware(sw);
                            _dispatcher.Invoke(() => AllUpdates.Add(updateItem));
                        }
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadCatalogSoftware error: {ex.Message}");
            }
        }

        private async Task LoadBrandLogosAsync()
        {
            foreach (var item in AllUpdates.ToList())
            {
                if (string.IsNullOrEmpty(item.BrandLogoUri) && !string.IsNullOrEmpty(item.BrandKey))
                {
                    try
                    {
                        item.BrandLogoUri = await _brandAssetService.GetLogoUriAsync(item.BrandKey);
                    }
                    catch { }
                }
            }
        }

        private void UpdateStats()
        {
            AvailableUpdates.Clear();
            UpToDateItems.Clear();

            foreach (var update in AllUpdates)
            {
                if (update.Status == UpdateStatus.UpdateAvailable)
                    AvailableUpdates.Add(update);
                else if (update.Status == UpdateStatus.UpToDate)
                    UpToDateItems.Add(update);
            }

            TotalUpdatesAvailable = AvailableUpdates.Count;
            TotalUpToDate = UpToDateItems.Count;
            TotalRecommended = RecommendedSoftware.Count;
            CriticalUpdates = AllUpdates.Count(u => u.Priority == UpdatePriority.Critical && u.HasUpdate);

            AllUpToDate = TotalUpdatesAvailable == 0;

            if (AllUpToDate)
            {
                OverallStatusText = "All Up to Date";
                OverallStatusColor = "#10B981";
                StatusText = "Everything is up to date";
            }
            else
            {
                OverallStatusText = $"{TotalUpdatesAvailable} Update{(TotalUpdatesAvailable > 1 ? "s" : "")} Available";
                OverallStatusColor = CriticalUpdates > 0 ? "#EF4444" : "#F59E0B";
                StatusText = $"{TotalUpdatesAvailable} update{(TotalUpdatesAvailable > 1 ? "s" : "")} available";
            }

            ApplyFilter();
        }

        private void ApplyFilter()
        {
            // This method updates displayed items based on filter
            // The UI binds directly to the appropriate collection
            OnPropertyChanged(nameof(AllUpdates));
            OnPropertyChanged(nameof(AvailableUpdates));
            OnPropertyChanged(nameof(UpToDateItems));
            OnPropertyChanged(nameof(RecommendedSoftware));
        }

        #endregion

        #region Actions

        public void RefreshAll()
        {
            Task.Run(() => CheckAllUpdatesAsync());
        }

        public void OpenDownloadUrl(UpdateItem item)
        {
            if (string.IsNullOrEmpty(item.DownloadUrl)) return;

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = item.DownloadUrl,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Open download URL error: {ex.Message}");
            }
        }

        public void DownloadAll()
        {
            foreach (var update in AvailableUpdates.ToList())
            {
                OpenDownloadUrl(update);
            }
        }

        #endregion
    }
}
