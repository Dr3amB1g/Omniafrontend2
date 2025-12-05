using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Management;
using System.Threading.Tasks;
using System.Windows.Data;
using System.Windows.Threading;
using OMNIA.Models;
using OMNIA.Services;
using OMNIA.Utils;

namespace OMNIA.ViewModels
{
    public class AccessoriesViewModel : ViewModelBase, IDisposable
    {
        private readonly AccessoriesService _accessoriesService;
        private readonly AccessorySoftwareService _softwareService;
        private readonly SupabaseService _supabaseService;
        private readonly BrandAssetService _brandAssetService;
        private readonly Dispatcher _dispatcher;
        private readonly DispatcherTimer _refreshTimer;
        private ManagementEventWatcher? _deviceWatcher;

        #region Collections

        public ObservableCollection<AccessoryInfo> AllAccessories { get; } = new();
        public ObservableCollection<AccessoryInfo> FilteredAccessories { get; } = new();
        public ObservableCollection<AccessorySoftwareService.SoftwareInfo> RequiredSoftware { get; } = new();

        // Category collections (for backward compatibility)
        public ObservableCollection<AccessoryInfo> Mice { get; } = new();
        public ObservableCollection<AccessoryInfo> Keyboards { get; } = new();
        public ObservableCollection<AccessoryInfo> Headsets { get; } = new();
        public ObservableCollection<AccessoryInfo> Speakers { get; } = new();
        public ObservableCollection<AccessoryInfo> Microphones { get; } = new();
        public ObservableCollection<AccessoryInfo> Webcams { get; } = new();
        public ObservableCollection<AccessoryInfo> Controllers { get; } = new();
        public ObservableCollection<AccessoryInfo> Monitors { get; } = new();
        public ObservableCollection<AccessoryInfo> OtherAccessories { get; } = new();

        #endregion

        #region Properties

        private bool _isLoading = true;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        private bool _isRefreshing;
        public bool IsRefreshing
        {
            get => _isRefreshing;
            set => SetProperty(ref _isRefreshing, value);
        }

        private int _totalAccessories;
        public int TotalAccessories
        {
            get => _totalAccessories;
            set => SetProperty(ref _totalAccessories, value);
        }

        private int _connectedCount;
        public int ConnectedCount
        {
            get => _connectedCount;
            set => SetProperty(ref _connectedCount, value);
        }

        private int _withSoftwareCount;
        public int WithSoftwareCount
        {
            get => _withSoftwareCount;
            set => SetProperty(ref _withSoftwareCount, value);
        }

        private string _statusText = "Loading accessories...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    ApplyFilters();
                }
            }
        }

        private string _selectedCategory = "All";
        public string SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                {
                    ApplyFilters();
                }
            }
        }

        private bool _showOnlyWithSoftware;
        public bool ShowOnlyWithSoftware
        {
            get => _showOnlyWithSoftware;
            set
            {
                if (SetProperty(ref _showOnlyWithSoftware, value))
                {
                    ApplyFilters();
                }
            }
        }

        // Category counts for tab badges
        public int MiceCount => Mice.Count;
        public int KeyboardsCount => Keyboards.Count;
        public int HeadsetsCount => Headsets.Count;
        public int SpeakersCount => Speakers.Count;
        public int MicrophonesCount => Microphones.Count;
        public int WebcamsCount => Webcams.Count;
        public int ControllersCount => Controllers.Count;
        public int MonitorsCount => Monitors.Count;
        public int OtherCount => OtherAccessories.Count;

        // Category list for filter dropdown
        public List<string> Categories { get; } = new()
        {
            "All",
            "Mice",
            "Keyboards",
            "Headsets",
            "Speakers",
            "Microphones",
            "Webcams",
            "Controllers",
            "Monitors",
            "Other"
        };

        #endregion

        #region Constructor

        public AccessoriesViewModel()
        {
            _accessoriesService = new AccessoriesService();
            _softwareService = new AccessorySoftwareService();
            _supabaseService = App.SupabaseService;
            _brandAssetService = App.BrandAssetService;
            _dispatcher = Dispatcher.CurrentDispatcher;

            // Setup periodic refresh timer (every 10 seconds - more efficient)
            _refreshTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromSeconds(10)
            };
            _refreshTimer.Tick += (s, e) => Task.Run(() => RefreshAccessoriesQuiet());

            // Setup device change watcher for instant detection
            SetupDeviceWatcher();

            // Load accessories asynchronously
            Task.Run(() => LoadAccessories());
        }

        #endregion

        #region Device Detection

        private void SetupDeviceWatcher()
        {
            try
            {
                var query = new WqlEventQuery("SELECT * FROM Win32_DeviceChangeEvent WHERE EventType = 2 OR EventType = 3");
                _deviceWatcher = new ManagementEventWatcher(query);
                _deviceWatcher.EventArrived += (s, e) =>
                {
                    Task.Delay(500).ContinueWith(_ => RefreshAccessories());
                };
                _deviceWatcher.Start();
            }
            catch
            {
                // Fallback to timer-only refresh
            }
        }

        private async void LoadAccessories()
        {
            try
            {
                var accessories = _accessoriesService.GetConnectedAccessories();

                // Enrich from backend catalog (adds product info, images, etc.)
                try
                {
                    await _supabaseService.EnrichAccessoriesFromCatalogAsync(accessories);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Catalog enrichment failed: {ex.Message}");
                }

                // Apply local software mapping fallback
                _softwareService.EnrichAccessoriesWithSoftware(accessories);

                // Load brand logos
                await LoadBrandLogosAsync(accessories);

                _dispatcher.Invoke(() =>
                {
                    UpdateCollections(accessories);
                    IsLoading = false;
                    _refreshTimer.Start();
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"LoadAccessories error: {ex.Message}");
                _dispatcher.Invoke(() =>
                {
                    StatusText = "Error loading accessories";
                    IsLoading = false;
                });
            }
        }

        public async void RefreshAccessories()
        {
            if (IsRefreshing) return;

            _dispatcher.Invoke(() => IsRefreshing = true);

            try
            {
                var accessories = _accessoriesService.GetConnectedAccessories();

                if (HasChanges(accessories))
                {
                    // Full refresh with enrichment
                    try
                    {
                        await _supabaseService.EnrichAccessoriesFromCatalogAsync(accessories);
                    }
                    catch { }

                    _softwareService.EnrichAccessoriesWithSoftware(accessories);
                    await LoadBrandLogosAsync(accessories);

                    _dispatcher.Invoke(() => UpdateCollections(accessories));
                }
            }
            catch { }
            finally
            {
                _dispatcher.Invoke(() => IsRefreshing = false);
            }
        }

        private void RefreshAccessoriesQuiet()
        {
            try
            {
                var accessories = _accessoriesService.GetConnectedAccessories();

                if (HasChanges(accessories))
                {
                    _softwareService.EnrichAccessoriesWithSoftware(accessories);
                    _dispatcher.Invoke(() => UpdateCollections(accessories));
                }
            }
            catch { }
        }

        private async Task LoadBrandLogosAsync(List<AccessoryInfo> accessories)
        {
            try
            {
                foreach (var accessory in accessories)
                {
                    var brandKey = GetBrandKeyFromManufacturer(accessory.Manufacturer);
                    accessory.BrandKey = brandKey;

                    if (!string.IsNullOrEmpty(brandKey))
                    {
                        accessory.BrandLogoUri = await _brandAssetService.GetLogoUriAsync(brandKey);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Brand logo loading failed: {ex.Message}");
            }
        }

        private static string GetBrandKeyFromManufacturer(string manufacturer)
        {
            if (string.IsNullOrEmpty(manufacturer)) return string.Empty;

            var name = manufacturer.ToLowerInvariant();

            // Common mappings
            if (name.Contains("logitech")) return "logitech";
            if (name.Contains("razer")) return "razer";
            if (name.Contains("corsair")) return "corsair";
            if (name.Contains("steelseries")) return "steelseries";
            if (name.Contains("hyperx")) return "hyperx";
            if (name.Contains("microsoft") || name.Contains("xbox")) return "xbox";
            if (name.Contains("nvidia")) return "nvidia";
            if (name.Contains("amd")) return "amd";
            if (name.Contains("asus") || name.Contains("rog")) return "asus";
            if (name.Contains("msi")) return "msi";
            if (name.Contains("gigabyte")) return "gigabyte";
            if (name.Contains("benq") || name.Contains("zowie")) return "benq";
            if (name.Contains("samsung")) return "samsung";
            if (name.Contains("dell")) return "dell";
            if (name.Contains("hp") || name.Contains("hewlett")) return "hp";
            if (name.Contains("lenovo")) return "lenovo";
            if (name.Contains("elgato")) return "elgato";
            if (name.Contains("blue") && (name.Contains("microphone") || name.Contains("yeti"))) return "blue";
            if (name.Contains("audio-technica") || name.Contains("audiotechnica")) return "audio_technica";
            if (name.Contains("sennheiser")) return "sennheiser";
            if (name.Contains("sony")) return "sony";
            if (name.Contains("turtle beach")) return "turtle_beach";
            if (name.Contains("astro")) return "astro";
            if (name.Contains("nzxt")) return "nzxt";
            if (name.Contains("cooler master") || name.Contains("coolermaster")) return "cooler_master";
            if (name.Contains("glorious")) return "glorious";
            if (name.Contains("roccat")) return "roccat";
            if (name.Contains("wooting")) return "wooting";
            if (name.Contains("keychron")) return "keychron";
            if (name.Contains("lg")) return "lg";
            if (name.Contains("creative")) return "creative";

            return name.Replace(" ", "_").Replace("-", "_");
        }

        #endregion

        #region Collection Management

        private bool HasChanges(List<AccessoryInfo> newAccessories)
        {
            if (newAccessories.Count != AllAccessories.Count) return true;

            var currentIds = AllAccessories.Select(a => a.DeviceId).OrderBy(x => x).ToList();
            var newIds = newAccessories.Select(a => a.DeviceId).OrderBy(x => x).ToList();

            return !currentIds.SequenceEqual(newIds);
        }

        private void UpdateCollections(List<AccessoryInfo> accessories)
        {
            // Clear all collections
            AllAccessories.Clear();
            Mice.Clear();
            Keyboards.Clear();
            Headsets.Clear();
            Speakers.Clear();
            Microphones.Clear();
            Webcams.Clear();
            Controllers.Clear();
            Monitors.Clear();
            OtherAccessories.Clear();
            RequiredSoftware.Clear();

            foreach (var accessory in accessories)
            {
                AllAccessories.Add(accessory);

                switch (accessory.Type)
                {
                    case AccessoryType.Mouse:
                        Mice.Add(accessory);
                        break;
                    case AccessoryType.Keyboard:
                        Keyboards.Add(accessory);
                        break;
                    case AccessoryType.Headset:
                        Headsets.Add(accessory);
                        break;
                    case AccessoryType.Speakers:
                        Speakers.Add(accessory);
                        break;
                    case AccessoryType.Microphone:
                        Microphones.Add(accessory);
                        break;
                    case AccessoryType.Webcam:
                        Webcams.Add(accessory);
                        break;
                    case AccessoryType.Controller:
                    case AccessoryType.StreamDeck:
                        Controllers.Add(accessory);
                        break;
                    case AccessoryType.Monitor:
                        Monitors.Add(accessory);
                        break;
                    default:
                        OtherAccessories.Add(accessory);
                        break;
                }
            }

            // Get required software
            var software = _softwareService.GetRequiredSoftware(accessories);
            foreach (var sw in software)
            {
                RequiredSoftware.Add(sw);
            }

            // Update stats
            TotalAccessories = AllAccessories.Count;
            ConnectedCount = AllAccessories.Count(a => a.IsConnected);
            WithSoftwareCount = AllAccessories.Count(a => !string.IsNullOrEmpty(a.SoftwareName));
            StatusText = $"{ConnectedCount} accessories detected";

            // Notify category count changes
            OnPropertyChanged(nameof(MiceCount));
            OnPropertyChanged(nameof(KeyboardsCount));
            OnPropertyChanged(nameof(HeadsetsCount));
            OnPropertyChanged(nameof(SpeakersCount));
            OnPropertyChanged(nameof(MicrophonesCount));
            OnPropertyChanged(nameof(WebcamsCount));
            OnPropertyChanged(nameof(ControllersCount));
            OnPropertyChanged(nameof(MonitorsCount));
            OnPropertyChanged(nameof(OtherCount));

            // Apply current filters
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            FilteredAccessories.Clear();

            var filtered = AllAccessories.AsEnumerable();

            // Category filter
            if (SelectedCategory != "All")
            {
                filtered = SelectedCategory switch
                {
                    "Mice" => Mice,
                    "Keyboards" => Keyboards,
                    "Headsets" => Headsets,
                    "Speakers" => Speakers,
                    "Microphones" => Microphones,
                    "Webcams" => Webcams,
                    "Controllers" => Controllers,
                    "Monitors" => Monitors,
                    "Other" => OtherAccessories,
                    _ => AllAccessories
                };
            }

            // Search filter
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var search = SearchText.ToLowerInvariant();
                filtered = filtered.Where(a =>
                    a.Name.ToLowerInvariant().Contains(search) ||
                    a.Manufacturer.ToLowerInvariant().Contains(search) ||
                    (a.SoftwareName?.ToLowerInvariant().Contains(search) ?? false));
            }

            // Software filter
            if (ShowOnlyWithSoftware)
            {
                filtered = filtered.Where(a => !string.IsNullOrEmpty(a.SoftwareName));
            }

            foreach (var accessory in filtered)
            {
                FilteredAccessories.Add(accessory);
            }
        }

        #endregion

        #region Commands

        public void ManualRefresh()
        {
            Task.Run(() => RefreshAccessories());
        }

        public void ClearSearch()
        {
            SearchText = string.Empty;
        }

        public void SelectCategory(string category)
        {
            SelectedCategory = category;
        }

        #endregion

        #region IDisposable

        public void Dispose()
        {
            _refreshTimer?.Stop();
            _deviceWatcher?.Stop();
            _deviceWatcher?.Dispose();
        }

        #endregion
    }
}
