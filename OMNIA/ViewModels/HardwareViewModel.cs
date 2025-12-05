using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using System.Windows.Threading;
using LiveCharts;
using LiveCharts.Configurations;
using LiveCharts.Wpf;
using OMNIA.Models;
using OMNIA.Services;
using OMNIA.Utils;

namespace OMNIA.ViewModels
{
    public class HardwareViewModel : ViewModelBase, IDisposable
    {
        private readonly HardwareMonitorService _hardwareService;
        private readonly NetworkPerformanceService _networkService;
        private readonly DispatcherTimer _updateTimer;
        private const int MaxDataPoints = 60; // 60 seconds of data

        // CPU Properties
        private string _cpuName = "Detecting...";
        public string CpuName
        {
            get => _cpuName;
            set => SetProperty(ref _cpuName, value);
        }

        private string _cpuCoreInfo = "";
        public string CpuCoreInfo
        {
            get => _cpuCoreInfo;
            set => SetProperty(ref _cpuCoreInfo, value);
        }

        private double _cpuUsage;
        public double CpuUsage
        {
            get => _cpuUsage;
            set => SetProperty(ref _cpuUsage, value);
        }

        private double _cpuTemperature;
        public double CpuTemperature
        {
            get => _cpuTemperature;
            set => SetProperty(ref _cpuTemperature, value);
        }

        private double _cpuClock;
        public double CpuClock
        {
            get => _cpuClock;
            set => SetProperty(ref _cpuClock, value);
        }

        // Task Manager Additional CPU Properties
        private double _cpuBaseSpeed;
        public double CpuBaseSpeed
        {
            get => _cpuBaseSpeed;
            set => SetProperty(ref _cpuBaseSpeed, value);
        }

        private int _cpuProcesses;
        public int CpuProcesses
        {
            get => _cpuProcesses;
            set => SetProperty(ref _cpuProcesses, value);
        }

        private int _cpuThreads;
        public int CpuThreads
        {
            get => _cpuThreads;
            set => SetProperty(ref _cpuThreads, value);
        }

        private int _cpuHandles;
        public int CpuHandles
        {
            get => _cpuHandles;
            set => SetProperty(ref _cpuHandles, value);
        }

        private string _cpuUptime = "0:00:00:00";
        public string CpuUptime
        {
            get => _cpuUptime;
            set => SetProperty(ref _cpuUptime, value);
        }

        private bool _cpuVirtualization;
        public bool CpuVirtualization
        {
            get => _cpuVirtualization;
            set => SetProperty(ref _cpuVirtualization, value);
        }

        private string _cpuL1Cache = "";
        public string CpuL1Cache
        {
            get => _cpuL1Cache;
            set => SetProperty(ref _cpuL1Cache, value);
        }

        private string _cpuL2Cache = "";
        public string CpuL2Cache
        {
            get => _cpuL2Cache;
            set => SetProperty(ref _cpuL2Cache, value);
        }

        private string _cpuL3Cache = "";
        public string CpuL3Cache
        {
            get => _cpuL3Cache;
            set => SetProperty(ref _cpuL3Cache, value);
        }

        private int _cpuSockets;
        public int CpuSockets
        {
            get => _cpuSockets;
            set => SetProperty(ref _cpuSockets, value);
        }

        private int _cpuLogicalProcessors;
        public int CpuLogicalProcessors
        {
            get => _cpuLogicalProcessors;
            set => SetProperty(ref _cpuLogicalProcessors, value);
        }

        // CPU Chart
        public SeriesCollection CpuChartSeries { get; set; }
        public ChartValues<double> CpuUsageValues { get; set; }

        // GPU Properties
        private string _gpuName = "Detecting...";
        public string GpuName
        {
            get => _gpuName;
            set => SetProperty(ref _gpuName, value);
        }

        private string _gpuMemoryInfo = "";
        public string GpuMemoryInfo
        {
            get => _gpuMemoryInfo;
            set => SetProperty(ref _gpuMemoryInfo, value);
        }

        private double _gpuUsage;
        public double GpuUsage
        {
            get => _gpuUsage;
            set => SetProperty(ref _gpuUsage, value);
        }

        private double _gpuTemperature;
        public double GpuTemperature
        {
            get => _gpuTemperature;
            set => SetProperty(ref _gpuTemperature, value);
        }

        private double _gpuClock;
        public double GpuClock
        {
            get => _gpuClock;
            set => SetProperty(ref _gpuClock, value);
        }

        private double _gpuMemoryUsed;
        public double GpuMemoryUsed
        {
            get => _gpuMemoryUsed;
            set => SetProperty(ref _gpuMemoryUsed, value);
        }

        private double _gpuMemoryTotal;
        public double GpuMemoryTotal
        {
            get => _gpuMemoryTotal;
            set => SetProperty(ref _gpuMemoryTotal, value);
        }

        private double _gpuMemoryPercent;
        public double GpuMemoryPercent
        {
            get => _gpuMemoryPercent;
            set => SetProperty(ref _gpuMemoryPercent, value);
        }

        // GPU Chart
        public SeriesCollection GpuChartSeries { get; set; }
        public ChartValues<double> GpuUsageValues { get; set; }

        // Memory Properties
        private double _ramTotal;
        public double RamTotal
        {
            get => _ramTotal;
            set => SetProperty(ref _ramTotal, value);
        }

        private double _ramUsed;
        public double RamUsed
        {
            get => _ramUsed;
            set => SetProperty(ref _ramUsed, value);
        }

        private double _ramAvailable;
        public double RamAvailable
        {
            get => _ramAvailable;
            set => SetProperty(ref _ramAvailable, value);
        }

        private double _ramUsagePercent;
        public double RamUsagePercent
        {
            get => _ramUsagePercent;
            set => SetProperty(ref _ramUsagePercent, value);
        }

        // Task Manager Additional Memory Properties
        private double _ramCommitted;
        public double RamCommitted
        {
            get => _ramCommitted;
            set => SetProperty(ref _ramCommitted, value);
        }

        private double _ramCommittedLimit;
        public double RamCommittedLimit
        {
            get => _ramCommittedLimit;
            set => SetProperty(ref _ramCommittedLimit, value);
        }

        private double _ramCached;
        public double RamCached
        {
            get => _ramCached;
            set => SetProperty(ref _ramCached, value);
        }

        private double _ramPagedPool;
        public double RamPagedPool
        {
            get => _ramPagedPool;
            set => SetProperty(ref _ramPagedPool, value);
        }

        private double _ramNonPagedPool;
        public double RamNonPagedPool
        {
            get => _ramNonPagedPool;
            set => SetProperty(ref _ramNonPagedPool, value);
        }

        private int _ramSpeed;
        public int RamSpeed
        {
            get => _ramSpeed;
            set => SetProperty(ref _ramSpeed, value);
        }

        private int _ramSlotsUsed;
        public int RamSlotsUsed
        {
            get => _ramSlotsUsed;
            set => SetProperty(ref _ramSlotsUsed, value);
        }

        private string _ramFormFactor = "";
        public string RamFormFactor
        {
            get => _ramFormFactor;
            set => SetProperty(ref _ramFormFactor, value);
        }

        private double _ramHardwareReserved;
        public double RamHardwareReserved
        {
            get => _ramHardwareReserved;
            set => SetProperty(ref _ramHardwareReserved, value);
        }

        private double _ramInUseCompressed;
        public double RamInUseCompressed
        {
            get => _ramInUseCompressed;
            set => SetProperty(ref _ramInUseCompressed, value);
        }

        // Storage
        public ObservableCollection<StorageInfo> Drives { get; } = new ObservableCollection<StorageInfo>();

        // Fans
        public ObservableCollection<FanInfo> Fans { get; } = new ObservableCollection<FanInfo>();

        private string _cpuFanRpm = "0";
        public string CpuFanRpm
        {
            get => _cpuFanRpm;
            set => SetProperty(ref _cpuFanRpm, value);
        }

        private string _gpuFanRpm = "0";
        public string GpuFanRpm
        {
            get => _gpuFanRpm;
            set => SetProperty(ref _gpuFanRpm, value);
        }

        private string _caseFanRpm = "0";
        public string CaseFanRpm
        {
            get => _caseFanRpm;
            set => SetProperty(ref _caseFanRpm, value);
        }

        // System Information Properties
        private string _pcName = "Loading...";
        public string PCName
        {
            get => _pcName;
            set => SetProperty(ref _pcName, value);
        }

        private string _osInfo = "Loading...";
        public string OSInfo
        {
            get => _osInfo;
            set => SetProperty(ref _osInfo, value);
        }

        private string _motherboardInfo = "Loading...";
        public string MotherboardInfo
        {
            get => _motherboardInfo;
            set => SetProperty(ref _motherboardInfo, value);
        }

        private string _ramDetails = "Loading...";
        public string RAMDetails
        {
            get => _ramDetails;
            set => SetProperty(ref _ramDetails, value);
        }

        private string _storageDetails = "Loading...";
        public string StorageDetails
        {
            get => _storageDetails;
            set => SetProperty(ref _storageDetails, value);
        }

        private string _biosVersion = "Loading...";
        public string BIOSVersion
        {
            get => _biosVersion;
            set => SetProperty(ref _biosVersion, value);
        }

        private string _cpuCache = "Loading...";
        public string CPUCache
        {
            get => _cpuCache;
            set => SetProperty(ref _cpuCache, value);
        }

        private string _networkAdapter = "Loading...";
        public string NetworkAdapter
        {
            get => _networkAdapter;
            set => SetProperty(ref _networkAdapter, value);
        }

        private string _cpuSocket = "Loading...";
        public string CPUSocket
        {
            get => _cpuSocket;
            set => SetProperty(ref _cpuSocket, value);
        }

        private string _gpuDriverVersion = "Loading...";
        public string GPUDriverVersion
        {
            get => _gpuDriverVersion;
            set => SetProperty(ref _gpuDriverVersion, value);
        }

        // Network Performance Properties
        private int _pingLatency;
        public int PingLatency
        {
            get => _pingLatency;
            set => SetProperty(ref _pingLatency, value);
        }

        private double _packetLoss;
        public double PacketLoss
        {
            get => _packetLoss;
            set => SetProperty(ref _packetLoss, value);
        }

        private string _connectionQuality = "Unknown";
        public string ConnectionQuality
        {
            get => _connectionQuality;
            set => SetProperty(ref _connectionQuality, value);
        }

        private string _networkTestStatus = "Ready";
        public string NetworkTestStatus
        {
            get => _networkTestStatus;
            set => SetProperty(ref _networkTestStatus, value);
        }

        private bool _isNetworkTestRunning;
        public bool IsNetworkTestRunning
        {
            get => _isNetworkTestRunning;
            set => SetProperty(ref _isNetworkTestRunning, value);
        }

        private double _downloadSpeed;
        public double DownloadSpeed
        {
            get => _downloadSpeed;
            set => SetProperty(ref _downloadSpeed, value);
        }

        private double _downloadSpeedKBps;
        public double DownloadSpeedKBps
        {
            get => _downloadSpeedKBps;
            set => SetProperty(ref _downloadSpeedKBps, value);
        }

        private double _uploadSpeed;
        public double UploadSpeed
        {
            get => _uploadSpeed;
            set => SetProperty(ref _uploadSpeed, value);
        }

        private double _uploadSpeedKBps;
        public double UploadSpeedKBps
        {
            get => _uploadSpeedKBps;
            set => SetProperty(ref _uploadSpeedKBps, value);
        }

        private double _adapterSpeed;
        public double AdapterSpeed
        {
            get => _adapterSpeed;
            set => SetProperty(ref _adapterSpeed, value);
        }

        // Task Manager Additional Network Properties
        private string _networkAdapterName = "";
        public string NetworkAdapterName
        {
            get => _networkAdapterName;
            set => SetProperty(ref _networkAdapterName, value);
        }

        private string _networkConnectionType = "";
        public string NetworkConnectionType
        {
            get => _networkConnectionType;
            set => SetProperty(ref _networkConnectionType, value);
        }

        private string _networkSSID = "";
        public string NetworkSSID
        {
            get => _networkSSID;
            set => SetProperty(ref _networkSSID, value);
        }

        private string _networkIPv4 = "";
        public string NetworkIPv4
        {
            get => _networkIPv4;
            set => SetProperty(ref _networkIPv4, value);
        }

        private string _networkIPv6 = "";
        public string NetworkIPv6
        {
            get => _networkIPv6;
            set => SetProperty(ref _networkIPv6, value);
        }

        private int _networkLinkSpeed;
        public int NetworkLinkSpeed
        {
            get => _networkLinkSpeed;
            set => SetProperty(ref _networkLinkSpeed, value);
        }

        private int _networkSignalStrength;
        public int NetworkSignalStrength
        {
            get => _networkSignalStrength;
            set => SetProperty(ref _networkSignalStrength, value);
        }

        private double _networkSendThroughput;
        public double NetworkSendThroughput
        {
            get => _networkSendThroughput;
            set => SetProperty(ref _networkSendThroughput, value);
        }

        private double _networkReceiveThroughput;
        public double NetworkReceiveThroughput
        {
            get => _networkReceiveThroughput;
            set => SetProperty(ref _networkReceiveThroughput, value);
        }

        // Cooling System Help Properties
        private bool _isRunningAsAdmin;
        public bool IsRunningAsAdmin
        {
            get => _isRunningAsAdmin;
            set => SetProperty(ref _isRunningAsAdmin, value);
        }

        private bool _motherboardSupportsMonitoring;
        public bool MotherboardSupportsMonitoring
        {
            get => _motherboardSupportsMonitoring;
            set => SetProperty(ref _motherboardSupportsMonitoring, value);
        }

        private string _motherboardCompatibilityMessage = "";
        public string MotherboardCompatibilityMessage
        {
            get => _motherboardCompatibilityMessage;
            set => SetProperty(ref _motherboardCompatibilityMessage, value);
        }

        private bool _sensorsAreWorking;
        public bool SensorsAreWorking
        {
            get => _sensorsAreWorking;
            set => SetProperty(ref _sensorsAreWorking, value);
        }

        // Commands
        public ICommand RunNetworkTestCommand { get; }
        public ICommand RestartAsAdminCommand { get; }

        public HardwareViewModel()
        {
            _hardwareService = new HardwareMonitorService();
            _hardwareService.Initialize();

            _networkService = new NetworkPerformanceService();

            // Initialize commands
            RunNetworkTestCommand = new RelayCommand(async (param) => await RunNetworkTest());
            RestartAsAdminCommand = new RelayCommand((object? p) => RestartAsAdmin(p));

            // Check administrator privileges
            CheckAdministratorPrivileges();

            // Check motherboard compatibility
            CheckMotherboardCompatibility();

            // Initialize charts
            CpuUsageValues = new ChartValues<double>();
            CpuChartSeries = new SeriesCollection
            {
                new LineSeries
                {
                    Title = "CPU Usage",
                    Values = CpuUsageValues,
                    PointGeometry = null,
                    Fill = System.Windows.Media.Brushes.Transparent,
                    Stroke = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(99, 102, 241)), // Accent color
                    StrokeThickness = 2,
                    LineSmoothness = 0.5
                }
            };

            GpuUsageValues = new ChartValues<double>();
            GpuChartSeries = new SeriesCollection
            {
                new LineSeries
                {
                    Title = "GPU Usage",
                    Values = GpuUsageValues,
                    PointGeometry = null,
                    Fill = System.Windows.Media.Brushes.Transparent,
                    Stroke = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(16, 185, 129)), // Success green
                    StrokeThickness = 2,
                    LineSmoothness = 0.5
                }
            };

            // Initial update
            UpdateHardwareInfo();

            // Load detailed system information (one-time load)
            LoadSystemInfo();

            // Setup timer for real-time updates (every 2 seconds for smooth performance)
            _updateTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromSeconds(2) // Reduced from 1s for better performance
            };
            _updateTimer.Tick += (s, e) => UpdateHardwareInfo();
            _updateTimer.Start();
        }

        private void LoadSystemInfo()
        {
            try
            {
                var sysInfo = _hardwareService.GetDetailedSystemInfo();

                PCName = sysInfo.PCName;

                // Format OS info with build number
                if (!string.IsNullOrEmpty(sysInfo.OSBuildNumber))
                    OSInfo = $"{sysInfo.OSName} Build {sysInfo.OSBuildNumber} ({sysInfo.OSArchitecture})";
                else
                    OSInfo = $"{sysInfo.OSName} ({sysInfo.OSArchitecture})";

                MotherboardInfo = $"{sysInfo.MotherboardManufacturer} {sysInfo.MotherboardProduct}";
                BIOSVersion = sysInfo.BIOSVersion;

                // Format RAM details with slot info
                if (sysInfo.RAMModules.Count > 0)
                {
                    var ramInfo = string.Join(" + ", sysInfo.RAMModules);
                    if (sysInfo.RAMSlotsTotal > 0)
                        RAMDetails = $"{ramInfo} ({sysInfo.RAMSlotsUsed}/{sysInfo.RAMSlotsTotal} Slots)";
                    else
                        RAMDetails = ramInfo;
                }
                else
                {
                    RAMDetails = $"{sysInfo.TotalPhysicalMemoryGB:F0} GB Total";
                }

                // Format storage details
                if (sysInfo.StorageDevices.Count > 0)
                {
                    StorageDetails = string.Join(" | ", sysInfo.StorageDevices);
                }
                else
                {
                    StorageDetails = "No storage information available";
                }

                // Set CPU Cache, Socket, GPU Driver, and Network Adapter
                CPUCache = sysInfo.CPUCache;
                CPUSocket = sysInfo.CPUSocket;
                NetworkAdapter = sysInfo.NetworkAdapter;
                GPUDriverVersion = sysInfo.GPUDriverVersion;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading system info: {ex.Message}");
                PCName = "Unknown";
                OSInfo = "Unknown";
                MotherboardInfo = "Unknown";
                RAMDetails = "Unknown";
                StorageDetails = "Unknown";
                BIOSVersion = "Unknown";
                CPUCache = "Unknown";
                CPUSocket = "Unknown";
                NetworkAdapter = "Unknown";
                GPUDriverVersion = "Unknown";
            }
        }

        private void UpdateHardwareInfo()
        {
            try
            {
                // Update CPU
                var cpuInfo = _hardwareService.GetCpuInfo();
                CpuName = cpuInfo.Name;
                CpuCoreInfo = $"{cpuInfo.CoreCount} Cores / {cpuInfo.ThreadCount} Threads";
                CpuUsage = Math.Round(cpuInfo.Usage, 1);
                CpuTemperature = Math.Round(cpuInfo.Temperature, 0);
                CpuClock = Math.Round(cpuInfo.ClockSpeed / 1000.0, 1); // Convert MHz to GHz

                // Update CPU Task Manager properties
                CpuBaseSpeed = Math.Round(cpuInfo.BaseSpeed, 1);
                CpuProcesses = cpuInfo.Processes;
                CpuThreads = cpuInfo.Threads;
                CpuHandles = cpuInfo.Handles;
                CpuUptime = cpuInfo.Uptime;
                CpuVirtualization = cpuInfo.VirtualizationEnabled;
                CpuL1Cache = cpuInfo.L1Cache;
                CpuL2Cache = cpuInfo.L2Cache;
                CpuL3Cache = cpuInfo.L3Cache;
                CpuSockets = cpuInfo.Sockets;
                CpuLogicalProcessors = cpuInfo.LogicalProcessors;

                // Update CPU chart
                CpuUsageValues.Add(CpuUsage);
                if (CpuUsageValues.Count > MaxDataPoints)
                    CpuUsageValues.RemoveAt(0);

                // Update GPU
                var gpuInfo = _hardwareService.GetGpuInfo();
                GpuName = gpuInfo.Name;
                GpuMemoryInfo = $"{Math.Round(gpuInfo.MemoryTotal, 0)}GB GDDR";
                GpuUsage = Math.Round(gpuInfo.Usage, 1);
                GpuTemperature = Math.Round(gpuInfo.Temperature, 0);
                GpuClock = Math.Round(gpuInfo.ClockSpeed / 1000.0, 1); // Convert MHz to GHz
                GpuMemoryUsed = Math.Round(gpuInfo.MemoryUsed, 1);
                GpuMemoryTotal = Math.Round(gpuInfo.MemoryTotal, 1);
                GpuMemoryPercent = Math.Round(gpuInfo.MemoryUsagePercent, 1);

                // Update GPU chart
                GpuUsageValues.Add(GpuUsage);
                if (GpuUsageValues.Count > MaxDataPoints)
                    GpuUsageValues.RemoveAt(0);

                // Update RAM
                var memoryInfo = _hardwareService.GetMemoryInfo();
                RamTotal = Math.Round(memoryInfo.TotalGB, 0);
                RamUsed = Math.Round(memoryInfo.UsedGB, 1);
                RamAvailable = Math.Round(memoryInfo.AvailableGB, 1);
                RamUsagePercent = Math.Round(memoryInfo.UsagePercent, 0);

                // Update RAM Task Manager properties
                RamCommitted = Math.Round(memoryInfo.CommittedGB, 1);
                RamCommittedLimit = Math.Round(memoryInfo.CommittedLimitGB, 1);
                RamCached = Math.Round(memoryInfo.CachedGB, 1);
                RamPagedPool = Math.Round(memoryInfo.PagedPoolGB, 2);
                RamNonPagedPool = Math.Round(memoryInfo.NonPagedPoolGB, 2);
                RamSpeed = memoryInfo.SpeedMHz;
                RamSlotsUsed = memoryInfo.SlotsUsed;
                RamFormFactor = memoryInfo.FormFactor;
                RamHardwareReserved = Math.Round(memoryInfo.HardwareReservedGB, 1);
                RamInUseCompressed = Math.Round(memoryInfo.InUseCompressedGB, 1);

                // Update Storage (only once or less frequently)
                if (Drives.Count == 0)
                {
                    var drives = _hardwareService.GetStorageInfo();
                    foreach (var drive in drives)
                    {
                        Drives.Add(drive);
                    }
                }

                // Update Fans
                var fans = _hardwareService.GetFanInfo();

                // Find specific fans
                var cpuFan = fans.Find(f => f.Name.ToLower().Contains("cpu"));
                var gpuFan = fans.Find(f => f.Name.ToLower().Contains("gpu"));
                var caseFans = fans.FindAll(f => !f.Name.ToLower().Contains("cpu") && !f.Name.ToLower().Contains("gpu"));

                CpuFanRpm = cpuFan != null && cpuFan.RPM > 0 ? $"{Math.Round(cpuFan.RPM, 0)} RPM" : "Not Available";
                GpuFanRpm = gpuFan != null && gpuFan.RPM > 0 ? $"{Math.Round(gpuFan.RPM, 0)} RPM" : "Not Available";
                CaseFanRpm = caseFans.Count > 0 && caseFans[0].RPM > 0 ? $"{Math.Round(caseFans[0].RPM, 0)} RPM" : "Not Available";

                // Check if any sensors are actually working (hide help section when sensors work)
                SensorsAreWorking = !CpuFanRpm.Contains("Not Available") ||
                                    !GpuFanRpm.Contains("Not Available") ||
                                    !CaseFanRpm.Contains("Not Available");

                // Update Network Bandwidth
                var bandwidth = _networkService.GetCurrentBandwidth();
                DownloadSpeed = Math.Round(bandwidth.DownloadSpeed, 3);
                UploadSpeed = Math.Round(bandwidth.UploadSpeed, 3);
                DownloadSpeedKBps = Math.Round(bandwidth.DownloadSpeed * 1024.0, 0);
                UploadSpeedKBps = Math.Round(bandwidth.UploadSpeed * 1024.0, 0);
                AdapterSpeed = Math.Round(bandwidth.AdapterSpeed, 0);

                // Update Network Task Manager properties
                var networkInfo = _hardwareService.GetNetworkInfo();
                NetworkAdapterName = networkInfo.AdapterName;
                NetworkConnectionType = networkInfo.ConnectionType;
                NetworkSSID = networkInfo.SSID;
                NetworkIPv4 = networkInfo.IPv4Address;
                NetworkIPv6 = networkInfo.IPv6Address;
                NetworkLinkSpeed = networkInfo.LinkSpeedMbps;
                NetworkSignalStrength = networkInfo.SignalStrength;
                NetworkSendThroughput = Math.Round(networkInfo.SendThroughputMbps, 2);
                NetworkReceiveThroughput = Math.Round(networkInfo.ReceiveThroughputMbps, 2);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Hardware monitoring error: {ex.Message}");
            }
        }

        private async System.Threading.Tasks.Task RunNetworkTest()
        {
            if (IsNetworkTestRunning)
                return;

            IsNetworkTestRunning = true;
            NetworkTestStatus = "Running test...";

            try
            {
                var result = await _networkService.RunNetworkTest();

                PingLatency = result.PingLatency;
                PacketLoss = result.PacketLoss;
                ConnectionQuality = result.ConnectionQuality;
                NetworkTestStatus = result.Status;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Network test error: {ex.Message}");
                NetworkTestStatus = "Test failed";
                ConnectionQuality = "Error";
            }
            finally
            {
                IsNetworkTestRunning = false;
            }
        }

        private void CheckAdministratorPrivileges()
        {
            try
            {
                var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
                var principal = new System.Security.Principal.WindowsPrincipal(identity);
                IsRunningAsAdmin = principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch
            {
                IsRunningAsAdmin = false;
            }
        }

        private void CheckMotherboardCompatibility()
        {
            try
            {
                // Get the motherboard info from the already-loaded system info
                var motherboardModel = MotherboardInfo;

                // List of known compatible chipsets/manufacturers
                var knownCompatible = new[] {
                    "ASUS", "ASRock", "MSI", "Gigabyte", "EVGA", "Intel", "AMD",
                    "Z790", "Z690", "Z590", "Z490", "B760", "B660", "B560", "B550", "X670", "X570", "X470"
                };

                // List of known problematic brands/types
                var knownProblematic = new[] {
                    "Dell", "HP", "Lenovo", "Acer", "Apple", "Surface"
                };

                var lowerMB = motherboardModel.ToLower();

                // Check if it's a known problematic brand
                if (knownProblematic.Any(brand => lowerMB.Contains(brand.ToLower())))
                {
                    MotherboardSupportsMonitoring = false;
                    MotherboardCompatibilityMessage = $"⚠️ {motherboardModel.Split(' ')[0]} systems often have limited sensor access. Running as Administrator may help, but some models may not support full monitoring.";
                }
                // Check if it's a known compatible chipset/manufacturer
                else if (knownCompatible.Any(chip => lowerMB.Contains(chip.ToLower())))
                {
                    MotherboardSupportsMonitoring = true;
                    MotherboardCompatibilityMessage = $"✓ {motherboardModel} typically supports hardware monitoring. If sensors are unavailable, try running as Administrator.";
                }
                // Unknown - give general guidance
                else
                {
                    MotherboardSupportsMonitoring = true; // Assume compatible unless proven otherwise
                    MotherboardCompatibilityMessage = $"❓ {motherboardModel} - Sensor support depends on your specific model. Try running as Administrator if sensors are unavailable.";
                }
            }
            catch
            {
                MotherboardSupportsMonitoring = true;
                MotherboardCompatibilityMessage = "Unable to determine motherboard compatibility. Try running as Administrator if sensors are unavailable.";
            }
        }

        private void RestartAsAdmin(object? parameter)
        {
            try
            {
                var processInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? "",
                    UseShellExecute = true,
                    Verb = "runas" // This triggers the UAC prompt
                };

                System.Diagnostics.Process.Start(processInfo);
                System.Windows.Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to restart as admin: {ex.Message}");
            }
        }

        /// <summary>
        /// Pauses hardware monitoring when the view is not active (tab lifecycle management)
        /// </summary>
        public void PauseMonitoring()
        {
            _updateTimer?.Stop();
            System.Diagnostics.Debug.WriteLine("HardwareViewModel: Monitoring paused");
        }

        /// <summary>
        /// Resumes hardware monitoring when the view becomes active
        /// </summary>
        public void ResumeMonitoring()
        {
            if (_updateTimer != null && !_updateTimer.IsEnabled)
            {
                UpdateHardwareInfo(); // Immediate update when resuming
                _updateTimer.Start();
                System.Diagnostics.Debug.WriteLine("HardwareViewModel: Monitoring resumed");
            }
        }

        /// <summary>
        /// Gets whether monitoring is currently active
        /// </summary>
        public bool IsMonitoringActive => _updateTimer?.IsEnabled ?? false;

        public void Dispose()
        {
            _updateTimer?.Stop();
            _hardwareService?.Dispose();
        }
    }
}
