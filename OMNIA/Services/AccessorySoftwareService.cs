using System;
using System.Collections.Generic;
using System.Linq;
using OMNIA.Models;

namespace OMNIA.Services
{
    /// <summary>
    /// Service for mapping accessories to their companion software
    /// Provides fallback when backend catalog lookup fails
    /// </summary>
    public class AccessorySoftwareService
    {
        #region Software Definitions

        public class SoftwareInfo
        {
            public string Name { get; set; } = string.Empty;
            public string DownloadUrl { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string[] SupportedBrands { get; set; } = Array.Empty<string>();
            public AccessoryType[] SupportedTypes { get; set; } = Array.Empty<AccessoryType>();
            public string IconKey { get; set; } = string.Empty;
        }

        // Comprehensive software database
        private static readonly Dictionary<string, SoftwareInfo> SoftwareDatabase = new(StringComparer.OrdinalIgnoreCase)
        {
            // Logitech
            ["logitech_ghub"] = new SoftwareInfo
            {
                Name = "Logitech G Hub",
                DownloadUrl = "https://www.logitechg.com/en-us/innovation/g-hub.html",
                Description = "Configure Logitech G gaming peripherals",
                SupportedBrands = new[] { "logitech", "logitech g" },
                SupportedTypes = new[] { AccessoryType.Mouse, AccessoryType.Keyboard, AccessoryType.Headset, AccessoryType.Webcam, AccessoryType.Speakers },
                IconKey = "logitech"
            },

            // Razer
            ["razer_synapse"] = new SoftwareInfo
            {
                Name = "Razer Synapse 3",
                DownloadUrl = "https://www.razer.com/synapse-3",
                Description = "Configure Razer peripherals and RGB",
                SupportedBrands = new[] { "razer" },
                SupportedTypes = new[] { AccessoryType.Mouse, AccessoryType.Keyboard, AccessoryType.Headset, AccessoryType.Controller, AccessoryType.Microphone },
                IconKey = "razer"
            },

            // Corsair
            ["corsair_icue"] = new SoftwareInfo
            {
                Name = "Corsair iCUE",
                DownloadUrl = "https://www.corsair.com/icue",
                Description = "Control Corsair RGB and peripherals",
                SupportedBrands = new[] { "corsair" },
                SupportedTypes = new[] { AccessoryType.Mouse, AccessoryType.Keyboard, AccessoryType.Headset, AccessoryType.Speakers },
                IconKey = "corsair"
            },

            // SteelSeries
            ["steelseries_gg"] = new SoftwareInfo
            {
                Name = "SteelSeries GG",
                DownloadUrl = "https://steelseries.com/gg",
                Description = "SteelSeries Engine and Sonar audio",
                SupportedBrands = new[] { "steelseries" },
                SupportedTypes = new[] { AccessoryType.Mouse, AccessoryType.Keyboard, AccessoryType.Headset, AccessoryType.Controller },
                IconKey = "steelseries"
            },

            // HyperX
            ["hyperx_ngenuity"] = new SoftwareInfo
            {
                Name = "HyperX NGENUITY",
                DownloadUrl = "https://hyperx.com/pages/ngenuity",
                Description = "Customize HyperX peripherals",
                SupportedBrands = new[] { "hyperx", "kingston/hyperx", "kingston" },
                SupportedTypes = new[] { AccessoryType.Mouse, AccessoryType.Keyboard, AccessoryType.Headset, AccessoryType.Microphone },
                IconKey = "hyperx"
            },

            // ASUS / ROG
            ["asus_armoury"] = new SoftwareInfo
            {
                Name = "ASUS Armoury Crate",
                DownloadUrl = "https://www.asus.com/us/armoury-crate/",
                Description = "ASUS ROG peripheral control",
                SupportedBrands = new[] { "asus", "asus rog", "rog" },
                SupportedTypes = new[] { AccessoryType.Mouse, AccessoryType.Keyboard, AccessoryType.Headset, AccessoryType.Monitor },
                IconKey = "asus"
            },

            // MSI
            ["msi_center"] = new SoftwareInfo
            {
                Name = "MSI Center",
                DownloadUrl = "https://www.msi.com/Landing/MSI-Center",
                Description = "MSI hardware and peripheral control",
                SupportedBrands = new[] { "msi" },
                SupportedTypes = new[] { AccessoryType.Mouse, AccessoryType.Keyboard, AccessoryType.Headset, AccessoryType.Monitor },
                IconKey = "msi"
            },

            // NZXT
            ["nzxt_cam"] = new SoftwareInfo
            {
                Name = "NZXT CAM",
                DownloadUrl = "https://nzxt.com/software/cam",
                Description = "NZXT hardware monitoring and control",
                SupportedBrands = new[] { "nzxt" },
                SupportedTypes = new[] { AccessoryType.Mouse, AccessoryType.Keyboard, AccessoryType.Other },
                IconKey = "nzxt"
            },

            // Elgato
            ["elgato_software"] = new SoftwareInfo
            {
                Name = "Elgato Stream Deck",
                DownloadUrl = "https://www.elgato.com/downloads",
                Description = "Stream Deck and capture card software",
                SupportedBrands = new[] { "elgato" },
                SupportedTypes = new[] { AccessoryType.StreamDeck, AccessoryType.Controller, AccessoryType.Webcam, AccessoryType.Microphone, AccessoryType.Other },
                IconKey = "elgato"
            },

            // Blue Microphones
            ["blue_sherpa"] = new SoftwareInfo
            {
                Name = "Blue Sherpa",
                DownloadUrl = "https://www.bluemic.com/en-us/products/sherpa/",
                Description = "Blue microphone configuration",
                SupportedBrands = new[] { "blue", "blue microphones" },
                SupportedTypes = new[] { AccessoryType.Microphone },
                IconKey = "blue"
            },

            // Focusrite
            ["focusrite_control"] = new SoftwareInfo
            {
                Name = "Focusrite Control 2",
                DownloadUrl = "https://focusrite.com/en/focusrite-control",
                Description = "Scarlett audio interface control",
                SupportedBrands = new[] { "focusrite" },
                SupportedTypes = new[] { AccessoryType.Microphone, AccessoryType.Speakers, AccessoryType.Headset },
                IconKey = "focusrite"
            },

            // Rode
            ["rode_central"] = new SoftwareInfo
            {
                Name = "RODE Central",
                DownloadUrl = "https://rode.com/en/software/rode-central",
                Description = "RODE microphone and audio configuration",
                SupportedBrands = new[] { "rode" },
                SupportedTypes = new[] { AccessoryType.Microphone },
                IconKey = "rode"
            },

            // Audio-Technica
            ["audiotechnica_connect"] = new SoftwareInfo
            {
                Name = "A-T Connect",
                DownloadUrl = "https://www.audio-technica.com/en-us/support/software-drivers",
                Description = "Audio-Technica device configuration",
                SupportedBrands = new[] { "audio-technica", "audiotechnica" },
                SupportedTypes = new[] { AccessoryType.Microphone, AccessoryType.Headset },
                IconKey = "audio_technica"
            },

            // Sennheiser / EPOS
            ["sennheiser_gaming"] = new SoftwareInfo
            {
                Name = "EPOS Gaming Suite",
                DownloadUrl = "https://www.eposaudio.com/en/us/gaming/gaming-suite",
                Description = "Sennheiser/EPOS headset software",
                SupportedBrands = new[] { "sennheiser", "epos" },
                SupportedTypes = new[] { AccessoryType.Headset, AccessoryType.Microphone },
                IconKey = "sennheiser"
            },

            // Turtle Beach
            ["turtlebeach_hub"] = new SoftwareInfo
            {
                Name = "Turtle Beach Audio Hub",
                DownloadUrl = "https://www.turtlebeach.com/pages/audio-hub",
                Description = "Turtle Beach headset configuration",
                SupportedBrands = new[] { "turtle beach" },
                SupportedTypes = new[] { AccessoryType.Headset },
                IconKey = "turtle_beach"
            },

            // Astro Gaming
            ["astro_command"] = new SoftwareInfo
            {
                Name = "ASTRO Command Center",
                DownloadUrl = "https://www.astrogaming.com/en-us/support/software.html",
                Description = "ASTRO headset customization",
                SupportedBrands = new[] { "astro", "astro gaming" },
                SupportedTypes = new[] { AccessoryType.Headset },
                IconKey = "astro"
            },

            // Cooler Master
            ["coolermaster_masterplus"] = new SoftwareInfo
            {
                Name = "MasterPlus+",
                DownloadUrl = "https://www.coolermaster.com/software/masterplus/",
                Description = "Cooler Master peripheral control",
                SupportedBrands = new[] { "cooler master", "coolermaster" },
                SupportedTypes = new[] { AccessoryType.Mouse, AccessoryType.Keyboard, AccessoryType.Headset },
                IconKey = "cooler_master"
            },

            // Glorious
            ["glorious_core"] = new SoftwareInfo
            {
                Name = "Glorious CORE",
                DownloadUrl = "https://www.gloriousgaming.com/pages/glorious-core",
                Description = "Glorious mouse and keyboard software",
                SupportedBrands = new[] { "glorious" },
                SupportedTypes = new[] { AccessoryType.Mouse, AccessoryType.Keyboard },
                IconKey = "glorious"
            },

            // ROCCAT
            ["roccat_swarm"] = new SoftwareInfo
            {
                Name = "ROCCAT Swarm",
                DownloadUrl = "https://www.roccat.com/en-US/Software",
                Description = "ROCCAT peripheral configuration",
                SupportedBrands = new[] { "roccat" },
                SupportedTypes = new[] { AccessoryType.Mouse, AccessoryType.Keyboard, AccessoryType.Headset },
                IconKey = "roccat"
            },

            // Wooting
            ["wooting_wootility"] = new SoftwareInfo
            {
                Name = "Wootility",
                DownloadUrl = "https://wooting.io/wootility",
                Description = "Wooting analog keyboard software",
                SupportedBrands = new[] { "wooting" },
                SupportedTypes = new[] { AccessoryType.Keyboard },
                IconKey = "wooting"
            },

            // Keychron
            ["keychron_launcher"] = new SoftwareInfo
            {
                Name = "Keychron Launcher",
                DownloadUrl = "https://www.keychron.com/pages/keychron-launcher",
                Description = "Keychron keyboard configuration",
                SupportedBrands = new[] { "keychron" },
                SupportedTypes = new[] { AccessoryType.Keyboard },
                IconKey = "keychron"
            },

            // BenQ / Zowie
            ["benq_software"] = new SoftwareInfo
            {
                Name = "BenQ Display Pilot",
                DownloadUrl = "https://www.benq.com/en-us/support/downloads.html",
                Description = "BenQ monitor configuration",
                SupportedBrands = new[] { "benq", "zowie" },
                SupportedTypes = new[] { AccessoryType.Monitor, AccessoryType.Mouse },
                IconKey = "benq"
            },

            // LG
            ["lg_onscreen"] = new SoftwareInfo
            {
                Name = "LG OnScreen Control",
                DownloadUrl = "https://www.lg.com/us/support/monitors",
                Description = "LG monitor settings",
                SupportedBrands = new[] { "lg" },
                SupportedTypes = new[] { AccessoryType.Monitor },
                IconKey = "lg"
            },

            // Samsung
            ["samsung_magician"] = new SoftwareInfo
            {
                Name = "Samsung Easy Setting Box",
                DownloadUrl = "https://displaysolutions.samsung.com/support/easy-setting-box",
                Description = "Samsung monitor configuration",
                SupportedBrands = new[] { "samsung" },
                SupportedTypes = new[] { AccessoryType.Monitor },
                IconKey = "samsung"
            },

            // Dell
            ["dell_display"] = new SoftwareInfo
            {
                Name = "Dell Display Manager",
                DownloadUrl = "https://www.dell.com/support/home/en-us/drivers/driversdetails?driverid=hntky",
                Description = "Dell monitor management",
                SupportedBrands = new[] { "dell" },
                SupportedTypes = new[] { AccessoryType.Monitor },
                IconKey = "dell"
            },

            // Xbox
            ["xbox_accessories"] = new SoftwareInfo
            {
                Name = "Xbox Accessories",
                DownloadUrl = "https://www.microsoft.com/store/apps/9nblggh30xj3",
                Description = "Xbox controller configuration",
                SupportedBrands = new[] { "microsoft", "xbox" },
                SupportedTypes = new[] { AccessoryType.Controller },
                IconKey = "xbox"
            },

            // PlayStation (DS4/DualSense on PC)
            ["ds4windows"] = new SoftwareInfo
            {
                Name = "DS4Windows",
                DownloadUrl = "https://ds4-windows.com/",
                Description = "PlayStation controller on PC",
                SupportedBrands = new[] { "sony", "playstation" },
                SupportedTypes = new[] { AccessoryType.Controller },
                IconKey = "playstation"
            },

            // 8BitDo
            ["8bitdo_ultimate"] = new SoftwareInfo
            {
                Name = "8BitDo Ultimate Software",
                DownloadUrl = "https://support.8bitdo.com/ultimate-software.html",
                Description = "8BitDo controller configuration",
                SupportedBrands = new[] { "8bitdo" },
                SupportedTypes = new[] { AccessoryType.Controller },
                IconKey = "8bitdo"
            },

            // Thrustmaster
            ["thrustmaster_drivers"] = new SoftwareInfo
            {
                Name = "Thrustmaster Drivers",
                DownloadUrl = "https://support.thrustmaster.com/en/",
                Description = "Racing wheel and flight stick drivers",
                SupportedBrands = new[] { "thrustmaster" },
                SupportedTypes = new[] { AccessoryType.Controller },
                IconKey = "thrustmaster"
            },

            // Fanatec
            ["fanatec_drivers"] = new SoftwareInfo
            {
                Name = "Fanatec Driver Package",
                DownloadUrl = "https://fanatec.com/us-en/driver",
                Description = "Fanatec racing wheel drivers",
                SupportedBrands = new[] { "fanatec" },
                SupportedTypes = new[] { AccessoryType.Controller },
                IconKey = "fanatec"
            },

            // Creative
            ["creative_software"] = new SoftwareInfo
            {
                Name = "Creative App",
                DownloadUrl = "https://us.creative.com/creative-app/",
                Description = "Creative audio device control",
                SupportedBrands = new[] { "creative", "creative technology" },
                SupportedTypes = new[] { AccessoryType.Speakers, AccessoryType.Headset },
                IconKey = "creative"
            },

            // JBL
            ["jbl_quantumengine"] = new SoftwareInfo
            {
                Name = "JBL QuantumENGINE",
                DownloadUrl = "https://www.jbl.com/quantum/quantum-engine.html",
                Description = "JBL Quantum gaming headset software",
                SupportedBrands = new[] { "jbl" },
                SupportedTypes = new[] { AccessoryType.Headset },
                IconKey = "jbl"
            },

            // Plantronics / Poly
            ["plantronics_hub"] = new SoftwareInfo
            {
                Name = "Poly Lens",
                DownloadUrl = "https://www.poly.com/us/en/products/services/cloud/poly-lens/app",
                Description = "Plantronics/Poly headset management",
                SupportedBrands = new[] { "plantronics", "poly" },
                SupportedTypes = new[] { AccessoryType.Headset },
                IconKey = "plantronics"
            },

            // Shure
            ["shure_plus"] = new SoftwareInfo
            {
                Name = "Shure Plus MOTIV",
                DownloadUrl = "https://www.shure.com/en-US/products/software/shure_plus_motiv_desktop",
                Description = "Shure microphone configuration",
                SupportedBrands = new[] { "shure" },
                SupportedTypes = new[] { AccessoryType.Microphone },
                IconKey = "shure"
            },

            // Behringer
            ["behringer_control"] = new SoftwareInfo
            {
                Name = "Behringer USB Audio Control Panel",
                DownloadUrl = "https://www.behringer.com/downloads.html",
                Description = "Behringer audio interface drivers",
                SupportedBrands = new[] { "behringer" },
                SupportedTypes = new[] { AccessoryType.Microphone, AccessoryType.Speakers },
                IconKey = "behringer"
            },

            // Generic Webcam (Logitech covers most)
            ["logitech_capture"] = new SoftwareInfo
            {
                Name = "Logitech Capture",
                DownloadUrl = "https://www.logitech.com/en-us/software/capture.html",
                Description = "Logitech webcam streaming software",
                SupportedBrands = new[] { "logitech" },
                SupportedTypes = new[] { AccessoryType.Webcam },
                IconKey = "logitech"
            }
        };

        #endregion

        #region Brand to Software Mapping

        // Direct brand to software key mapping for quick lookup
        private static readonly Dictionary<string, string> BrandToSoftware = new(StringComparer.OrdinalIgnoreCase)
        {
            // Gaming Peripherals
            { "logitech", "logitech_ghub" },
            { "logitech g", "logitech_ghub" },
            { "razer", "razer_synapse" },
            { "corsair", "corsair_icue" },
            { "steelseries", "steelseries_gg" },
            { "hyperx", "hyperx_ngenuity" },
            { "kingston/hyperx", "hyperx_ngenuity" },
            { "asus", "asus_armoury" },
            { "asus rog", "asus_armoury" },
            { "rog", "asus_armoury" },
            { "msi", "msi_center" },
            { "nzxt", "nzxt_cam" },
            { "cooler master", "coolermaster_masterplus" },
            { "coolermaster", "coolermaster_masterplus" },
            { "glorious", "glorious_core" },
            { "roccat", "roccat_swarm" },
            { "wooting", "wooting_wootility" },
            { "keychron", "keychron_launcher" },

            // Audio
            { "elgato", "elgato_software" },
            { "blue", "blue_sherpa" },
            { "blue microphones", "blue_sherpa" },
            { "focusrite", "focusrite_control" },
            { "rode", "rode_central" },
            { "audio-technica", "audiotechnica_connect" },
            { "audiotechnica", "audiotechnica_connect" },
            { "sennheiser", "sennheiser_gaming" },
            { "epos", "sennheiser_gaming" },
            { "turtle beach", "turtlebeach_hub" },
            { "astro", "astro_command" },
            { "astro gaming", "astro_command" },
            { "creative", "creative_software" },
            { "creative technology", "creative_software" },
            { "jbl", "jbl_quantumengine" },
            { "plantronics", "plantronics_hub" },
            { "poly", "plantronics_hub" },
            { "shure", "shure_plus" },
            { "behringer", "behringer_control" },

            // Monitors
            { "benq", "benq_software" },
            { "zowie", "benq_software" },
            { "zowie/benq", "benq_software" },
            { "lg", "lg_onscreen" },
            { "lg display", "lg_onscreen" },
            { "samsung", "samsung_magician" },
            { "dell", "dell_display" },

            // Controllers
            { "microsoft", "xbox_accessories" },
            { "xbox", "xbox_accessories" },
            { "sony", "ds4windows" },
            { "playstation", "ds4windows" },
            { "8bitdo", "8bitdo_ultimate" },
            { "thrustmaster", "thrustmaster_drivers" },
            { "fanatec", "fanatec_drivers" }
        };

        #endregion

        #region Public Methods

        /// <summary>
        /// Get software recommendation for an accessory based on brand and type
        /// </summary>
        public SoftwareInfo? GetSoftwareForAccessory(AccessoryInfo accessory)
        {
            if (accessory == null) return null;

            // Try direct brand match first
            var brand = accessory.Manufacturer?.ToLowerInvariant()?.Trim() ?? "";

            if (!string.IsNullOrEmpty(brand) && BrandToSoftware.TryGetValue(brand, out var softwareKey))
            {
                if (SoftwareDatabase.TryGetValue(softwareKey, out var software))
                {
                    // Verify this software supports the accessory type
                    if (software.SupportedTypes.Contains(accessory.Type) ||
                        software.SupportedTypes.Contains(AccessoryType.Other))
                    {
                        return software;
                    }
                }
            }

            // Try partial brand match
            foreach (var mapping in BrandToSoftware)
            {
                if (brand.Contains(mapping.Key, StringComparison.OrdinalIgnoreCase) ||
                    mapping.Key.Contains(brand, StringComparison.OrdinalIgnoreCase))
                {
                    if (SoftwareDatabase.TryGetValue(mapping.Value, out var software))
                    {
                        if (software.SupportedTypes.Contains(accessory.Type) ||
                            software.SupportedTypes.Contains(AccessoryType.Other))
                        {
                            return software;
                        }
                    }
                }
            }

            // Try finding by supported brand in software database
            foreach (var software in SoftwareDatabase.Values)
            {
                if (software.SupportedBrands.Any(b =>
                    brand.Contains(b, StringComparison.OrdinalIgnoreCase) ||
                    b.Contains(brand, StringComparison.OrdinalIgnoreCase)))
                {
                    if (software.SupportedTypes.Contains(accessory.Type) ||
                        software.SupportedTypes.Contains(AccessoryType.Other))
                    {
                        return software;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Apply software recommendation to accessory if not already set
        /// </summary>
        public void EnrichAccessoryWithSoftware(AccessoryInfo accessory)
        {
            if (accessory == null) return;

            // Skip if already has software from catalog
            if (!string.IsNullOrEmpty(accessory.SoftwareName) &&
                !string.IsNullOrEmpty(accessory.SoftwareDownloadUrl))
            {
                return;
            }

            var software = GetSoftwareForAccessory(accessory);
            if (software != null)
            {
                accessory.SoftwareName = software.Name;
                accessory.SoftwareDownloadUrl = software.DownloadUrl;
            }
        }

        /// <summary>
        /// Enrich multiple accessories with software recommendations
        /// </summary>
        public void EnrichAccessoriesWithSoftware(IEnumerable<AccessoryInfo> accessories)
        {
            foreach (var accessory in accessories)
            {
                EnrichAccessoryWithSoftware(accessory);
            }
        }

        /// <summary>
        /// Get all unique software needed for a collection of accessories
        /// </summary>
        public List<SoftwareInfo> GetRequiredSoftware(IEnumerable<AccessoryInfo> accessories)
        {
            var softwareSet = new HashSet<string>();
            var result = new List<SoftwareInfo>();

            foreach (var accessory in accessories)
            {
                var software = GetSoftwareForAccessory(accessory);
                if (software != null && !softwareSet.Contains(software.Name))
                {
                    softwareSet.Add(software.Name);
                    result.Add(software);
                }
            }

            return result.OrderBy(s => s.Name).ToList();
        }

        /// <summary>
        /// Get all available software in the database
        /// </summary>
        public IReadOnlyCollection<SoftwareInfo> GetAllSoftware()
        {
            return SoftwareDatabase.Values.ToList();
        }

        /// <summary>
        /// Get software by key
        /// </summary>
        public SoftwareInfo? GetSoftwareByKey(string key)
        {
            return SoftwareDatabase.TryGetValue(key, out var software) ? software : null;
        }

        #endregion
    }
}
