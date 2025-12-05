using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using OMNIA.Models;

namespace OMNIA.Services
{
    public class AccessoriesService
    {
        // Known brand identifiers (VID = Vendor ID from USB)
        private static readonly Dictionary<string, string> KnownVendorIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Gaming Peripherals & Webcams
            { "VID_046D", "Logitech" },
            { "VID_1532", "Razer" },
            { "VID_1038", "SteelSeries" },
            { "VID_2516", "Cooler Master" },
            { "VID_1B1C", "Corsair" },
            { "VID_258A", "Glorious" },
            { "VID_3297", "ZSA Technology Labs" },
            { "VID_04D9", "Holtek" },
            { "VID_320F", "Wooting" },
            { "VID_2F0E", "Ninjutso" },
            { "VID_3434", "Keychron" },
            { "VID_05AC", "Apple" },
            { "VID_054C", "Sony" },
            { "VID_045E", "Microsoft" },
            { "VID_28DE", "Valve" },
            { "VID_2DC8", "8BitDo" },
            { "VID_0738", "Mad Catz" },
            { "VID_24C6", "PowerA" },
            { "VID_0F0D", "Hori" },
            { "VID_2563", "ShenZhen Shanwan" },
            { "VID_2E8A", "Raspberry Pi" },
            { "VID_0FD9", "Elgato" },
            { "VID_32E4", "Razer" },
            { "VID_0C45", "Sonix Technology" },
            { "VID_1E4E", "Elgato/Corsair" },

            // Audio
            { "VID_1395", "Sennheiser" },
            { "VID_0763", "M-Audio" },
            { "VID_1235", "Focusrite" },
            { "VID_B58E", "Blue Microphones" },
            { "VID_17EF", "Lenovo" },
            { "VID_08BB", "Texas Instruments" },
            { "VID_0BDA", "Realtek" },
            { "VID_0B05", "ASUS" },
            { "VID_1397", "Behringer" },
            { "VID_0D8C", "C-Media" },
            { "VID_041E", "Creative Technology" },
            { "VID_047F", "Plantronics" },
            { "VID_0951", "Kingston/HyperX" },
            { "VID_262A", "EPOS" },
            { "VID_9886", "Astro Gaming" },
            { "VID_31B2", "JBL Quantum" },

            // Storage & Others
            { "VID_0781", "SanDisk" },
            { "VID_090C", "Silicon Motion" },
            { "VID_058F", "Alcor Micro" },
            { "VID_0930", "Toshiba" },
            { "VID_13FE", "Kingston" },
            { "VID_1058", "Western Digital" },
            { "VID_0BC2", "Seagate" },
            { "VID_152D", "JMicron" },
            { "VID_174C", "ASMedia" },
            { "VID_8564", "Transcend" },
            { "VID_04E8", "Samsung" },
            { "VID_1F75", "Innostor Technology" },

            // Other brands
            { "VID_1A2C", "China-Made Peripheral" },
            { "VID_1BCF", "Sunplus" },
            { "VID_04F2", "Chicony" },
            { "VID_413C", "Dell" },
            { "VID_03F0", "HP" },
            { "VID_1D6B", "Linux Foundation" },
        };

        // Known brand names in device names
        private static readonly Dictionary<string, string> BrandKeywords = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "logitech", "Logitech" },
            { "razer", "Razer" },
            { "steelseries", "SteelSeries" },
            { "corsair", "Corsair" },
            { "hyperx", "HyperX" },
            { "kingston", "Kingston" },
            { "microsoft", "Microsoft" },
            { "xbox", "Microsoft" },
            { "playstation", "Sony" },
            { "dualshock", "Sony" },
            { "dualsense", "Sony" },
            { "sony", "Sony" },
            { "elgato", "Elgato" },
            { "stream deck", "Elgato" },
            { "blue yeti", "Blue Microphones" },
            { "blue snowball", "Blue Microphones" },
            { "sennheiser", "Sennheiser" },
            { "audio-technica", "Audio-Technica" },
            { "beyerdynamic", "Beyerdynamic" },
            { "cooler master", "Cooler Master" },
            { "glorious", "Glorious" },
            { "finalmouse", "Finalmouse" },
            { "zowie", "Zowie/BenQ" },
            { "benq", "BenQ" },
            { "asus", "ASUS" },
            { "rog", "ASUS ROG" },
            { "acer", "Acer" },
            { "predator", "Acer Predator" },
            { "msi", "MSI" },
            { "roccat", "ROCCAT" },
            { "turtle beach", "Turtle Beach" },
            { "astro", "Astro Gaming" },
            { "scuf", "SCUF" },
            { "nzxt", "NZXT" },
            { "wooting", "Wooting" },
            { "keychron", "Keychron" },
            { "ducky", "Ducky" },
            { "varmilo", "Varmilo" },
            { "leopold", "Leopold" },
            { "anne pro", "Obins" },
            { "g pro", "Logitech" },
            { "gpro", "Logitech" },
            { "g502", "Logitech" },
            { "g903", "Logitech" },
            { "deathadder", "Razer" },
            { "basilisk", "Razer" },
            { "viper", "Razer" },
            { "huntsman", "Razer" },
            { "blackwidow", "Razer" },
            { "kraken", "Razer" },
            { "naga", "Razer" },
            { "8bitdo", "8BitDo" },
            { "nintendo", "Nintendo" },
            { "pro controller", "Nintendo" },
            { "joy-con", "Nintendo" },
            { "focusrite", "Focusrite" },
            { "scarlett", "Focusrite" },
            { "rode", "RODE" },
            { "shure", "Shure" },
            { "jbl", "JBL" },
            { "bose", "Bose" },
            { "apple", "Apple" },
            { "airpods", "Apple" },
            { "dell", "Dell" },
            { "hp", "HP" },
            { "lenovo", "Lenovo" },
            { "sandisk", "SanDisk" },
            { "seagate", "Seagate" },
            { "western digital", "Western Digital" },
            { "wd", "Western Digital" },
            { "samsung", "Samsung" },
            { "transcend", "Transcend" },
            { "pulsar", "Pulsar" },
            { "lamzu", "Lamzu" },
            { "vaxee", "VAXEE" },
            { "xtrfy", "Xtrfy" },
            { "endgame gear", "Endgame Gear" },
            { "mad catz", "Mad Catz" },
            { "thrustmaster", "Thrustmaster" },
            { "fanatec", "Fanatec" },
            { "hori", "Hori" },
            { "powera", "PowerA" },
            { "realtek", "Realtek" },
            { "nvidia", "NVIDIA" },
            { "creative", "Creative" },
        };

        // Devices to exclude (system/internal devices only - be less aggressive)
        private static readonly string[] ExcludedDevices = new[]
        {
            "root hub", "host controller", "usb composite device", "generic hub",
            "high definition audio device", "hid-compliant vendor-defined device",
            "virtual", "remote desktop", "vmware", "vbox", "hyper-v",
            "microsoft device association root", "generic software device"
        };

        public List<AccessoryInfo> GetConnectedAccessories()
        {
            var accessories = new List<AccessoryInfo>();
            var addedVidPids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                // Get HID devices FIRST (mice, keyboards) - most reliable source
                accessories.AddRange(GetHIDDevices());

                // Track VID/PIDs we already have
                foreach (var acc in accessories)
                {
                    var vidPid = ExtractVidPid(acc.DeviceId);
                    if (!string.IsNullOrEmpty(vidPid))
                        addedVidPids.Add(vidPid);
                }

                // Get Audio devices
                accessories.AddRange(GetAudioDevices());

                // Get monitors
                accessories.AddRange(GetMonitors());

                // Get webcams specifically
                accessories.AddRange(GetWebcams());

                // Get Stream Deck and special devices (skip if VID/PID already added)
                var specialDevices = GetSpecialDevices();
                foreach (var device in specialDevices)
                {
                    var vidPid = ExtractVidPid(device.DeviceId);
                    if (string.IsNullOrEmpty(vidPid) || !addedVidPids.Contains(vidPid))
                    {
                        accessories.Add(device);
                        if (!string.IsNullOrEmpty(vidPid))
                            addedVidPids.Add(vidPid);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error detecting accessories: {ex.Message}");
            }

            // Remove duplicates and filter out excluded devices
            var result = accessories
                .Where(a => !IsExcludedDevice(a))
                .DistinctBy(a => NormalizeDeviceId(a.DeviceId))
                .OrderBy(a => a.Type)
                .ThenBy(a => a.Name)
                .ToList();

            // Populate VID/PID for backend catalog lookup
            foreach (var accessory in result)
            {
                PopulateVidPid(accessory);
            }

            return result;
        }

        private string ExtractVidPid(string deviceId)
        {
            // Extract VID_XXXX&PID_XXXX from device ID for deduplication
            var match = System.Text.RegularExpressions.Regex.Match(
                deviceId, @"VID_([0-9A-Fa-f]{4}).*PID_([0-9A-Fa-f]{4})",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            return match.Success ? $"{match.Groups[1].Value}_{match.Groups[2].Value}" : "";
        }

        /// <summary>
        /// Extract separate VID and PID from device ID for backend catalog lookup
        /// </summary>
        private (string? vid, string? pid) ExtractVidPidSeparate(string deviceId)
        {
            var match = System.Text.RegularExpressions.Regex.Match(
                deviceId, @"VID_([0-9A-Fa-f]{4}).*PID_([0-9A-Fa-f]{4})",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            return match.Success
                ? (match.Groups[1].Value.ToUpper(), match.Groups[2].Value.ToUpper())
                : (null, null);
        }

        /// <summary>
        /// Populate VID/PID fields in AccessoryInfo for backend enrichment
        /// </summary>
        private void PopulateVidPid(AccessoryInfo accessory)
        {
            var (vid, pid) = ExtractVidPidSeparate(accessory.DeviceId);
            accessory.VendorId = vid;
            accessory.ProductId = pid;
        }

        private string NormalizeDeviceId(string deviceId)
        {
            // Normalize device ID for better deduplication
            var vidPid = ExtractVidPid(deviceId);
            return !string.IsNullOrEmpty(vidPid) ? vidPid : deviceId;
        }

        private bool IsExcludedDevice(AccessoryInfo accessory)
        {
            var nameLower = accessory.Name.ToLower();
            var manufacturerLower = accessory.Manufacturer.ToLower();

            // Exclude system/internal devices
            foreach (var excluded in ExcludedDevices)
            {
                if (nameLower.Contains(excluded) || manufacturerLower.Contains(excluded))
                    return true;
            }

            // Exclude devices with generic names that aren't useful
            if (accessory.Type == AccessoryType.Other &&
                (nameLower.Contains("device") || string.IsNullOrWhiteSpace(accessory.Name)))
                return true;

            return false;
        }

        private List<AccessoryInfo> GetUSBDevices()
        {
            var devices = new List<AccessoryInfo>();

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE PNPClass='USB' OR PNPClass='HIDClass'");

                foreach (ManagementObject device in searcher.Get())
                {
                    var name = device["Name"]?.ToString() ?? "Unknown Device";
                    var deviceId = device["DeviceID"]?.ToString() ?? "";
                    var manufacturer = device["Manufacturer"]?.ToString() ?? "Unknown";
                    var status = device["Status"]?.ToString() ?? "";

                    // Smart brand detection
                    var detectedBrand = DetectBrand(name, deviceId, manufacturer);
                    var type = DetermineAccessoryType(name, deviceId);

                    var accessory = new AccessoryInfo
                    {
                        Name = CleanDeviceName(name),
                        DeviceId = deviceId,
                        Manufacturer = detectedBrand,
                        IsConnected = status.Equals("OK", StringComparison.OrdinalIgnoreCase),
                        ConnectionType = "USB",
                        Type = type
                    };

                    if (accessory.Type != AccessoryType.Other)
                    {
                        devices.Add(accessory);
                    }
                }
            }
            catch { }

            return devices;
        }

        private List<AccessoryInfo> GetHIDDevices()
        {
            var devices = new List<AccessoryInfo>();
            var addedVidPids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Virtual/system device patterns to skip
            var skipPatterns = new[] {
                "ps/2", "ps2", "terminal server", "remote desktop",
                "vmware", "virtualbox", "virtual", "root enumerate",
                "hid keyboard device", "hid-compliant mouse"
            };

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PointingDevice");

                foreach (ManagementObject device in searcher.Get())
                {
                    var name = device["Name"]?.ToString() ?? "Unknown Mouse";
                    var deviceId = device["DeviceID"]?.ToString() ?? "";
                    var manufacturer = device["Manufacturer"]?.ToString() ?? "Unknown";
                    var status = device["Status"]?.ToString() ?? "";
                    var pnpDeviceId = device["PNPDeviceID"]?.ToString() ?? "";

                    // Skip virtual/system devices
                    var nameLower = name.ToLower();
                    var pnpLower = pnpDeviceId.ToLower();
                    if (skipPatterns.Any(p => nameLower.Contains(p) || pnpLower.Contains(p)))
                        continue;

                    // Skip if no USB VID/PID (likely a virtual device)
                    var vidPid = ExtractVidPid(pnpDeviceId);
                    if (string.IsNullOrEmpty(vidPid))
                        continue;

                    // Skip duplicates with same VID/PID
                    if (addedVidPids.Contains(vidPid))
                        continue;
                    addedVidPids.Add(vidPid);

                    // Smart brand detection
                    var detectedBrand = DetectBrand(name, pnpDeviceId, manufacturer);

                    devices.Add(new AccessoryInfo
                    {
                        Name = CleanDeviceName(name),
                        DeviceId = pnpDeviceId, // Use PNP ID for better dedup
                        Manufacturer = detectedBrand,
                        IsConnected = status.Equals("OK", StringComparison.OrdinalIgnoreCase),
                        ConnectionType = "USB",
                        Type = AccessoryType.Mouse
                    });
                }

                // Get keyboards with smart detection
                using var kbSearcher = new ManagementObjectSearcher("SELECT * FROM Win32_Keyboard");

                foreach (ManagementObject device in kbSearcher.Get())
                {
                    var name = device["Name"]?.ToString() ?? "Unknown Keyboard";
                    var deviceId = device["DeviceID"]?.ToString() ?? "";
                    var pnpDeviceId = device["PNPDeviceID"]?.ToString() ?? "";
                    var status = device["Status"]?.ToString() ?? "";

                    // Skip virtual/system devices
                    var nameLower = name.ToLower();
                    var pnpLower = pnpDeviceId.ToLower();
                    if (skipPatterns.Any(p => nameLower.Contains(p) || pnpLower.Contains(p)))
                        continue;

                    // Skip if no USB VID/PID (likely a virtual device)
                    var vidPid = ExtractVidPid(pnpDeviceId);
                    if (string.IsNullOrEmpty(vidPid))
                        continue;

                    // Skip duplicates with same VID/PID
                    if (addedVidPids.Contains(vidPid))
                        continue;
                    addedVidPids.Add(vidPid);

                    // Smart brand detection for keyboards
                    var detectedBrand = DetectBrand(name, pnpDeviceId, "");

                    devices.Add(new AccessoryInfo
                    {
                        Name = CleanDeviceName(name),
                        DeviceId = pnpDeviceId, // Use PNP ID for better dedup
                        Manufacturer = detectedBrand,
                        IsConnected = status.Equals("OK", StringComparison.OrdinalIgnoreCase),
                        ConnectionType = "USB",
                        Type = AccessoryType.Keyboard
                    });
                }
            }
            catch { }

            return devices;
        }

        private List<AccessoryInfo> GetAudioDevices()
        {
            var devices = new List<AccessoryInfo>();
            var addedVidPids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Internal/system audio patterns to EXCLUDE
            var internalAudioPatterns = new[] {
                "realtek", "nvidia", "intel", "hdmi", "high definition audio",
                "hd audio", "sound mapper", "wave mapper", "midi mapper",
                "default ", "primary ", "microsoft gs", "microsoft midi",
                "onboard", "motherboard", "chipset", "integrated",
                "digital output", "spdif", "optical", "coaxial"
            };

            try
            {
                // First, get USB audio devices from PnP entities (more reliable for USB detection)
                using var usbSearcher = new ManagementObjectSearcher(
                    "SELECT * FROM Win32_PnPEntity WHERE (PNPClass='AudioEndpoint' OR PNPClass='MEDIA') AND DeviceID LIKE 'USB%'");

                foreach (ManagementObject device in usbSearcher.Get())
                {
                    var name = device["Name"]?.ToString() ?? "Unknown Audio Device";
                    var deviceId = device["DeviceID"]?.ToString() ?? "";
                    var manufacturer = device["Manufacturer"]?.ToString() ?? "Unknown";
                    var status = device["Status"]?.ToString() ?? "";

                    var nameLower = name.ToLower();

                    // Skip internal audio devices
                    if (internalAudioPatterns.Any(p => nameLower.Contains(p)))
                        continue;

                    // Must have USB VID/PID
                    var vidPid = ExtractVidPid(deviceId);
                    if (string.IsNullOrEmpty(vidPid))
                        continue;

                    // Skip duplicates
                    if (addedVidPids.Contains(vidPid))
                        continue;
                    addedVidPids.Add(vidPid);

                    var detectedBrand = DetectBrand(name, deviceId, manufacturer);
                    var type = DetermineAudioType(name);

                    devices.Add(new AccessoryInfo
                    {
                        Name = CleanDeviceName(name),
                        DeviceId = deviceId,
                        Manufacturer = detectedBrand,
                        IsConnected = status.Equals("OK", StringComparison.OrdinalIgnoreCase),
                        ConnectionType = "USB",
                        Type = type
                    });
                }

                // Also check Win32_SoundDevice but ONLY for USB devices
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_SoundDevice");

                foreach (ManagementObject device in searcher.Get())
                {
                    var name = device["Name"]?.ToString() ?? "Unknown Audio Device";
                    var deviceId = device["DeviceID"]?.ToString() ?? "";
                    var manufacturer = device["Manufacturer"]?.ToString() ?? "Unknown";
                    var status = device["Status"]?.ToString() ?? "";
                    var pnpDeviceId = device["PNPDeviceID"]?.ToString() ?? "";

                    var nameLower = name.ToLower();
                    var manufacturerLower = manufacturer.ToLower();

                    // Skip ALL internal audio devices - they are NOT accessories
                    if (internalAudioPatterns.Any(p => nameLower.Contains(p) || manufacturerLower.Contains(p)))
                        continue;

                    // Must have USB VID/PID to be considered a real USB accessory
                    var vidPid = ExtractVidPid(pnpDeviceId);
                    if (string.IsNullOrEmpty(vidPid))
                    {
                        vidPid = ExtractVidPid(deviceId);
                    }
                    if (string.IsNullOrEmpty(vidPid))
                        continue;

                    // Skip duplicates
                    if (addedVidPids.Contains(vidPid))
                        continue;
                    addedVidPids.Add(vidPid);

                    var detectedBrand = DetectBrand(name, pnpDeviceId, manufacturer);
                    var type = DetermineAudioType(name);

                    devices.Add(new AccessoryInfo
                    {
                        Name = CleanDeviceName(name),
                        DeviceId = !string.IsNullOrEmpty(pnpDeviceId) ? pnpDeviceId : deviceId,
                        Manufacturer = detectedBrand,
                        IsConnected = status.Equals("OK", StringComparison.OrdinalIgnoreCase),
                        ConnectionType = "USB",
                        Type = type
                    });
                }
            }
            catch { }

            return devices;
        }

        private List<AccessoryInfo> GetMonitors()
        {
            var devices = new List<AccessoryInfo>();
            var addedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Method 1: Use WmiMonitorID from root\wmi namespace (most reliable)
            try
            {
                using var wmiSearcher = new ManagementObjectSearcher(@"root\wmi", "SELECT * FROM WmiMonitorID");
                foreach (ManagementObject monitor in wmiSearcher.Get())
                {
                    var instanceName = monitor["InstanceName"]?.ToString() ?? "";

                    // Extract manufacturer code from InstanceName (e.g., "DISPLAY\GSM5B08\...")
                    var manufacturerCode = "";
                    var modelCode = "";
                    if (instanceName.Contains("\\"))
                    {
                        var parts = instanceName.Split('\\');
                        if (parts.Length >= 2)
                        {
                            var monitorId = parts[1];
                            if (monitorId.Length >= 3)
                            {
                                manufacturerCode = monitorId.Substring(0, 3);
                                modelCode = monitorId.Length > 3 ? monitorId.Substring(3) : "";
                            }
                        }
                    }

                    // Get user-friendly name from ManufacturerName property (byte array)
                    var userFriendlyName = GetStringFromByteArray(monitor["UserFriendlyName"] as ushort[]);
                    var serialNumber = GetStringFromByteArray(monitor["SerialNumberID"] as ushort[]);

                    var detectedBrand = CleanMonitorManufacturer(manufacturerCode);
                    var displayName = !string.IsNullOrEmpty(userFriendlyName)
                        ? userFriendlyName
                        : $"{detectedBrand} Monitor";

                    if (!addedIds.Contains(instanceName))
                    {
                        addedIds.Add(instanceName);
                        devices.Add(new AccessoryInfo
                        {
                            Name = displayName,
                            DeviceId = instanceName,
                            Manufacturer = detectedBrand,
                            IsConnected = true,
                            ConnectionType = "Display",
                            Type = AccessoryType.Monitor
                        });
                    }
                }
            }
            catch { }

            // Method 2: Fallback to PnP entities with Monitor class
            if (devices.Count == 0)
            {
                try
                {
                    using var pnpSearcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE PNPClass='Monitor'");
                    foreach (ManagementObject device in pnpSearcher.Get())
                    {
                        var name = device["Name"]?.ToString() ?? "Monitor";
                        var deviceId = device["DeviceID"]?.ToString() ?? "";
                        var manufacturer = device["Manufacturer"]?.ToString() ?? "Unknown";

                        // Extract manufacturer code from device ID
                        var manufacturerCode = ExtractMonitorManufacturerCode(deviceId);
                        var detectedBrand = !string.IsNullOrEmpty(manufacturerCode)
                            ? CleanMonitorManufacturer(manufacturerCode)
                            : DetectBrand(name, deviceId, manufacturer);

                        if (!addedIds.Contains(deviceId))
                        {
                            addedIds.Add(deviceId);
                            devices.Add(new AccessoryInfo
                            {
                                Name = CleanDeviceName(name),
                                DeviceId = deviceId,
                                Manufacturer = detectedBrand,
                                IsConnected = true,
                                ConnectionType = "Display",
                                Type = AccessoryType.Monitor
                            });
                        }
                    }
                }
                catch { }
            }

            // Method 3: Final fallback to Win32_DesktopMonitor
            if (devices.Count == 0)
            {
                try
                {
                    using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_DesktopMonitor");
                    foreach (ManagementObject device in searcher.Get())
                    {
                        var name = device["Name"]?.ToString() ?? "Monitor";
                        var deviceId = device["DeviceID"]?.ToString() ?? "";
                        var manufacturer = device["MonitorManufacturer"]?.ToString() ?? "Unknown";

                        var detectedBrand = DetectBrand(name, deviceId, manufacturer);
                        detectedBrand = CleanMonitorManufacturer(detectedBrand);

                        if (!addedIds.Contains(deviceId))
                        {
                            addedIds.Add(deviceId);
                            devices.Add(new AccessoryInfo
                            {
                                Name = CleanDeviceName(name),
                                DeviceId = deviceId,
                                Manufacturer = detectedBrand,
                                IsConnected = true,
                                ConnectionType = "Display",
                                Type = AccessoryType.Monitor
                            });
                        }
                    }
                }
                catch { }
            }

            return devices;
        }

        private string GetStringFromByteArray(ushort[]? bytes)
        {
            if (bytes == null) return "";
            var chars = bytes.Where(b => b != 0).Select(b => (char)b).ToArray();
            return new string(chars).Trim();
        }

        private string ExtractMonitorManufacturerCode(string deviceId)
        {
            // Device ID format: DISPLAY\GSM5B08\... - extract GSM
            if (string.IsNullOrEmpty(deviceId)) return "";

            var parts = deviceId.Split('\\');
            if (parts.Length >= 2 && parts[0].Equals("DISPLAY", StringComparison.OrdinalIgnoreCase))
            {
                var monitorId = parts[1];
                if (monitorId.Length >= 3)
                {
                    return monitorId.Substring(0, 3);
                }
            }
            return "";
        }

        private List<AccessoryInfo> GetWebcams()
        {
            var devices = new List<AccessoryInfo>();

            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE PNPClass='Image' OR PNPClass='Camera'");

                foreach (ManagementObject device in searcher.Get())
                {
                    var name = device["Name"]?.ToString() ?? "Webcam";
                    var deviceId = device["DeviceID"]?.ToString() ?? "";
                    var manufacturer = device["Manufacturer"]?.ToString() ?? "Unknown";
                    var status = device["Status"]?.ToString() ?? "";

                    var detectedBrand = DetectBrand(name, deviceId, manufacturer);

                    devices.Add(new AccessoryInfo
                    {
                        Name = CleanDeviceName(name),
                        DeviceId = deviceId,
                        Manufacturer = detectedBrand,
                        IsConnected = status.Equals("OK", StringComparison.OrdinalIgnoreCase),
                        ConnectionType = "USB",
                        Type = AccessoryType.Webcam
                    });
                }
            }
            catch { }

            return devices;
        }

        private List<AccessoryInfo> GetSpecialDevices()
        {
            var devices = new List<AccessoryInfo>();
            var addedVidPids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Known special device VIDs that we want to detect
            var specialDeviceVids = new Dictionary<string, (string Brand, string DefaultName, AccessoryType Type)>(StringComparer.OrdinalIgnoreCase)
            {
                { "VID_0FD9", ("Elgato", "Stream Deck", AccessoryType.Controller) }, // Elgato Stream Deck
                { "VID_1E4E", ("Elgato", "Elgato Device", AccessoryType.Other) }, // Elgato Corsair
            };

            try
            {
                // Get ALL USB devices and filter for special branded products
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE DeviceID LIKE 'USB%'");

                foreach (ManagementObject device in searcher.Get())
                {
                    var name = device["Name"]?.ToString() ?? "";
                    var deviceId = device["DeviceID"]?.ToString() ?? "";
                    var manufacturer = device["Manufacturer"]?.ToString() ?? "";
                    var status = device["Status"]?.ToString() ?? "";

                    // Check for known special device VIDs first
                    foreach (var specialVid in specialDeviceVids)
                    {
                        if (deviceId.Contains(specialVid.Key, StringComparison.OrdinalIgnoreCase))
                        {
                            var vidPid = ExtractVidPid(deviceId);
                            if (!string.IsNullOrEmpty(vidPid) && !addedVidPids.Contains(vidPid))
                            {
                                addedVidPids.Add(vidPid);

                                // Use detected name or default
                                var displayName = !string.IsNullOrEmpty(name) && !name.Contains("USB Composite")
                                    ? CleanDeviceName(name)
                                    : specialVid.Value.DefaultName;

                                devices.Add(new AccessoryInfo
                                {
                                    Name = displayName,
                                    DeviceId = deviceId,
                                    Manufacturer = specialVid.Value.Brand,
                                    IsConnected = status.Equals("OK", StringComparison.OrdinalIgnoreCase),
                                    ConnectionType = "USB",
                                    Type = specialVid.Value.Type
                                });
                            }
                            break;
                        }
                    }

                    // Also check for special devices by name
                    var detectedBrand = DetectBrand(name, deviceId, manufacturer);
                    var type = DetermineSpecialDeviceType(name, deviceId);

                    // Only add if it's a recognized special device and not already added
                    if (type != AccessoryType.Other)
                    {
                        var vidPid = ExtractVidPid(deviceId);
                        if (string.IsNullOrEmpty(vidPid) || !addedVidPids.Contains(vidPid))
                        {
                            if (!string.IsNullOrEmpty(vidPid))
                                addedVidPids.Add(vidPid);

                            devices.Add(new AccessoryInfo
                            {
                                Name = CleanDeviceName(name),
                                DeviceId = deviceId,
                                Manufacturer = detectedBrand,
                                IsConnected = status.Equals("OK", StringComparison.OrdinalIgnoreCase),
                                ConnectionType = "USB",
                                Type = type
                            });
                        }
                    }
                }
            }
            catch { }

            return devices;
        }

        /// <summary>
        /// Smart brand detection using Vendor ID, device name keywords, and WMI manufacturer
        /// </summary>
        private string DetectBrand(string deviceName, string deviceId, string wmiManufacturer)
        {
            // Priority 1: Check vendor ID in device ID
            foreach (var vid in KnownVendorIds)
            {
                if (deviceId.Contains(vid.Key, StringComparison.OrdinalIgnoreCase))
                {
                    return vid.Value;
                }
            }

            // Priority 2: Check device name for brand keywords
            foreach (var brand in BrandKeywords)
            {
                if (deviceName.Contains(brand.Key, StringComparison.OrdinalIgnoreCase))
                {
                    return brand.Value;
                }
            }

            // Priority 3: Check WMI manufacturer if not generic
            if (!string.IsNullOrEmpty(wmiManufacturer) &&
                !wmiManufacturer.Equals("Unknown", StringComparison.OrdinalIgnoreCase) &&
                !wmiManufacturer.Contains("Standard") &&
                !wmiManufacturer.Contains("Generic") &&
                !wmiManufacturer.Contains("Microsoft") &&
                !wmiManufacturer.Contains("(Standard"))
            {
                return wmiManufacturer;
            }

            // Priority 4: Try to extract from device name
            var cleanedName = deviceName.Replace("HID-compliant", "").Replace("USB", "").Trim();
            if (cleanedName.Contains(" "))
            {
                var firstWord = cleanedName.Split(' ')[0];
                if (firstWord.Length > 2 && char.IsUpper(firstWord[0]))
                {
                    // Check if first word is a known brand
                    foreach (var brand in BrandKeywords)
                    {
                        if (firstWord.Contains(brand.Key, StringComparison.OrdinalIgnoreCase))
                        {
                            return brand.Value;
                        }
                    }
                }
            }

            return "Unknown";
        }

        private AccessoryType DetermineAccessoryType(string deviceName, string deviceId = "")
        {
            var name = deviceName.ToLower();

            // Check for specific branded products first
            if (name.Contains("stream deck") || deviceId.Contains("VID_0FD9"))
            {
                if (name.Contains("stream deck")) return AccessoryType.Controller; // Treat as controller/macro device
            }

            if (name.Contains("mouse") || name.Contains("mice") || name.Contains("pointing"))
                return AccessoryType.Mouse;
            if (name.Contains("keyboard") || name.Contains("kbd"))
                return AccessoryType.Keyboard;
            if (name.Contains("headset") || name.Contains("headphone") || name.Contains("earphone"))
                return AccessoryType.Headset;
            if (name.Contains("webcam") || name.Contains("camera") || name.Contains("cam"))
                return AccessoryType.Webcam;
            if (name.Contains("microphone") || name.Contains("mic ") || name.Contains("yeti") || name.Contains("snowball"))
                return AccessoryType.Microphone;
            if (name.Contains("controller") || name.Contains("gamepad") || name.Contains("xbox") ||
                name.Contains("playstation") || name.Contains("dualshock") || name.Contains("dualsense") ||
                name.Contains("joystick") || name.Contains("8bitdo") || name.Contains("pro controller"))
                return AccessoryType.Controller;
            if (name.Contains("speaker"))
                return AccessoryType.Speakers;

            return AccessoryType.Other;
        }

        private AccessoryType DetermineSpecialDeviceType(string deviceName, string deviceId)
        {
            var name = deviceName.ToLower();

            // Stream Deck (Elgato)
            if (name.Contains("stream deck") || (deviceId.Contains("VID_0FD9") && name.Contains("elgato")))
                return AccessoryType.Controller;

            // Gaming keypads (Razer Tartarus, Logitech G13, etc.)
            if (name.Contains("tartarus") || name.Contains("orbweaver") || name.Contains("keypad"))
                return AccessoryType.Controller;

            // Racing wheels
            if (name.Contains("racing wheel") || name.Contains("thrustmaster") || name.Contains("fanatec") ||
                name.Contains("steering wheel") || name.Contains("pedal"))
                return AccessoryType.Controller;

            // Flight sticks
            if (name.Contains("flight") || name.Contains("hotas") || name.Contains("throttle"))
                return AccessoryType.Controller;

            // Capture cards
            if (name.Contains("capture") || name.Contains("game capture") || name.Contains("hd60"))
                return AccessoryType.Other; // We might want to add a CaptureCard type

            // DACs and Audio Interfaces
            if (name.Contains("dac") || name.Contains("audio interface") || name.Contains("scarlett") ||
                name.Contains("focusrite") || name.Contains("preamp"))
                return AccessoryType.Speakers;

            return AccessoryType.Other;
        }

        private AccessoryType DetermineAudioType(string deviceName)
        {
            var name = deviceName.ToLower();

            if (name.Contains("headset") || name.Contains("headphone") || name.Contains("earphone"))
                return AccessoryType.Headset;
            if (name.Contains("microphone") || name.Contains("mic") || name.Contains("yeti") ||
                name.Contains("snowball") || name.Contains("blue ") || name.Contains("rode") || name.Contains("shure"))
                return AccessoryType.Microphone;
            if (name.Contains("speaker") || name.Contains("audio out"))
                return AccessoryType.Speakers;
            if (name.Contains("webcam") || name.Contains("camera"))
                return AccessoryType.Webcam;

            return AccessoryType.Speakers; // Default audio devices to speakers
        }

        private string CleanDeviceName(string name)
        {
            // Remove common prefixes and clean up device names
            name = name.Replace("HID-compliant ", "");
            name = name.Replace("HID-Compliant ", "");
            name = name.Replace("USB Input Device", "Input Device");
            name = name.Replace("USB ", "");
            name = name.Replace("Generic ", "");
            name = name.Replace("Standard ", "");
            name = name.Replace("(Standard system devices)", "");

            return name.Trim();
        }

        private string CleanMonitorManufacturer(string manufacturer)
        {
            // Common monitor manufacturer codes to readable names
            var monitorBrands = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "ACI", "ASUS" },
                { "ACR", "Acer" },
                { "AOC", "AOC" },
                { "AUO", "AU Optronics" },
                { "BNQ", "BenQ" },
                { "CMN", "Chimei Innolux" },
                { "DEL", "Dell" },
                { "GSM", "LG" },
                { "HPN", "HP" },
                { "HWP", "HP" },
                { "LEN", "Lenovo" },
                { "LGD", "LG Display" },
                { "PHL", "Philips" },
                { "SAM", "Samsung" },
                { "SEC", "Samsung" },
                { "VSC", "ViewSonic" },
                { "MSI", "MSI" },
                { "ASU", "ASUS" },
                { "IVM", "Iiyama" },
                { "NEC", "NEC" },
                { "EIZ", "EIZO" },
            };

            // Check if manufacturer is a code
            if (monitorBrands.TryGetValue(manufacturer, out var brandName))
            {
                return brandName;
            }

            return manufacturer;
        }
    }
}
