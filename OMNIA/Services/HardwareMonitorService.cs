using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using LibreHardwareMonitor.Hardware;
using OMNIA.Models;

namespace OMNIA.Services
{
    public class HardwareMonitorService : IDisposable
    {
        private readonly Computer _computer;
        private bool _isInitialized = false;
        private bool _disposed = false;

        // Cached values for expensive operations
        private DateTime _lastSlowUpdateTime = DateTime.MinValue;
        private readonly TimeSpan _slowUpdateInterval = TimeSpan.FromSeconds(5); // Update slow-changing values every 5 seconds

        private double _cachedCpuBaseSpeed = 0;
        private int _cachedCpuSockets = 0;
        private string _cachedCpuL1Cache = "";
        private string _cachedCpuL2Cache = "";
        private string _cachedCpuL3Cache = "";
        private bool _cachedCpuVirtualization = false;

        private int _cachedProcesses = 0;
        private int _cachedThreads = 0;
        private int _cachedHandles = 0;
        private string _cachedUptime = "";

        private DateTime _lastMemorySlowUpdateTime = DateTime.MinValue;
        private int _cachedRamSpeed = 0;
        private int _cachedRamSlotsUsed = 0;
        private string _cachedRamFormFactor = "";

        private DateTime _lastNetworkUpdateTime = DateTime.MinValue;
        private NetworkInfo _cachedNetworkInfo = new NetworkInfo();

        public HardwareMonitorService()
        {
            _computer = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true,
                IsMemoryEnabled = true,
                IsMotherboardEnabled = true,
                IsControllerEnabled = true,
                IsNetworkEnabled = false,
                IsStorageEnabled = true
            };
        }

        public void Initialize()
        {
            if (!_isInitialized)
            {
                _computer.Open();
                _isInitialized = true;
            }
        }

        public CpuInfo GetCpuInfo()
        {
            if (!_isInitialized) Initialize();

            var cpuInfo = new CpuInfo();
            var cpuHardware = _computer.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Cpu);

            if (cpuHardware != null)
            {
                cpuHardware.Update();

                cpuInfo.Name = cpuHardware.Name;

                // Get CPU usage
                var totalLoad = cpuHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Load && s.Name == "CPU Total");
                cpuInfo.Usage = totalLoad?.Value ?? 0;

                // Get CPU temperature (average of cores or package temp)
                var packageTemp = cpuHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Temperature && s.Name.Contains("Package"));
                var coreTemps = cpuHardware.Sensors.Where(s => s.SensorType == SensorType.Temperature && s.Name.Contains("Core")).ToList();

                if (packageTemp != null)
                {
                    cpuInfo.Temperature = packageTemp.Value ?? 0;
                }
                else if (coreTemps.Any())
                {
                    cpuInfo.Temperature = coreTemps.Average(t => t.Value ?? 0);
                }

                // Get CPU clock speed
                var clock = cpuHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Clock && s.Name.Contains("Core #1"));
                cpuInfo.ClockSpeed = clock?.Value ?? 0;

                // Count cores and threads
                var coreCount = cpuHardware.Sensors.Count(s => s.SensorType == SensorType.Load && s.Name.StartsWith("CPU Core #"));
                cpuInfo.CoreCount = coreCount > 0 ? coreCount : Environment.ProcessorCount / 2;
                cpuInfo.ThreadCount = Environment.ProcessorCount;
                cpuInfo.LogicalProcessors = Environment.ProcessorCount;
            }

            // Get additional CPU details via WMI (CACHED - only update every 5 seconds)
            var now = DateTime.Now;
            if ((now - _lastSlowUpdateTime) >= _slowUpdateInterval)
            {
                try
                {
                    // WMI queries for static CPU info (only run every 5 seconds)
                    using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor"))
                    {
                        foreach (var obj in searcher.Get())
                        {
                            _cachedCpuBaseSpeed = Convert.ToDouble(obj["MaxClockSpeed"]) / 1000.0;
                            _cachedCpuSockets = Convert.ToInt32(obj["SocketDesignation"] != null ? 1 : 1);
                            _cachedCpuL2Cache = $"{Convert.ToInt32(obj["L2CacheSize"]) / 1024.0:F1} MB";
                            _cachedCpuL3Cache = $"{Convert.ToInt32(obj["L3CacheSize"]) / 1024.0:F1} MB";

                            var virtualization = obj["VirtualizationFirmwareEnabled"];
                            _cachedCpuVirtualization = virtualization != null && Convert.ToBoolean(virtualization);
                            break;
                        }
                    }

                    _cachedCpuL1Cache = $"{cpuInfo.CoreCount * 64} KB";

                    // Get process/thread/handle counts (expensive operation - only every 5 seconds)
                    var processes = System.Diagnostics.Process.GetProcesses();
                    _cachedProcesses = processes.Length;
                    _cachedThreads = processes.Sum(p => { try { return p.Threads.Count; } catch { return 0; } });
                    _cachedHandles = processes.Sum(p => { try { return (int)p.HandleCount; } catch { return 0; } });

                    // Get system uptime
                    using (var uptime = new System.Diagnostics.PerformanceCounter("System", "System Up Time"))
                    {
                        uptime.NextValue();
                        var uptimeSeconds = uptime.NextValue();
                        var ts = TimeSpan.FromSeconds(uptimeSeconds);
                        _cachedUptime = $"{ts.Days}:{ts.Hours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
                    }

                    _lastSlowUpdateTime = now;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error getting detailed CPU info: {ex.Message}");
                }
            }

            // Use cached values
            cpuInfo.BaseSpeed = _cachedCpuBaseSpeed;
            cpuInfo.Sockets = _cachedCpuSockets;
            cpuInfo.L1Cache = _cachedCpuL1Cache;
            cpuInfo.L2Cache = _cachedCpuL2Cache;
            cpuInfo.L3Cache = _cachedCpuL3Cache;
            cpuInfo.VirtualizationEnabled = _cachedCpuVirtualization;
            cpuInfo.Processes = _cachedProcesses;
            cpuInfo.Threads = _cachedThreads;
            cpuInfo.Handles = _cachedHandles;
            cpuInfo.Uptime = _cachedUptime;

            return cpuInfo;
        }

        public GpuInfo GetGpuInfo()
        {
            if (!_isInitialized) Initialize();

            var gpuInfo = new GpuInfo();
            var gpuHardware = _computer.Hardware.FirstOrDefault(h =>
                h.HardwareType == HardwareType.GpuNvidia ||
                h.HardwareType == HardwareType.GpuAmd ||
                h.HardwareType == HardwareType.GpuIntel);

            if (gpuHardware != null)
            {
                gpuHardware.Update();

                gpuInfo.Name = gpuHardware.Name;

                // GPU Usage
                var coreLoad = gpuHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Load && s.Name.Contains("GPU Core"));
                gpuInfo.Usage = coreLoad?.Value ?? 0;

                // GPU Temperature
                var temp = gpuHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Temperature && s.Name.Contains("GPU Core"));
                gpuInfo.Temperature = temp?.Value ?? 0;

                // GPU Clock
                var clock = gpuHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Clock && s.Name.Contains("GPU Core"));
                gpuInfo.ClockSpeed = clock?.Value ?? 0;

                // GPU Memory
                var memoryUsed = gpuHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.SmallData && s.Name.Contains("GPU Memory Used"));
                var memoryTotal = gpuHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.SmallData && s.Name.Contains("GPU Memory Total"));

                gpuInfo.MemoryUsed = memoryUsed?.Value ?? 0;
                gpuInfo.MemoryTotal = memoryTotal?.Value ?? 0;

                // If memory data not available via SmallData, try Load percentage
                if (gpuInfo.MemoryTotal == 0)
                {
                    var memoryLoad = gpuHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Load && s.Name.Contains("GPU Memory"));
                    if (memoryLoad != null)
                    {
                        // Estimate based on common GPU memory sizes
                        gpuInfo.MemoryTotal = 16; // Default assumption, will be overridden if we can detect
                        gpuInfo.MemoryUsed = (gpuInfo.MemoryTotal * (memoryLoad.Value ?? 0)) / 100.0;
                    }
                }
            }

            return gpuInfo;
        }

        public MemoryInfo GetMemoryInfo()
        {
            if (!_isInitialized) Initialize();

            var memoryInfo = new MemoryInfo();
            var memoryHardware = _computer.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Memory);

            if (memoryHardware != null)
            {
                memoryHardware.Update();

                var memoryUsed = memoryHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Data && s.Name == "Memory Used");
                var memoryAvailable = memoryHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Data && s.Name == "Memory Available");
                var memoryLoad = memoryHardware.Sensors.FirstOrDefault(s => s.SensorType == SensorType.Load && s.Name == "Memory");

                memoryInfo.UsedGB = memoryUsed?.Value ?? 0;
                memoryInfo.AvailableGB = memoryAvailable?.Value ?? 0;
                memoryInfo.TotalGB = memoryInfo.UsedGB + memoryInfo.AvailableGB;
                memoryInfo.UsagePercent = memoryLoad?.Value ?? 0;
            }

            // Get additional memory details via Performance Counters (still fast enough to run every second)
            try
            {
                // Get committed memory
                using (var committedBytes = new System.Diagnostics.PerformanceCounter("Memory", "Committed Bytes"))
                {
                    memoryInfo.CommittedGB = committedBytes.NextValue() / (1024.0 * 1024.0 * 1024.0);
                }

                using (var commitLimit = new System.Diagnostics.PerformanceCounter("Memory", "Commit Limit"))
                {
                    memoryInfo.CommittedLimitGB = commitLimit.NextValue() / (1024.0 * 1024.0 * 1024.0);
                }

                // Get cached memory
                using (var cacheBytes = new System.Diagnostics.PerformanceCounter("Memory", "Cache Bytes"))
                {
                    memoryInfo.CachedGB = cacheBytes.NextValue() / (1024.0 * 1024.0 * 1024.0);
                }

                // Get paged and non-paged pool
                using (var pagedPool = new System.Diagnostics.PerformanceCounter("Memory", "Pool Paged Bytes"))
                {
                    memoryInfo.PagedPoolGB = pagedPool.NextValue() / (1024.0 * 1024.0 * 1024.0);
                }

                using (var nonPagedPool = new System.Diagnostics.PerformanceCounter("Memory", "Pool Nonpaged Bytes"))
                {
                    memoryInfo.NonPagedPoolGB = nonPagedPool.NextValue() / (1024.0 * 1024.0 * 1024.0);
                }

                // Estimate hardware reserved (simplified)
                memoryInfo.HardwareReservedGB = Math.Max(0, memoryInfo.TotalGB - (memoryInfo.UsedGB + memoryInfo.AvailableGB));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting memory counters: {ex.Message}");
            }

            // Get RAM speed and form factor from WMI (CACHED - static values, only update every 5 seconds)
            var memNow = DateTime.Now;
            if ((memNow - _lastMemorySlowUpdateTime) >= _slowUpdateInterval)
            {
                try
                {
                    using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory"))
                    {
                        var first = true;
                        var slotsUsed = 0;
                        foreach (var obj in searcher.Get())
                        {
                            if (first)
                            {
                                _cachedRamSpeed = Convert.ToInt32(obj["Speed"]);
                                var formFactor = Convert.ToInt32(obj["FormFactor"]);
                                _cachedRamFormFactor = formFactor == 12 ? "DIMM" : formFactor == 13 ? "SODIMM" : "Unknown";
                                first = false;
                            }
                            slotsUsed++;
                        }
                        _cachedRamSlotsUsed = slotsUsed;
                    }

                    _lastMemorySlowUpdateTime = memNow;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error getting RAM details: {ex.Message}");
                }
            }

            // Use cached values
            memoryInfo.SpeedMHz = _cachedRamSpeed;
            memoryInfo.SlotsUsed = _cachedRamSlotsUsed;
            memoryInfo.FormFactor = _cachedRamFormFactor;

            return memoryInfo;
        }

        public List<StorageInfo> GetStorageInfo()
        {
            var storageList = new List<StorageInfo>();

            foreach (var drive in System.IO.DriveInfo.GetDrives())
            {
                if (drive.IsReady && drive.DriveType == System.IO.DriveType.Fixed)
                {
                    var storage = new StorageInfo
                    {
                        Name = string.IsNullOrEmpty(drive.VolumeLabel) ? $"{drive.Name} Drive" : drive.VolumeLabel,
                        DriveLetter = drive.Name.TrimEnd('\\'),
                        TotalGB = drive.TotalSize / (1024.0 * 1024.0 * 1024.0),
                        FreeGB = drive.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0),
                        DriveType = drive.DriveFormat
                    };
                    storage.UsedGB = storage.TotalGB - storage.FreeGB;
                    storage.UsagePercent = (storage.UsedGB / storage.TotalGB) * 100.0;
                    storageList.Add(storage);
                }
            }

            return storageList;
        }

        public List<FanInfo> GetFanInfo()
        {
            if (!_isInitialized) Initialize();

            var fans = new List<FanInfo>();

            foreach (var hardware in _computer.Hardware)
            {
                hardware.Update();

                var fanSensors = hardware.Sensors.Where(s => s.SensorType == SensorType.Fan);
                foreach (var fan in fanSensors)
                {
                    fans.Add(new FanInfo
                    {
                        Name = fan.Name,
                        RPM = fan.Value ?? 0
                    });
                }
            }

            return fans;
        }

        public NetworkInfo GetNetworkInfo()
        {
            // Cache network info - only update every 5 seconds (network details don't change frequently)
            var netNow = DateTime.Now;
            if ((netNow - _lastNetworkUpdateTime) >= _slowUpdateInterval)
            {
                try
                {
                    // Get active network adapter
                    var activeAdapter = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                        .FirstOrDefault(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up &&
                                           n.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback &&
                                           n.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Tunnel);

                    if (activeAdapter != null)
                    {
                        _cachedNetworkInfo.AdapterName = activeAdapter.Name;
                        _cachedNetworkInfo.ConnectionType = activeAdapter.NetworkInterfaceType.ToString();
                        _cachedNetworkInfo.LinkSpeedMbps = (int)(activeAdapter.Speed / 1_000_000);

                        // Get IP addresses
                        var properties = activeAdapter.GetIPProperties();
                        var ipv4 = properties.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                        var ipv6 = properties.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6);

                        _cachedNetworkInfo.IPv4Address = ipv4?.Address.ToString() ?? "N/A";
                        _cachedNetworkInfo.IPv6Address = ipv6?.Address.ToString() ?? "N/A";

                        // Try to get SSID for Wi-Fi connections
                        if (activeAdapter.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211)
                        {
                            try
                            {
                                using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapter WHERE NetConnectionID = '" + activeAdapter.Name + "'"))
                                {
                                    foreach (var obj in searcher.Get())
                                    {
                                        var adapterId = obj["DeviceID"]?.ToString();
                                        if (!string.IsNullOrEmpty(adapterId))
                                        {
                                            using (var configSearcher = new ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapterConfiguration WHERE Index = " + adapterId))
                                            {
                                                foreach (var config in configSearcher.Get())
                                                {
                                                    _cachedNetworkInfo.SSID = config["ServiceName"]?.ToString() ?? "Connected";
                                                }
                                            }
                                        }
                                    }
                                }

                                // Estimate signal strength (simplified - would need native Wi-Fi API for accurate data)
                                _cachedNetworkInfo.SignalStrength = 75; // Placeholder
                            }
                            catch
                            {
                                _cachedNetworkInfo.SSID = "Connected";
                                _cachedNetworkInfo.SignalStrength = 0;
                            }
                        }
                        else
                        {
                            _cachedNetworkInfo.SSID = "N/A (Ethernet)";
                            _cachedNetworkInfo.SignalStrength = 100; // Wired connection
                        }
                    }

                    _lastNetworkUpdateTime = netNow;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error getting network info: {ex.Message}");
                }
            }

            return _cachedNetworkInfo;
        }

        public SystemInfo GetDetailedSystemInfo()
        {
            var systemInfo = new SystemInfo();

            try
            {
                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystem"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        systemInfo.PCName = obj["Name"]?.ToString() ?? "Unknown";
                        systemInfo.Manufacturer = obj["Manufacturer"]?.ToString() ?? "Unknown";
                        systemInfo.Model = obj["Model"]?.ToString() ?? "Unknown";
                        systemInfo.TotalPhysicalMemoryGB = Convert.ToDouble(obj["TotalPhysicalMemory"]) / (1024 * 1024 * 1024);
                    }
                }

                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        systemInfo.OSName = obj["Caption"]?.ToString() ?? "Windows";
                        systemInfo.OSVersion = obj["Version"]?.ToString() ?? "";
                        systemInfo.OSArchitecture = obj["OSArchitecture"]?.ToString() ?? "64-bit";
                        systemInfo.OSBuildNumber = obj["BuildNumber"]?.ToString() ?? "";
                    }
                }

                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_BaseBoard"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        systemInfo.MotherboardManufacturer = obj["Manufacturer"]?.ToString() ?? "Unknown";
                        systemInfo.MotherboardProduct = obj["Product"]?.ToString() ?? "Unknown";
                    }
                }

                var ramModules = new List<string>();
                int ramSlotsUsed = 0;
                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        ramSlotsUsed++;
                        var manufacturer = obj["Manufacturer"]?.ToString()?.Trim() ?? "Unknown";
                        var capacity = Convert.ToDouble(obj["Capacity"]) / (1024 * 1024 * 1024);
                        var speed = obj["Speed"]?.ToString() ?? "Unknown";
                        var memoryType = obj["MemoryType"]?.ToString() ?? "";
                        var smbiosMemoryType = obj["SMBIOSMemoryType"]?.ToString() ?? "";

                        // Determine DDR type
                        string ddrType = "Unknown";
                        if (smbiosMemoryType == "26") ddrType = "DDR4";
                        else if (smbiosMemoryType == "34") ddrType = "DDR5";
                        else if (smbiosMemoryType == "24") ddrType = "DDR3";
                        else if (smbiosMemoryType == "21") ddrType = "DDR2";

                        ramModules.Add($"{manufacturer} {capacity:F0}GB {ddrType} {speed}MHz");
                    }
                }
                systemInfo.RAMModules = ramModules;
                systemInfo.RAMSlotsUsed = ramSlotsUsed;

                // Get total RAM slots from motherboard
                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemoryArray"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        systemInfo.RAMSlotsTotal = Convert.ToInt32(obj["MemoryDevices"]);
                        break;
                    }
                }

                var storageDevices = new List<string>();
                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        var model = obj["Model"]?.ToString() ?? "Unknown Drive";
                        var size = Convert.ToDouble(obj["Size"]) / (1024 * 1024 * 1024);
                        var interfaceType = obj["InterfaceType"]?.ToString() ?? "";
                        storageDevices.Add($"{model} ({size:F0}GB {interfaceType})");
                    }
                }
                systemInfo.StorageDevices = storageDevices;

                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_BIOS"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        systemInfo.BIOSVersion = obj["SMBIOSBIOSVersion"]?.ToString() ?? "Unknown";
                    }
                }

                // Get CPU Cache, Socket, and other CPU information
                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_Processor"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        var l2Cache = obj["L2CacheSize"]?.ToString() ?? "0";
                        var l3Cache = obj["L3CacheSize"]?.ToString() ?? "0";
                        var maxClock = obj["MaxClockSpeed"]?.ToString() ?? "0";
                        var socket = obj["SocketDesignation"]?.ToString() ?? "Unknown";

                        systemInfo.CPUMaxClockSpeed = Convert.ToInt32(maxClock);
                        systemInfo.CPUSocket = socket;

                        int l2 = Convert.ToInt32(l2Cache) / 1024; // Convert KB to MB
                        int l3 = Convert.ToInt32(l3Cache) / 1024; // Convert KB to MB

                        if (l2 > 0 && l3 > 0)
                            systemInfo.CPUCache = $"{l2}MB L2, {l3}MB L3";
                        else if (l2 > 0)
                            systemInfo.CPUCache = $"{l2}MB L2";
                        else if (l3 > 0)
                            systemInfo.CPUCache = $"{l3}MB L3";
                        else
                            systemInfo.CPUCache = "Unknown";
                        break;
                    }
                }

                // Get GPU Driver Version
                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_VideoController"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        var name = obj["Name"]?.ToString() ?? "";
                        if ((name.Contains("NVIDIA") || name.Contains("AMD") || name.Contains("Intel")) && !name.Contains("Microsoft"))
                        {
                            systemInfo.GPUDriverVersion = obj["DriverVersion"]?.ToString() ?? "Unknown";
                            break;
                        }
                    }
                }

                // Get active network adapter
                using (var searcher = new System.Management.ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapter WHERE NetConnectionStatus=2"))
                {
                    foreach (var obj in searcher.Get())
                    {
                        var name = obj["Name"]?.ToString() ?? "";
                        var speed = obj["Speed"]?.ToString() ?? "0";

                        if (!string.IsNullOrEmpty(name) && !name.Contains("Virtual") && !name.Contains("Loopback"))
                        {
                            long speedBits = 0;
                            if (long.TryParse(speed, out speedBits) && speedBits > 0)
                            {
                                double speedMbps = speedBits / 1000000.0;
                                if (speedMbps >= 1000)
                                    systemInfo.NetworkAdapter = $"{name} ({speedMbps / 1000:F1} Gbps)";
                                else
                                    systemInfo.NetworkAdapter = $"{name} ({speedMbps:F0} Mbps)";
                            }
                            else
                            {
                                systemInfo.NetworkAdapter = name;
                            }
                            break;
                        }
                    }
                }

                if (string.IsNullOrEmpty(systemInfo.NetworkAdapter))
                    systemInfo.NetworkAdapter = "No Active Connection";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting system info: {ex.Message}");
            }

            return systemInfo;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                // Dispose managed resources
                try
                {
                    _computer?.Close();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error closing hardware monitor: {ex.Message}");
                }
            }

            _disposed = true;
        }

        ~HardwareMonitorService()
        {
            Dispose(false);
        }
    }
}
