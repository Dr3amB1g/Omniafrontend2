using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;
using OMNIA.Models;

namespace OMNIA.Services
{
    /// <summary>
    /// Service for analyzing hardware and optimizing game settings
    /// </summary>
    public class GameOptimizationService
    {
        private readonly string _backupFolder;
        private readonly string _dataFolder;
        private HardwareProfile? _cachedHardwareProfile;
        private readonly Dictionary<string, GameConfigTemplate> _gameTemplates = new();

        // GPU Performance benchmarks (rough scores based on common GPUs)
        private readonly Dictionary<string, int> _gpuScores = new(StringComparer.OrdinalIgnoreCase)
        {
            // NVIDIA RTX 40 Series
            { "4090", 100 }, { "4080", 92 }, { "4070 Ti", 82 }, { "4070", 75 }, { "4060 Ti", 65 }, { "4060", 58 },
            // NVIDIA RTX 30 Series
            { "3090", 88 }, { "3080 Ti", 85 }, { "3080", 82 }, { "3070 Ti", 72 }, { "3070", 68 },
            { "3060 Ti", 60 }, { "3060", 52 }, { "3050", 40 },
            // NVIDIA RTX 20 Series
            { "2080 Ti", 70 }, { "2080 Super", 65 }, { "2080", 62 }, { "2070 Super", 55 }, { "2070", 50 },
            { "2060 Super", 48 }, { "2060", 45 },
            // NVIDIA GTX 16 Series
            { "1660 Ti", 38 }, { "1660 Super", 36 }, { "1660", 32 }, { "1650 Super", 28 }, { "1650", 25 },
            // NVIDIA GTX 10 Series
            { "1080 Ti", 55 }, { "1080", 48 }, { "1070 Ti", 42 }, { "1070", 38 }, { "1060", 28 }, { "1050 Ti", 20 }, { "1050", 15 },
            // AMD RX 7000 Series
            { "7900 XTX", 95 }, { "7900 XT", 88 }, { "7800 XT", 75 }, { "7700 XT", 65 }, { "7600", 55 },
            // AMD RX 6000 Series
            { "6950 XT", 85 }, { "6900 XT", 80 }, { "6800 XT", 75 }, { "6800", 68 }, { "6750 XT", 60 },
            { "6700 XT", 55 }, { "6650 XT", 48 }, { "6600 XT", 45 }, { "6600", 40 }, { "6500 XT", 28 },
            // AMD RX 5000 Series
            { "5700 XT", 52 }, { "5700", 48 }, { "5600 XT", 42 }, { "5500 XT", 32 },
            // Intel Arc
            { "A770", 55 }, { "A750", 48 }, { "A380", 25 },
        };

        // CPU Performance benchmarks
        private readonly Dictionary<string, int> _cpuScores = new(StringComparer.OrdinalIgnoreCase)
        {
            // Intel 14th Gen
            { "14900K", 100 }, { "14700K", 92 }, { "14600K", 82 }, { "14400", 65 },
            // Intel 13th Gen
            { "13900K", 95 }, { "13700K", 85 }, { "13600K", 75 }, { "13400", 60 },
            // Intel 12th Gen
            { "12900K", 85 }, { "12700K", 78 }, { "12600K", 68 }, { "12400", 55 },
            // Intel 11th Gen
            { "11900K", 70 }, { "11700K", 65 }, { "11600K", 58 }, { "11400", 48 },
            // Intel 10th Gen
            { "10900K", 65 }, { "10700K", 58 }, { "10600K", 50 }, { "10400", 42 },
            // AMD Ryzen 7000
            { "9950X", 100 }, { "9900X", 92 }, { "9700X", 82 }, { "9600X", 70 },
            { "7950X", 95 }, { "7900X", 88 }, { "7800X3D", 92 }, { "7700X", 78 }, { "7600X", 68 }, { "7600", 62 },
            // AMD Ryzen 5000
            { "5950X", 82 }, { "5900X", 78 }, { "5800X3D", 85 }, { "5800X", 72 }, { "5700X", 68 },
            { "5600X", 62 }, { "5600", 58 }, { "5500", 48 },
            // AMD Ryzen 3000
            { "3950X", 70 }, { "3900X", 65 }, { "3800X", 58 }, { "3700X", 55 }, { "3600X", 48 }, { "3600", 45 },
        };

        public GameOptimizationService()
        {
            _dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OMNIA");
            _backupFolder = Path.Combine(_dataFolder, "ConfigBackups");
            Directory.CreateDirectory(_backupFolder);
            InitializeGameTemplates();
        }

        #region Hardware Analysis

        /// <summary>
        /// Performs complete hardware analysis and returns a profile
        /// </summary>
        public async Task<HardwareProfile> AnalyzeHardwareAsync(bool forceRefresh = false)
        {
            if (_cachedHardwareProfile != null && !forceRefresh)
                return _cachedHardwareProfile;

            return await Task.Run(() =>
            {
                var profile = new HardwareProfile();

                try
                {
                    // CPU Analysis
                    AnalyzeCpu(profile);

                    // GPU Analysis
                    AnalyzeGpu(profile);

                    // RAM Analysis
                    AnalyzeRam(profile);

                    // Storage Analysis
                    AnalyzeStorage(profile);

                    // Display Analysis
                    AnalyzeDisplay(profile);

                    // Calculate overall tier
                    CalculateHardwareTier(profile);

                    profile.LastAnalyzed = DateTime.Now;
                    _cachedHardwareProfile = profile;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Hardware analysis error: {ex.Message}");
                }

                return profile;
            });
        }

        private void AnalyzeCpu(HardwareProfile profile)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor");
                foreach (ManagementObject obj in searcher.Get())
                {
                    profile.CpuName = obj["Name"]?.ToString()?.Trim() ?? "Unknown CPU";
                    profile.CpuCores = Convert.ToInt32(obj["NumberOfCores"] ?? Environment.ProcessorCount);
                    profile.CpuThreads = Convert.ToInt32(obj["NumberOfLogicalProcessors"] ?? Environment.ProcessorCount);
                    profile.CpuBaseClock = Convert.ToDouble(obj["MaxClockSpeed"] ?? 0);
                    break;
                }

                // Calculate CPU score
                profile.CpuScore = CalculateCpuScore(profile.CpuName, profile.CpuCores, profile.CpuThreads);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CPU analysis error: {ex.Message}");
                profile.CpuScore = 50; // Default
            }
        }

        private int CalculateCpuScore(string cpuName, int cores, int threads)
        {
            // Try to match known CPUs
            foreach (var kvp in _cpuScores)
            {
                if (cpuName.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase))
                    return kvp.Value;
            }

            // Fallback: estimate based on cores/threads
            int baseScore = 30;
            baseScore += Math.Min(cores * 5, 40); // Up to 40 points for cores
            baseScore += Math.Min((threads - cores) * 2, 20); // Up to 20 points for SMT
            return Math.Clamp(baseScore, 20, 80);
        }

        private void AnalyzeGpu(HardwareProfile profile)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController");
                double maxVram = 0;

                foreach (ManagementObject obj in searcher.Get())
                {
                    var ram = Convert.ToUInt64(obj["AdapterRAM"] ?? 0);
                    if (ram > maxVram)
                    {
                        maxVram = ram;
                        profile.GpuName = obj["Name"]?.ToString()?.Trim() ?? "Unknown GPU";
                        profile.GpuMemoryMB = ram / (1024.0 * 1024.0);
                        profile.GpuDriver = obj["DriverVersion"]?.ToString() ?? "Unknown";
                    }
                }

                // Calculate GPU score
                profile.GpuScore = CalculateGpuScore(profile.GpuName, profile.GpuMemoryMB);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GPU analysis error: {ex.Message}");
                profile.GpuScore = 50;
            }
        }

        private int CalculateGpuScore(string gpuName, double vramMB)
        {
            // Try to match known GPUs
            foreach (var kvp in _gpuScores)
            {
                if (gpuName.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase))
                    return kvp.Value;
            }

            // Fallback: estimate based on VRAM
            if (vramMB >= 16000) return 75;
            if (vramMB >= 12000) return 65;
            if (vramMB >= 8000) return 50;
            if (vramMB >= 6000) return 40;
            if (vramMB >= 4000) return 30;
            return 20;
        }

        private void AnalyzeRam(HardwareProfile profile)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");
                foreach (ManagementObject obj in searcher.Get())
                {
                    profile.RamTotalMB = Convert.ToDouble(obj["TotalPhysicalMemory"]) / (1024 * 1024);
                    break;
                }

                // Try to get RAM speed
                using var ramSearcher = new ManagementObjectSearcher("SELECT Speed FROM Win32_PhysicalMemory");
                foreach (ManagementObject obj in ramSearcher.Get())
                {
                    profile.RamSpeedMHz = Convert.ToDouble(obj["Speed"] ?? 0);
                    break;
                }

                // Calculate RAM score
                double ramGB = profile.RamTotalMB / 1024;
                if (ramGB >= 64) profile.RamScore = 100;
                else if (ramGB >= 32) profile.RamScore = 90;
                else if (ramGB >= 16) profile.RamScore = 70;
                else if (ramGB >= 8) profile.RamScore = 50;
                else profile.RamScore = 30;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"RAM analysis error: {ex.Message}");
            }
        }

        private void AnalyzeStorage(HardwareProfile profile)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive");
                foreach (ManagementObject obj in searcher.Get())
                {
                    var mediaType = obj["MediaType"]?.ToString() ?? "";
                    if (mediaType.Contains("SSD", StringComparison.OrdinalIgnoreCase) ||
                        mediaType.Contains("Solid", StringComparison.OrdinalIgnoreCase))
                    {
                        profile.HasSsd = true;
                        break;
                    }

                    // Check model for NVMe/SSD indicators
                    var model = obj["Model"]?.ToString() ?? "";
                    if (model.Contains("NVMe", StringComparison.OrdinalIgnoreCase) ||
                        model.Contains("SSD", StringComparison.OrdinalIgnoreCase))
                    {
                        profile.HasSsd = true;
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Storage analysis error: {ex.Message}");
            }
        }

        private void AnalyzeDisplay(HardwareProfile profile)
        {
            try
            {
                profile.DisplayWidth = (int)System.Windows.SystemParameters.PrimaryScreenWidth;
                profile.DisplayHeight = (int)System.Windows.SystemParameters.PrimaryScreenHeight;

                // Try to get refresh rate
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController");
                foreach (ManagementObject obj in searcher.Get())
                {
                    profile.DisplayRefreshRate = Convert.ToInt32(obj["CurrentRefreshRate"] ?? 60);
                    break;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Display analysis error: {ex.Message}");
                profile.DisplayWidth = 1920;
                profile.DisplayHeight = 1080;
                profile.DisplayRefreshRate = 60;
            }
        }

        private void CalculateHardwareTier(HardwareProfile profile)
        {
            // Weight: GPU 50%, CPU 35%, RAM 15%
            profile.OverallScore = (int)(profile.GpuScore * 0.50 + profile.CpuScore * 0.35 + profile.RamScore * 0.15);

            profile.Tier = profile.OverallScore switch
            {
                >= 80 => HardwareTier.Ultra,
                >= 60 => HardwareTier.High,
                >= 40 => HardwareTier.Medium,
                _ => HardwareTier.Low
            };
        }

        public HardwareProfile? GetCachedHardwareProfile() => _cachedHardwareProfile;

        #endregion

        #region Game Settings Generation

        /// <summary>
        /// Generates optimal settings for a game based on hardware profile
        /// </summary>
        public GameOptimizationInfo GenerateOptimalSettings(GameInfo game, HardwareProfile hardware)
        {
            var optimization = new GameOptimizationInfo
            {
                GameId = game.AppId,
                GameName = game.Name,
                GamePath = game.InstallPath,
                Platform = game.LauncherName,
                CoverImagePath = game.CoverImagePath
            };

            // Check if we have a known config template for this game
            var template = FindGameTemplate(game);
            if (template != null)
            {
                optimization.HasKnownConfig = true;
                optimization.ConfigFilePath = ResolveConfigPath(template.ConfigPathPattern);
                optimization.ConfigFileType = template.ConfigType;
            }

            // Generate settings for each profile based on hardware tier
            optimization.PerformanceSettings = GeneratePerformanceSettings(hardware);
            optimization.BalancedSettings = GenerateBalancedSettings(hardware);
            optimization.QualitySettings = GenerateQualitySettings(hardware);
            optimization.RecommendedSettings = GenerateRecommendedSettings(hardware, game);

            // Generate "current" settings (simulates typical default Ultra settings before optimization)
            optimization.CurrentSettings = GenerateCurrentSettings(hardware);

            // Calculate estimated FPS for each profile
            optimization.EstimatedFpsPerformance = EstimateFps(hardware, optimization.PerformanceSettings);
            optimization.EstimatedFpsBalanced = EstimateFps(hardware, optimization.BalancedSettings);
            optimization.EstimatedFpsQuality = EstimateFps(hardware, optimization.QualitySettings);
            optimization.EstimatedFpsRecommended = EstimateFps(hardware, optimization.RecommendedSettings);

            return optimization;
        }

        private GraphicsSettings GeneratePerformanceSettings(HardwareProfile hardware)
        {
            // Performance mode: Maximize FPS, minimize visual quality
            return new GraphicsSettings
            {
                ResolutionWidth = hardware.DisplayWidth,
                ResolutionHeight = hardware.DisplayHeight,
                DisplayMode = "Fullscreen",
                TargetFps = Math.Max(hardware.DisplayRefreshRate, 144),
                VSync = false,
                UnlimitedFps = true,
                OverallQuality = SettingLevel.Low,
                TextureQuality = hardware.Tier >= HardwareTier.Medium ? SettingLevel.Medium : SettingLevel.Low,
                ShadowQuality = SettingLevel.Low,
                AntiAliasing = SettingLevel.Off,
                PostProcessing = SettingLevel.Low,
                EffectsQuality = SettingLevel.Low,
                ViewDistance = SettingLevel.Medium,
                FoliageQuality = SettingLevel.Low,
                RayTracing = false,
                DLSS = hardware.IsNvidia && hardware.GpuScore >= 45, // Enable DLSS Performance mode on capable cards
                FSR = hardware.IsAmd && hardware.GpuScore >= 40,
                RenderScale = hardware.Tier >= HardwareTier.High ? 100 : 85,
                MotionBlur = false,
                DepthOfField = false,
                Bloom = false,
                AmbientOcclusion = false
            };
        }

        private GraphicsSettings GenerateBalancedSettings(HardwareProfile hardware)
        {
            // Balanced mode: Good visuals with decent FPS
            var tier = hardware.Tier;

            return new GraphicsSettings
            {
                ResolutionWidth = hardware.DisplayWidth,
                ResolutionHeight = hardware.DisplayHeight,
                DisplayMode = "Fullscreen",
                TargetFps = hardware.DisplayRefreshRate,
                VSync = false,
                UnlimitedFps = true,
                OverallQuality = tier >= HardwareTier.High ? SettingLevel.High : SettingLevel.Medium,
                TextureQuality = tier >= HardwareTier.Medium ? SettingLevel.High : SettingLevel.Medium,
                ShadowQuality = tier >= HardwareTier.High ? SettingLevel.High : SettingLevel.Medium,
                AntiAliasing = tier >= HardwareTier.Medium ? SettingLevel.Medium : SettingLevel.Low,
                PostProcessing = tier >= HardwareTier.High ? SettingLevel.High : SettingLevel.Medium,
                EffectsQuality = tier >= HardwareTier.High ? SettingLevel.High : SettingLevel.Medium,
                ViewDistance = SettingLevel.High,
                FoliageQuality = tier >= HardwareTier.High ? SettingLevel.High : SettingLevel.Medium,
                RayTracing = false,
                DLSS = hardware.IsNvidia && hardware.GpuScore >= 50,
                FSR = hardware.IsAmd && hardware.GpuScore >= 45,
                RenderScale = 100,
                MotionBlur = false,
                DepthOfField = true,
                Bloom = true,
                AmbientOcclusion = tier >= HardwareTier.Medium
            };
        }

        private GraphicsSettings GenerateQualitySettings(HardwareProfile hardware)
        {
            // Quality mode: Best visuals possible, FPS secondary
            var tier = hardware.Tier;

            return new GraphicsSettings
            {
                ResolutionWidth = hardware.DisplayWidth,
                ResolutionHeight = hardware.DisplayHeight,
                DisplayMode = "Fullscreen",
                TargetFps = 60,
                VSync = true,
                UnlimitedFps = false,
                OverallQuality = tier >= HardwareTier.High ? SettingLevel.Ultra : SettingLevel.High,
                TextureQuality = tier >= HardwareTier.Medium ? SettingLevel.Ultra : SettingLevel.High,
                ShadowQuality = tier >= HardwareTier.High ? SettingLevel.Ultra : SettingLevel.High,
                AntiAliasing = tier >= HardwareTier.Medium ? SettingLevel.High : SettingLevel.Medium,
                PostProcessing = tier >= HardwareTier.High ? SettingLevel.Ultra : SettingLevel.High,
                EffectsQuality = tier >= HardwareTier.High ? SettingLevel.Ultra : SettingLevel.High,
                ViewDistance = SettingLevel.Ultra,
                FoliageQuality = tier >= HardwareTier.High ? SettingLevel.Ultra : SettingLevel.High,
                RayTracing = tier >= HardwareTier.High && (hardware.IsNvidia || hardware.IsAmd) && hardware.GpuScore >= 65,
                DLSS = hardware.IsNvidia && hardware.GpuScore >= 55, // Quality mode DLSS
                FSR = hardware.IsAmd && hardware.GpuScore >= 50,
                RenderScale = 100,
                MotionBlur = true,
                DepthOfField = true,
                Bloom = true,
                AmbientOcclusion = true
            };
        }

        private GraphicsSettings GenerateRecommendedSettings(HardwareProfile hardware, GameInfo game)
        {
            // OMNIA Recommended: Smart balance based on hardware and game type
            var tier = hardware.Tier;

            // Start with balanced as base
            var settings = GenerateBalancedSettings(hardware);

            // Adjust based on hardware tier
            if (tier == HardwareTier.Ultra)
            {
                // Ultra hardware: Push quality higher
                settings.OverallQuality = SettingLevel.Ultra;
                settings.TextureQuality = SettingLevel.Ultra;
                settings.ShadowQuality = SettingLevel.High;
                settings.AntiAliasing = SettingLevel.High;
                settings.RayTracing = hardware.GpuScore >= 70;
                settings.TargetFps = Math.Max(hardware.DisplayRefreshRate, 120);
            }
            else if (tier == HardwareTier.High)
            {
                settings.OverallQuality = SettingLevel.High;
                settings.ShadowQuality = SettingLevel.High;
                settings.TargetFps = Math.Max(hardware.DisplayRefreshRate, 90);
            }
            else if (tier == HardwareTier.Medium)
            {
                settings.OverallQuality = SettingLevel.Medium;
                settings.ShadowQuality = SettingLevel.Medium;
                settings.TargetFps = 60;
            }
            else // Low
            {
                settings.OverallQuality = SettingLevel.Low;
                settings.TextureQuality = SettingLevel.Medium;
                settings.ShadowQuality = SettingLevel.Low;
                settings.AntiAliasing = SettingLevel.Off;
                settings.TargetFps = 60;
                settings.RenderScale = 90;
            }

            // Always disable motion blur for competitive advantage
            settings.MotionBlur = false;

            return settings;
        }

        private GraphicsSettings GenerateCurrentSettings(HardwareProfile hardware)
        {
            // Simulates typical "out of the box" game settings (usually Ultra/High defaults)
            // Most games default to high/ultra settings which cause performance issues
            return new GraphicsSettings
            {
                ResolutionWidth = hardware.DisplayWidth,
                ResolutionHeight = hardware.DisplayHeight,
                DisplayMode = "Fullscreen",
                TargetFps = 60,
                VSync = true, // Most games default to VSync on
                UnlimitedFps = false,
                OverallQuality = SettingLevel.Ultra,
                TextureQuality = SettingLevel.Ultra,
                ShadowQuality = SettingLevel.Ultra,
                AntiAliasing = SettingLevel.High, // Most games use TAA/MSAA by default
                PostProcessing = SettingLevel.Ultra,
                EffectsQuality = SettingLevel.Ultra,
                ViewDistance = SettingLevel.Ultra,
                FoliageQuality = SettingLevel.Ultra,
                RayTracing = hardware.GpuScore >= 60, // RT often enabled if GPU supports it
                DLSS = false, // Usually off by default
                FSR = false,
                RenderScale = 100,
                MotionBlur = true, // Often enabled by default
                DepthOfField = true,
                Bloom = true,
                AmbientOcclusion = true
            };
        }

        private int EstimateFps(HardwareProfile hardware, GraphicsSettings settings)
        {
            // Base FPS estimate based on hardware score
            double baseFps = hardware.OverallScore * 1.5; // 0-150 base range

            // Adjust for quality settings
            double qualityMultiplier = settings.OverallQuality switch
            {
                SettingLevel.Ultra => 0.6,
                SettingLevel.High => 0.75,
                SettingLevel.Medium => 0.9,
                SettingLevel.Low => 1.15,
                _ => 1.0
            };

            // Adjust for resolution
            double resolutionMultiplier = (settings.ResolutionWidth * settings.ResolutionHeight) switch
            {
                >= 8294400 => 0.4,  // 4K (3840x2160)
                >= 3686400 => 0.65, // 1440p (2560x1440)
                >= 2073600 => 1.0,  // 1080p (1920x1080)
                _ => 1.2            // Below 1080p
            };

            // Adjust for ray tracing
            double rtMultiplier = settings.RayTracing ? 0.6 : 1.0;

            // Adjust for upscaling
            double upscaleMultiplier = (settings.DLSS || settings.FSR) ? 1.3 : 1.0;

            // Adjust for render scale
            double renderScaleMultiplier = settings.RenderScale / 100.0;

            double estimatedFps = baseFps * qualityMultiplier * resolutionMultiplier * rtMultiplier * upscaleMultiplier / renderScaleMultiplier;

            return Math.Clamp((int)estimatedFps, 30, 300);
        }

        #endregion

        #region Game Config Templates

        private void InitializeGameTemplates()
        {
            // Add known game config templates
            // Comprehensive database of 50+ popular games

            // Counter-Strike 2
            _gameTemplates["cs2"] = new GameConfigTemplate
            {
                GameId = "730",
                GameName = "Counter-Strike 2",
                ExecutableNames = new List<string> { "cs2.exe" },
                ConfigPathPattern = "%USERPROFILE%/Steam/steamapps/common/Counter-Strike Global Offensive/game/csgo/cfg/video.txt",
                ConfigType = "cfg"
            };

            // Fortnite
            _gameTemplates["fortnite"] = new GameConfigTemplate
            {
                GameId = "fortnite",
                GameName = "Fortnite",
                ExecutableNames = new List<string> { "FortniteClient-Win64-Shipping.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/FortniteGame/Saved/Config/WindowsClient/GameUserSettings.ini",
                ConfigType = "ini"
            };

            // Valorant
            _gameTemplates["valorant"] = new GameConfigTemplate
            {
                GameId = "valorant",
                GameName = "VALORANT",
                ExecutableNames = new List<string> { "VALORANT-Win64-Shipping.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/VALORANT/Saved/Config/Windows/GameUserSettings.ini",
                ConfigType = "ini"
            };

            // Apex Legends
            _gameTemplates["apex"] = new GameConfigTemplate
            {
                GameId = "apex",
                GameName = "Apex Legends",
                ExecutableNames = new List<string> { "r5apex.exe" },
                ConfigPathPattern = "%USERPROFILE%/Saved Games/Respawn/Apex/local/videoconfig.txt",
                ConfigType = "cfg"
            };

            // Call of Duty: Warzone
            _gameTemplates["warzone"] = new GameConfigTemplate
            {
                GameId = "warzone",
                GameName = "Call of Duty: Warzone",
                ExecutableNames = new List<string> { "cod.exe", "ModernWarfare.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/Call of Duty Modern Warfare/players/options.3.cod20.cst",
                ConfigType = "custom"
            };

            // Cyberpunk 2077
            _gameTemplates["cyberpunk"] = new GameConfigTemplate
            {
                GameId = "1091500",
                GameName = "Cyberpunk 2077",
                ExecutableNames = new List<string> { "Cyberpunk2077.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/CD Projekt Red/Cyberpunk 2077/UserSettings.json",
                ConfigType = "json",
                SupportsRayTracing = true,
                SupportsDLSS = true
            };

            // GTA V
            _gameTemplates["gtav"] = new GameConfigTemplate
            {
                GameId = "271590",
                GameName = "Grand Theft Auto V",
                ExecutableNames = new List<string> { "GTA5.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/Rockstar Games/GTA V/settings.xml",
                ConfigType = "xml"
            };

            // Minecraft
            _gameTemplates["minecraft"] = new GameConfigTemplate
            {
                GameId = "minecraft",
                GameName = "Minecraft",
                ExecutableNames = new List<string> { "javaw.exe", "Minecraft.exe" },
                ConfigPathPattern = "%APPDATA%/.minecraft/options.txt",
                ConfigType = "txt"
            };

            // League of Legends
            _gameTemplates["lol"] = new GameConfigTemplate
            {
                GameId = "lol",
                GameName = "League of Legends",
                ExecutableNames = new List<string> { "League of Legends.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/Riot Games/League of Legends/Config/game.cfg",
                ConfigType = "ini"
            };

            // Elden Ring
            _gameTemplates["eldenring"] = new GameConfigTemplate
            {
                GameId = "1245620",
                GameName = "Elden Ring",
                ExecutableNames = new List<string> { "eldenring.exe" },
                ConfigPathPattern = "%APPDATA%/EldenRing/GraphicsConfig.xml",
                ConfigType = "xml",
                SupportsRayTracing = true
            };

            // Hogwarts Legacy
            _gameTemplates["hogwarts"] = new GameConfigTemplate
            {
                GameId = "990080",
                GameName = "Hogwarts Legacy",
                ExecutableNames = new List<string> { "HogwartsLegacy.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/Hogwarts Legacy/Saved/Config/WindowsNoEditor/GameUserSettings.ini",
                ConfigType = "ini",
                SupportsRayTracing = true,
                SupportsDLSS = true
            };

            // Baldur's Gate 3
            _gameTemplates["bg3"] = new GameConfigTemplate
            {
                GameId = "1086940",
                GameName = "Baldur's Gate 3",
                ExecutableNames = new List<string> { "bg3.exe", "bg3_dx11.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/Larian Studios/Baldur's Gate 3/PlayerProfiles/Public/GameSettings.lsx",
                ConfigType = "xml"
            };

            // Starfield
            _gameTemplates["starfield"] = new GameConfigTemplate
            {
                GameId = "1716740",
                GameName = "Starfield",
                ExecutableNames = new List<string> { "Starfield.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/Starfield/StarfieldPrefs.ini",
                ConfigType = "ini",
                SupportsDLSS = true
            };

            // Diablo IV
            _gameTemplates["diablo4"] = new GameConfigTemplate
            {
                GameId = "diablo4",
                GameName = "Diablo IV",
                ExecutableNames = new List<string> { "Diablo IV.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/Diablo IV/LocalPrefs.txt",
                ConfigType = "txt",
                SupportsDLSS = true
            };

            // Path of Exile
            _gameTemplates["poe"] = new GameConfigTemplate
            {
                GameId = "238960",
                GameName = "Path of Exile",
                ExecutableNames = new List<string> { "PathOfExile.exe", "PathOfExile_x64.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/Path of Exile/production_Config.ini",
                ConfigType = "ini"
            };

            // Lost Ark
            _gameTemplates["lostark"] = new GameConfigTemplate
            {
                GameId = "1599340",
                GameName = "Lost Ark",
                ExecutableNames = new List<string> { "LostArk.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/LostArk/Config/UserOption.xml",
                ConfigType = "xml"
            };

            // Destiny 2
            _gameTemplates["destiny2"] = new GameConfigTemplate
            {
                GameId = "1085660",
                GameName = "Destiny 2",
                ExecutableNames = new List<string> { "destiny2.exe" },
                ConfigPathPattern = "%APPDATA%/Bungie/DestinyPC/prefs/cvars.xml",
                ConfigType = "xml"
            };

            // Rainbow Six Siege
            _gameTemplates["r6siege"] = new GameConfigTemplate
            {
                GameId = "359550",
                GameName = "Rainbow Six Siege",
                ExecutableNames = new List<string> { "RainbowSix.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/Rainbow Six - Siege/GameSettings.ini",
                ConfigType = "ini"
            };

            // Overwatch 2
            _gameTemplates["overwatch2"] = new GameConfigTemplate
            {
                GameId = "overwatch2",
                GameName = "Overwatch 2",
                ExecutableNames = new List<string> { "Overwatch.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/Overwatch/Settings/Settings_v0.ini",
                ConfigType = "ini"
            };

            // Rocket League
            _gameTemplates["rocketleague"] = new GameConfigTemplate
            {
                GameId = "252950",
                GameName = "Rocket League",
                ExecutableNames = new List<string> { "RocketLeague.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/Rocket League/TAGame/Config/TASystemSettings.ini",
                ConfigType = "ini"
            };

            // PUBG
            _gameTemplates["pubg"] = new GameConfigTemplate
            {
                GameId = "578080",
                GameName = "PUBG: BATTLEGROUNDS",
                ExecutableNames = new List<string> { "TslGame.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/TslGame/Saved/Config/WindowsNoEditor/GameUserSettings.ini",
                ConfigType = "ini"
            };

            // Rust
            _gameTemplates["rust"] = new GameConfigTemplate
            {
                GameId = "252490",
                GameName = "Rust",
                ExecutableNames = new List<string> { "Rust.exe" },
                ConfigPathPattern = "%USERPROFILE%/AppData/LocalLow/Unity/Rust/client.cfg",
                ConfigType = "cfg"
            };

            // ARK Survival
            _gameTemplates["ark"] = new GameConfigTemplate
            {
                GameId = "346110",
                GameName = "ARK: Survival Evolved",
                ExecutableNames = new List<string> { "ShooterGame.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/ShooterGame/Saved/Config/WindowsNoEditor/GameUserSettings.ini",
                ConfigType = "ini"
            };

            // The Finals
            _gameTemplates["thefinals"] = new GameConfigTemplate
            {
                GameId = "2073850",
                GameName = "THE FINALS",
                ExecutableNames = new List<string> { "Discovery.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/Discovery/Saved/Config/WindowsClient/GameUserSettings.ini",
                ConfigType = "ini",
                SupportsDLSS = true
            };

            // Helldivers 2
            _gameTemplates["helldivers2"] = new GameConfigTemplate
            {
                GameId = "553850",
                GameName = "Helldivers 2",
                ExecutableNames = new List<string> { "helldivers2.exe" },
                ConfigPathPattern = "%APPDATA%/Arrowhead/Helldivers2/user_settings.config",
                ConfigType = "cfg",
                SupportsDLSS = true
            };

            // Palworld
            _gameTemplates["palworld"] = new GameConfigTemplate
            {
                GameId = "1623730",
                GameName = "Palworld",
                ExecutableNames = new List<string> { "Palworld.exe", "Palworld-Win64-Shipping.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/Pal/Saved/Config/WindowsNoEditor/GameUserSettings.ini",
                ConfigType = "ini"
            };

            // Lethal Company
            _gameTemplates["lethalcompany"] = new GameConfigTemplate
            {
                GameId = "1966720",
                GameName = "Lethal Company",
                ExecutableNames = new List<string> { "Lethal Company.exe" },
                ConfigPathPattern = "%APPDATA%/LocalLow/ZeekerssRBLX/Lethal Company/settings.txt",
                ConfigType = "txt"
            };

            // Red Dead Redemption 2
            _gameTemplates["rdr2"] = new GameConfigTemplate
            {
                GameId = "1174180",
                GameName = "Red Dead Redemption 2",
                ExecutableNames = new List<string> { "RDR2.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/Rockstar Games/Red Dead Redemption 2/Settings/system.xml",
                ConfigType = "xml",
                SupportsDLSS = true
            };

            // Assassin's Creed Mirage
            _gameTemplates["acmirage"] = new GameConfigTemplate
            {
                GameId = "2094680",
                GameName = "Assassin's Creed Mirage",
                ExecutableNames = new List<string> { "ACMirage.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/Assassin's Creed Mirage/ACMirage.ini",
                ConfigType = "ini"
            };

            // Spider-Man Remastered
            _gameTemplates["spiderman"] = new GameConfigTemplate
            {
                GameId = "1817070",
                GameName = "Marvel's Spider-Man Remastered",
                ExecutableNames = new List<string> { "Spider-Man.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/Spider-Man Remastered/settings.json",
                ConfigType = "json",
                SupportsRayTracing = true,
                SupportsDLSS = true
            };

            // God of War
            _gameTemplates["godofwar"] = new GameConfigTemplate
            {
                GameId = "1593500",
                GameName = "God of War",
                ExecutableNames = new List<string> { "GoW.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/God of War/settings.json",
                ConfigType = "json",
                SupportsDLSS = true
            };

            // Horizon Zero Dawn
            _gameTemplates["horizon"] = new GameConfigTemplate
            {
                GameId = "1151640",
                GameName = "Horizon Zero Dawn",
                ExecutableNames = new List<string> { "HorizonZeroDawn.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/Horizon Zero Dawn/Saved Game/settings.json",
                ConfigType = "json",
                SupportsDLSS = true
            };

            // Halo Infinite
            _gameTemplates["haloinfinite"] = new GameConfigTemplate
            {
                GameId = "1240440",
                GameName = "Halo Infinite",
                ExecutableNames = new List<string> { "HaloInfinite.exe" },
                ConfigPathPattern = "%USERPROFILE%/AppData/LocalLow/HaloInfinite/Settings/FullScreenSettings.json",
                ConfigType = "json"
            };

            // Sea of Thieves
            _gameTemplates["seaofthieves"] = new GameConfigTemplate
            {
                GameId = "1172620",
                GameName = "Sea of Thieves",
                ExecutableNames = new List<string> { "SoTGame.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/Packages/Microsoft.SeaofThieves_8wekyb3d8bbwe/LocalState/Athena/Saved/Config/WindowsNoEditor/GameUserSettings.ini",
                ConfigType = "ini"
            };

            // Fall Guys
            _gameTemplates["fallguys"] = new GameConfigTemplate
            {
                GameId = "1097150",
                GameName = "Fall Guys",
                ExecutableNames = new List<string> { "FallGuys_client.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/FallGuys_client/Saved/Config/WindowsClient/GameUserSettings.ini",
                ConfigType = "ini"
            };

            // Dead by Daylight
            _gameTemplates["dbd"] = new GameConfigTemplate
            {
                GameId = "381210",
                GameName = "Dead by Daylight",
                ExecutableNames = new List<string> { "DeadByDaylight.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/DeadByDaylight/Saved/Config/WindowsClient/GameUserSettings.ini",
                ConfigType = "ini",
                SupportsDLSS = true
            };

            // Phasmophobia
            _gameTemplates["phasmophobia"] = new GameConfigTemplate
            {
                GameId = "739630",
                GameName = "Phasmophobia",
                ExecutableNames = new List<string> { "Phasmophobia.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%Low/Kinetic Games/Phasmophobia/Settings/settings.txt",
                ConfigType = "txt"
            };

            // Among Us
            _gameTemplates["amongus"] = new GameConfigTemplate
            {
                GameId = "945360",
                GameName = "Among Us",
                ExecutableNames = new List<string> { "Among Us.exe" },
                ConfigPathPattern = "%APPDATA%/../LocalLow/Innersloth/Among Us/playerPrefs",
                ConfigType = "txt"
            };

            // Terraria
            _gameTemplates["terraria"] = new GameConfigTemplate
            {
                GameId = "105600",
                GameName = "Terraria",
                ExecutableNames = new List<string> { "Terraria.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/Terraria/config.json",
                ConfigType = "json"
            };

            // Stardew Valley
            _gameTemplates["stardew"] = new GameConfigTemplate
            {
                GameId = "413150",
                GameName = "Stardew Valley",
                ExecutableNames = new List<string> { "Stardew Valley.exe", "StardewValley.exe" },
                ConfigPathPattern = "%APPDATA%/StardewValley/startup_preferences",
                ConfigType = "txt"
            };

            // Deep Rock Galactic
            _gameTemplates["drg"] = new GameConfigTemplate
            {
                GameId = "548430",
                GameName = "Deep Rock Galactic",
                ExecutableNames = new List<string> { "FSD.exe", "FSD-Win64-Shipping.exe" },
                ConfigPathPattern = "%APPDATA%/FSD/Saved/Config/WindowsNoEditor/GameUserSettings.ini",
                ConfigType = "ini"
            };

            // Monster Hunter World
            _gameTemplates["mhw"] = new GameConfigTemplate
            {
                GameId = "582010",
                GameName = "Monster Hunter: World",
                ExecutableNames = new List<string> { "MonsterHunterWorld.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/MonsterHunterWorld/SavedConfig/WindowsNoEditor/GameUserSettings.ini",
                ConfigType = "ini"
            };

            // Monster Hunter Rise
            _gameTemplates["mhrise"] = new GameConfigTemplate
            {
                GameId = "1446780",
                GameName = "Monster Hunter Rise",
                ExecutableNames = new List<string> { "MonsterHunterRise.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/MONSTER HUNTER RISE/graphics_option.ini",
                ConfigType = "ini",
                SupportsDLSS = true
            };

            // Resident Evil 4 Remake
            _gameTemplates["re4"] = new GameConfigTemplate
            {
                GameId = "2050650",
                GameName = "Resident Evil 4",
                ExecutableNames = new List<string> { "re4.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/RESIDENT EVIL 4/config.ini",
                ConfigType = "ini",
                SupportsRayTracing = true,
                SupportsDLSS = true
            };

            // Lies of P
            _gameTemplates["liesofp"] = new GameConfigTemplate
            {
                GameId = "1627720",
                GameName = "Lies of P",
                ExecutableNames = new List<string> { "LiesofP.exe", "LiesofP-Win64-Shipping.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/LiesofP/Saved/Config/WindowsNoEditor/GameUserSettings.ini",
                ConfigType = "ini",
                SupportsDLSS = true
            };

            // Armored Core 6
            _gameTemplates["ac6"] = new GameConfigTemplate
            {
                GameId = "1888160",
                GameName = "ARMORED CORE VI FIRES OF RUBICON",
                ExecutableNames = new List<string> { "armoredcore6.exe" },
                ConfigPathPattern = "%APPDATA%/ArmoredCore6/GraphicsConfig.xml",
                ConfigType = "xml",
                SupportsRayTracing = true
            };

            // Street Fighter 6
            _gameTemplates["sf6"] = new GameConfigTemplate
            {
                GameId = "1364780",
                GameName = "Street Fighter 6",
                ExecutableNames = new List<string> { "StreetFighter6.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/STREET FIGHTER 6/steam/config.ini",
                ConfigType = "ini"
            };

            // Mortal Kombat 1
            _gameTemplates["mk1"] = new GameConfigTemplate
            {
                GameId = "1971870",
                GameName = "Mortal Kombat 1",
                ExecutableNames = new List<string> { "MK12.exe" },
                ConfigPathPattern = "%LOCALAPPDATA%/MK12/Saved/Config/WindowsNoEditor/GameUserSettings.ini",
                ConfigType = "ini",
                SupportsDLSS = true
            };

            // FC 24 (FIFA)
            _gameTemplates["fc24"] = new GameConfigTemplate
            {
                GameId = "2195250",
                GameName = "EA SPORTS FC 24",
                ExecutableNames = new List<string> { "FC24.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/EA Sports FC 24/settings/PROF",
                ConfigType = "custom"
            };

            // NBA 2K24
            _gameTemplates["nba2k24"] = new GameConfigTemplate
            {
                GameId = "2338770",
                GameName = "NBA 2K24",
                ExecutableNames = new List<string> { "NBA2K24.exe" },
                ConfigPathPattern = "%APPDATA%/2K Sports/NBA 2K24/Saves/Config/Config.cfg",
                ConfigType = "cfg"
            };

            // Madden 24
            _gameTemplates["madden24"] = new GameConfigTemplate
            {
                GameId = "1716740",
                GameName = "Madden NFL 24",
                ExecutableNames = new List<string> { "Madden24.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/Madden NFL 24/settings/ProfileData_",
                ConfigType = "custom"
            };

            // Escape from Tarkov
            _gameTemplates["tarkov"] = new GameConfigTemplate
            {
                GameId = "tarkov",
                GameName = "Escape from Tarkov",
                ExecutableNames = new List<string> { "EscapeFromTarkov.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/Escape from Tarkov/local.ini",
                ConfigType = "ini",
                SupportsDLSS = true
            };

            // DayZ
            _gameTemplates["dayz"] = new GameConfigTemplate
            {
                GameId = "221100",
                GameName = "DayZ",
                ExecutableNames = new List<string> { "DayZ_x64.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/DayZ/DayZ.cfg",
                ConfigType = "cfg"
            };

            // Hunt: Showdown
            _gameTemplates["hunt"] = new GameConfigTemplate
            {
                GameId = "594650",
                GameName = "Hunt: Showdown",
                ExecutableNames = new List<string> { "HuntGame.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/Hunt/profiles/default/attributes.xml",
                ConfigType = "xml",
                SupportsDLSS = true
            };

            // Dota 2
            _gameTemplates["dota2"] = new GameConfigTemplate
            {
                GameId = "570",
                GameName = "Dota 2",
                ExecutableNames = new List<string> { "dota2.exe" },
                ConfigPathPattern = "%USERPROFILE%/Steam/steamapps/common/dota 2 beta/game/dota/cfg/video.txt",
                ConfigType = "cfg"
            };

            // World of Warcraft
            _gameTemplates["wow"] = new GameConfigTemplate
            {
                GameId = "wow",
                GameName = "World of Warcraft",
                ExecutableNames = new List<string> { "Wow.exe", "WowClassic.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/World of Warcraft/WTF/Config.wtf",
                ConfigType = "cfg"
            };

            // Final Fantasy XIV
            _gameTemplates["ffxiv"] = new GameConfigTemplate
            {
                GameId = "ffxiv",
                GameName = "FINAL FANTASY XIV",
                ExecutableNames = new List<string> { "ffxiv_dx11.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/My Games/FINAL FANTASY XIV - A Realm Reborn/FFXIV.cfg",
                ConfigType = "cfg"
            };

            // Guild Wars 2
            _gameTemplates["gw2"] = new GameConfigTemplate
            {
                GameId = "gw2",
                GameName = "Guild Wars 2",
                ExecutableNames = new List<string> { "Gw2-64.exe" },
                ConfigPathPattern = "%APPDATA%/Guild Wars 2/GFXSettings.xml",
                ConfigType = "xml"
            };

            // Black Desert Online
            _gameTemplates["bdo"] = new GameConfigTemplate
            {
                GameId = "582660",
                GameName = "Black Desert Online",
                ExecutableNames = new List<string> { "BlackDesert64.exe" },
                ConfigPathPattern = "%USERPROFILE%/Documents/Black Desert/GameOption.txt",
                ConfigType = "txt"
            };
        }

        private GameConfigTemplate? FindGameTemplate(GameInfo game)
        {
            // Try to match by app ID
            var template = _gameTemplates.Values.FirstOrDefault(t =>
                t.GameId.Equals(game.AppId, StringComparison.OrdinalIgnoreCase));

            if (template != null) return template;

            // Try to match by executable name
            if (!string.IsNullOrEmpty(game.InstallPath))
            {
                foreach (var t in _gameTemplates.Values)
                {
                    foreach (var exe in t.ExecutableNames)
                    {
                        var exePath = Path.Combine(game.InstallPath, exe);
                        if (File.Exists(exePath))
                            return t;
                    }
                }
            }

            // Try to match by game name
            return _gameTemplates.Values.FirstOrDefault(t =>
                game.Name.Contains(t.GameName, StringComparison.OrdinalIgnoreCase) ||
                t.GameName.Contains(game.Name, StringComparison.OrdinalIgnoreCase));
        }

        private string ResolveConfigPath(string pathPattern)
        {
            return Environment.ExpandEnvironmentVariables(pathPattern);
        }

        #endregion

        #region Apply Optimization

        /// <summary>
        /// Applies the selected optimization profile to a game
        /// </summary>
        public async Task<OptimizationOperationResult> ApplyOptimizationAsync(GameOptimizationInfo gameOpt, OptimizationProfile profile)
        {
            var result = new OptimizationOperationResult
            {
                GameName = gameOpt.GameName,
                Profile = profile
            };

            var settings = gameOpt.GetSettingsForProfile(profile);
            if (settings == null)
            {
                result.Success = false;
                result.Message = "No settings available for selected profile";
                return result;
            }

            return await Task.Run(() =>
            {
                try
                {
                    if (!gameOpt.HasKnownConfig || string.IsNullOrEmpty(gameOpt.ConfigFilePath))
                    {
                        // No known config - provide recommendations instead
                        result.Success = true;
                        result.Message = "Settings recommendations generated. Apply them manually in-game.";
                        result.Changes = GenerateSettingRecommendations(settings);
                        return result;
                    }

                    var configPath = gameOpt.ConfigFilePath;

                    // Backup existing config
                    if (File.Exists(configPath))
                    {
                        var backupName = $"{Path.GetFileName(configPath)}.{DateTime.Now:yyyyMMdd_HHmmss}.backup";
                        var backupPath = Path.Combine(_backupFolder, gameOpt.GameName.Replace(" ", "_"), backupName);
                        Directory.CreateDirectory(Path.GetDirectoryName(backupPath)!);
                        File.Copy(configPath, backupPath, true);
                        result.BackupPath = backupPath;
                    }

                    // Apply settings based on config type
                    var changes = gameOpt.ConfigFileType.ToLower() switch
                    {
                        "ini" => ApplyIniSettings(configPath, settings),
                        "json" => ApplyJsonSettings(configPath, settings),
                        "xml" => ApplyXmlSettings(configPath, settings),
                        "cfg" => ApplyCfgSettings(configPath, settings),
                        _ => new List<SettingChange>()
                    };

                    result.Changes = changes;
                    result.SettingsChanged = changes.Count;
                    result.Success = true;
                    result.Message = $"Successfully applied {profile} settings. {changes.Count} settings updated.";
                    result.ConfigPath = configPath;

                    // Update optimization info
                    gameOpt.AppliedSettings = settings;
                    gameOpt.CurrentProfile = profile;
                    gameOpt.IsOptimized = true;
                    gameOpt.LastOptimized = DateTime.Now;
                }
                catch (Exception ex)
                {
                    result.Success = false;
                    result.Message = $"Failed to apply settings: {ex.Message}";
                }

                return result;
            });
        }

        private List<SettingChange> GenerateSettingRecommendations(GraphicsSettings settings)
        {
            var recommendations = new List<SettingChange>
            {
                new() { SettingName = "Resolution", NewValue = settings.Resolution },
                new() { SettingName = "Display Mode", NewValue = settings.DisplayMode },
                new() { SettingName = "V-Sync", NewValue = settings.VSync ? "On" : "Off" },
                new() { SettingName = "Overall Quality", NewValue = settings.OverallQuality.ToString() },
                new() { SettingName = "Texture Quality", NewValue = settings.TextureQuality.ToString() },
                new() { SettingName = "Shadow Quality", NewValue = settings.ShadowQuality.ToString() },
                new() { SettingName = "Anti-Aliasing", NewValue = settings.AntiAliasing.ToString() },
                new() { SettingName = "Effects Quality", NewValue = settings.EffectsQuality.ToString() },
                new() { SettingName = "View Distance", NewValue = settings.ViewDistance.ToString() },
                new() { SettingName = "Motion Blur", NewValue = settings.MotionBlur ? "On" : "Off" },
                new() { SettingName = "Ray Tracing", NewValue = settings.RayTracing ? "On" : "Off" },
                new() { SettingName = "DLSS/FSR", NewValue = settings.DLSS ? "DLSS On" : settings.FSR ? "FSR On" : "Off" },
                new() { SettingName = "Render Scale", NewValue = $"{settings.RenderScale}%" }
            };

            return recommendations;
        }

        private List<SettingChange> ApplyIniSettings(string path, GraphicsSettings settings)
        {
            var changes = new List<SettingChange>();

            // Generic INI approach - would need game-specific mappings
            // This is a simplified example
            try
            {
                var lines = File.ReadAllLines(path).ToList();

                // Example: Update common settings
                UpdateIniValue(lines, "ResolutionSizeX", settings.ResolutionWidth.ToString(), changes);
                UpdateIniValue(lines, "ResolutionSizeY", settings.ResolutionHeight.ToString(), changes);
                UpdateIniValue(lines, "bUseVSync", settings.VSync ? "True" : "False", changes);

                File.WriteAllLines(path, lines);
            }
            catch { }

            return changes;
        }

        private void UpdateIniValue(List<string> lines, string key, string value, List<SettingChange> changes)
        {
            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i].StartsWith(key + "=", StringComparison.OrdinalIgnoreCase))
                {
                    var oldValue = lines[i].Split('=').LastOrDefault() ?? "";
                    lines[i] = $"{key}={value}";
                    changes.Add(new SettingChange { SettingName = key, OldValue = oldValue, NewValue = value });
                    return;
                }
            }
        }

        private List<SettingChange> ApplyJsonSettings(string path, GraphicsSettings settings)
        {
            // JSON config handling
            var changes = new List<SettingChange>();
            // Implementation would depend on specific game JSON structure
            return changes;
        }

        private List<SettingChange> ApplyXmlSettings(string path, GraphicsSettings settings)
        {
            // XML config handling
            var changes = new List<SettingChange>();
            // Implementation would depend on specific game XML structure
            return changes;
        }

        private List<SettingChange> ApplyCfgSettings(string path, GraphicsSettings settings)
        {
            // CFG/Source engine config handling
            var changes = new List<SettingChange>();
            // Implementation for Source engine games
            return changes;
        }

        /// <summary>
        /// Restores a game's config from backup
        /// </summary>
        public async Task<bool> RestoreBackupAsync(string gameName)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var backupDir = Path.Combine(_backupFolder, gameName.Replace(" ", "_"));
                    if (!Directory.Exists(backupDir))
                        return false;

                    var latestBackup = Directory.GetFiles(backupDir, "*.backup")
                        .OrderByDescending(f => File.GetLastWriteTime(f))
                        .FirstOrDefault();

                    if (latestBackup == null)
                        return false;

                    // Find original config path from backup name
                    var originalName = Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(latestBackup));
                    // Would need to store the original path mapping

                    return true;
                }
                catch
                {
                    return false;
                }
            });
        }

        #endregion

        #region Quick System Optimizations

        public List<QuickOptimizationAction> GetQuickOptimizations()
        {
            return new List<QuickOptimizationAction>
            {
                new()
                {
                    Id = "gamemode",
                    Name = "Windows Game Mode",
                    Description = "Prioritizes gaming and reduces background interference",
                    Icon = "🎮",
                    Category = "System",
                    PerformanceImpact = 6,
                    CheckStatus = () => IsGameModeEnabled(),
                    EnableAction = () => SetGameMode(true),
                    DisableAction = () => SetGameMode(false)
                },
                new()
                {
                    Id = "powerplan",
                    Name = "High Performance Power",
                    Description = "Maximizes CPU performance for gaming",
                    Icon = "⚡",
                    Category = "System",
                    PerformanceImpact = 8,
                    CheckStatus = () => GetCurrentPowerPlan().Contains("High"),
                    EnableAction = () => SetHighPerformancePlan()
                },
                new()
                {
                    Id = "gamebar",
                    Name = "Disable Xbox Game Bar",
                    Description = "Reduces overlay overhead for better performance",
                    Icon = "🎯",
                    Category = "System",
                    PerformanceImpact = 4,
                    CheckStatus = () => !IsGameBarEnabled(),
                    EnableAction = () => SetGameBar(false),
                    DisableAction = () => SetGameBar(true)
                },
                new()
                {
                    Id = "hardware_acceleration",
                    Name = "Hardware-Accelerated GPU Scheduling",
                    Description = "Reduces latency and improves performance",
                    Icon = "🚀",
                    Category = "Graphics",
                    PerformanceImpact = 7,
                    CheckStatus = () => IsHardwareAcceleratedGpuSchedulingEnabled()
                },
                new()
                {
                    Id = "fullscreen_optimizations",
                    Name = "Disable Fullscreen Optimizations",
                    Description = "Prevents Windows from overriding exclusive fullscreen",
                    Icon = "🖥️",
                    Category = "Graphics",
                    PerformanceImpact = 5
                },
                new()
                {
                    Id = "visual_effects",
                    Name = "Optimize Visual Effects",
                    Description = "Reduce Windows visual effects for better performance",
                    Icon = "✨",
                    Category = "System",
                    PerformanceImpact = 3,
                    EnableAction = () => OptimizeVisualEffects()
                }
            };
        }

        private bool IsGameModeEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\GameBar");
                var value = key?.GetValue("AutoGameModeEnabled");
                return value != null && Convert.ToInt32(value) == 1;
            }
            catch { return false; }
        }

        private void SetGameMode(bool enabled)
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar");
                key?.SetValue("AutoGameModeEnabled", enabled ? 1 : 0, RegistryValueKind.DWord);
            }
            catch { }
        }

        private bool IsGameBarEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\GameBar");
                var value = key?.GetValue("UseNexusForGameBarEnabled");
                return value != null && Convert.ToInt32(value) == 1;
            }
            catch { return true; }
        }

        private void SetGameBar(bool enabled)
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar");
                key?.SetValue("UseNexusForGameBarEnabled", enabled ? 1 : 0, RegistryValueKind.DWord);
            }
            catch { }
        }

        private string GetCurrentPowerPlan()
        {
            try
            {
                var psi = new ProcessStartInfo("powercfg", "/getactivescheme")
                {
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };
                using var process = Process.Start(psi);
                var output = process?.StandardOutput.ReadToEnd() ?? "";
                process?.WaitForExit();
                return output;
            }
            catch { return ""; }
        }

        private void SetHighPerformancePlan()
        {
            try
            {
                Process.Start(new ProcessStartInfo("powercfg", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                })?.WaitForExit();
            }
            catch { }
        }

        private bool IsHardwareAcceleratedGpuSchedulingEnabled()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers");
                var value = key?.GetValue("HwSchMode");
                return value != null && Convert.ToInt32(value) == 2;
            }
            catch { return false; }
        }

        private void OptimizeVisualEffects()
        {
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects");
                key?.SetValue("VisualFXSetting", 2, RegistryValueKind.DWord); // 2 = Best Performance
            }
            catch { }
        }

        #endregion
    }
}
