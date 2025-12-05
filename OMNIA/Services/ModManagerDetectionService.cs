using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using OMNIA.Models;

namespace OMNIA.Services
{
    public class ModManagerDetectionService
    {
        private readonly SteamLibraryService _steamService;

        public ModManagerDetectionService()
        {
            _steamService = new SteamLibraryService();
        }

        public List<InstalledModManager> GetInstalledModManagers()
        {
            var managers = new List<InstalledModManager>();

            // Check for each mod manager
            var vortex = DetectVortex();
            if (vortex != null) managers.Add(vortex);

            var mo2 = DetectModOrganizer2();
            if (mo2 != null) managers.Add(mo2);

            var r2modman = DetectR2modman();
            if (r2modman != null) managers.Add(r2modman);

            var thunderstore = DetectThunderstore();
            if (thunderstore != null) managers.Add(thunderstore);

            var curseforge = DetectCurseForge();
            if (curseforge != null) managers.Add(curseforge);

            var wemod = DetectWeMod();
            if (wemod != null) managers.Add(wemod);

            var bepinex = DetectBepInEx();
            if (bepinex != null) managers.Add(bepinex);

            var loot = DetectLOOT();
            if (loot != null) managers.Add(loot);

            // Steam Workshop is always "available" if Steam is installed
            var steamWorkshop = DetectSteamWorkshop();
            if (steamWorkshop != null) managers.Add(steamWorkshop);

            return managers;
        }

        public InstalledModManager? DetectVortex()
        {
            var manager = new InstalledModManager
            {
                Type = ModManagerType.Vortex,
                Name = "Vortex",
                IconEmoji = "🔷",
                IconColor = "#DA8E35",
                Description = "Nexus Mods official mod manager",
                WebsiteUrl = "https://www.nexusmods.com/about/vortex/",
                DownloadUrl = "https://www.nexusmods.com/about/vortex/"
            };

            // Check common installation paths
            string[] possiblePaths = {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Vortex", "Vortex.exe"),
                @"C:\Program Files\Black Tree Gaming Ltd\Vortex\Vortex.exe",
                @"C:\Program Files (x86)\Black Tree Gaming Ltd\Vortex\Vortex.exe"
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    manager.IsInstalled = true;
                    manager.ExecutablePath = path;
                    manager.InstallPath = Path.GetDirectoryName(path) ?? "";
                    manager.Version = GetFileVersion(path);
                    break;
                }
            }

            // Check AppData for Vortex data
            var vortexAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vortex");
            if (Directory.Exists(vortexAppData))
            {
                manager.ModsDirectory = vortexAppData;
                if (!manager.IsInstalled)
                {
                    // Vortex data exists but exe not found - might be portable or moved
                    manager.IsInstalled = true;
                }
            }

            // Check if running
            manager.IsRunning = IsProcessRunning("Vortex");

            return manager.IsInstalled ? manager : null;
        }

        public InstalledModManager? DetectModOrganizer2()
        {
            var manager = new InstalledModManager
            {
                Type = ModManagerType.ModOrganizer2,
                Name = "Mod Organizer 2",
                IconEmoji = "📂",
                IconColor = "#5865F2",
                Description = "Advanced mod manager with virtual file system",
                WebsiteUrl = "https://www.modorganizer.org/",
                DownloadUrl = "https://github.com/ModOrganizer2/modorganizer/releases"
            };

            // Check common installation paths
            string[] possiblePaths = {
                @"C:\Modding\MO2\ModOrganizer.exe",
                @"C:\MO2\ModOrganizer.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ModOrganizer", "ModOrganizer.exe")
            };

            // Also check AppData for instances
            var moAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ModOrganizer");

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    manager.IsInstalled = true;
                    manager.ExecutablePath = path;
                    manager.InstallPath = Path.GetDirectoryName(path) ?? "";
                    manager.Version = GetFileVersion(path);
                    break;
                }
            }

            // Check for MO2 instances in AppData
            if (Directory.Exists(moAppData))
            {
                manager.ProfilesDirectory = moAppData;
                if (!manager.IsInstalled)
                {
                    manager.IsInstalled = true;
                }
            }

            manager.IsRunning = IsProcessRunning("ModOrganizer");

            return manager.IsInstalled ? manager : null;
        }

        public InstalledModManager? DetectR2modman()
        {
            var manager = new InstalledModManager
            {
                Type = ModManagerType.r2modman,
                Name = "r2modman",
                IconEmoji = "🎯",
                IconColor = "#00D4AA",
                Description = "Mod manager for Thunderstore games",
                WebsiteUrl = "https://thunderstore.io/",
                DownloadUrl = "https://thunderstore.io/package/ebkr/r2modman/"
            };

            // Check for r2modman
            var r2modmanPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "r2modmanPlus-local");
            var r2modmanExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "r2modman", "r2modman.exe");

            if (File.Exists(r2modmanExe))
            {
                manager.IsInstalled = true;
                manager.ExecutablePath = r2modmanExe;
                manager.InstallPath = Path.GetDirectoryName(r2modmanExe) ?? "";
                manager.Version = GetFileVersion(r2modmanExe);
            }

            // Check for r2modman data folder
            var r2modmanData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "r2modmanPlus-local");
            if (Directory.Exists(r2modmanData))
            {
                manager.ModsDirectory = r2modmanData;
                if (!manager.IsInstalled)
                {
                    manager.IsInstalled = true;
                }
            }

            manager.IsRunning = IsProcessRunning("r2modman");

            return manager.IsInstalled ? manager : null;
        }

        public InstalledModManager? DetectThunderstore()
        {
            var manager = new InstalledModManager
            {
                Type = ModManagerType.Thunderstore,
                Name = "Thunderstore Mod Manager",
                IconEmoji = "⚡",
                IconColor = "#00BFFF",
                Description = "Official Thunderstore mod manager",
                WebsiteUrl = "https://thunderstore.io/",
                DownloadUrl = "https://www.overwolf.com/app/Thunderstore-Thunderstore_Mod_Manager"
            };

            // Thunderstore via Overwolf
            var overwolfPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Overwolf");
            var thunderstoreData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Thunderstore Mod Manager");

            if (Directory.Exists(thunderstoreData))
            {
                manager.IsInstalled = true;
                manager.ModsDirectory = thunderstoreData;
                manager.ProfilesDirectory = Path.Combine(thunderstoreData, "DataFolder");
            }

            if (Directory.Exists(overwolfPath))
            {
                manager.InstallPath = overwolfPath;
                if (!manager.IsInstalled)
                {
                    manager.IsInstalled = true;
                }
            }

            manager.IsRunning = IsProcessRunning("Thunderstore");

            return manager.IsInstalled ? manager : null;
        }

        public InstalledModManager? DetectCurseForge()
        {
            var manager = new InstalledModManager
            {
                Type = ModManagerType.CurseForge,
                Name = "CurseForge",
                IconEmoji = "🔥",
                IconColor = "#F16436",
                Description = "Mod manager for Minecraft and other games",
                WebsiteUrl = "https://www.curseforge.com/",
                DownloadUrl = "https://www.curseforge.com/download/app"
            };

            // CurseForge standalone
            var curseforgePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "CurseForge Windows", "CurseForge.exe");

            if (File.Exists(curseforgePath))
            {
                manager.IsInstalled = true;
                manager.ExecutablePath = curseforgePath;
                manager.InstallPath = Path.GetDirectoryName(curseforgePath) ?? "";
                manager.Version = GetFileVersion(curseforgePath);
            }

            // Check for CurseForge via Overwolf
            var overwolfPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Overwolf");
            if (Directory.Exists(overwolfPath) && !manager.IsInstalled)
            {
                // CurseForge might be installed via Overwolf
                var overwolfApps = Path.Combine(overwolfPath, "Extensions");
                if (Directory.Exists(overwolfApps))
                {
                    var curseforgeDirs = Directory.GetDirectories(overwolfApps, "*curseforge*", SearchOption.TopDirectoryOnly);
                    if (curseforgeDirs.Length > 0)
                    {
                        manager.IsInstalled = true;
                        manager.InstallPath = curseforgeDirs[0];
                    }
                }
            }

            manager.IsRunning = IsProcessRunning("CurseForge");

            return manager.IsInstalled ? manager : null;
        }

        public InstalledModManager? DetectSteamWorkshop()
        {
            if (!_steamService.IsSteamInstalled())
                return null;

            var steamPath = _steamService.GetSteamPath();
            if (string.IsNullOrEmpty(steamPath))
                return null;

            var manager = new InstalledModManager
            {
                Type = ModManagerType.SteamWorkshop,
                Name = "Steam Workshop",
                IconEmoji = "🎮",
                IconColor = "#1B2838",
                Description = "Steam's built-in mod platform",
                WebsiteUrl = "https://steamcommunity.com/workshop/",
                IsInstalled = true,
                InstallPath = steamPath,
                ExecutablePath = Path.Combine(steamPath, "steam.exe")
            };

            // Count workshop items
            var workshopPath = Path.Combine(steamPath, "steamapps", "workshop", "content");
            if (Directory.Exists(workshopPath))
            {
                manager.ModsDirectory = workshopPath;
                try
                {
                    manager.InstalledModCount = Directory.GetDirectories(workshopPath).Length;
                }
                catch { }
            }

            manager.IsRunning = IsProcessRunning("steam");

            return manager;
        }

        public List<SteamWorkshopGame> GetSteamWorkshopGames()
        {
            var games = new List<SteamWorkshopGame>();

            if (!_steamService.IsSteamInstalled())
                return games;

            var steamPath = _steamService.GetSteamPath();
            if (string.IsNullOrEmpty(steamPath))
                return games;

            var libraryFolders = _steamService.GetLibraryFolders();

            foreach (var folder in libraryFolders)
            {
                var workshopPath = Path.Combine(Path.GetDirectoryName(folder) ?? folder, "workshop", "content");
                if (!Directory.Exists(workshopPath))
                    continue;

                try
                {
                    var appFolders = Directory.GetDirectories(workshopPath);
                    foreach (var appFolder in appFolders)
                    {
                        var appId = Path.GetFileName(appFolder);
                        var modFolders = Directory.GetDirectories(appFolder);

                        if (modFolders.Length > 0)
                        {
                            long totalSize = 0;
                            foreach (var modFolder in modFolders)
                            {
                                try
                                {
                                    totalSize += GetDirectorySize(modFolder);
                                }
                                catch { }
                            }

                            games.Add(new SteamWorkshopGame
                            {
                                AppId = appId,
                                HasWorkshop = true,
                                WorkshopPath = appFolder,
                                SubscribedModCount = modFolders.Length,
                                TotalModSize = totalSize
                            });
                        }
                    }
                }
                catch { }
            }

            return games;
        }

        /// <summary>
        /// Gets the set of App IDs that have actual Workshop content (subscribed mods)
        /// </summary>
        public HashSet<string> GetGamesWithWorkshopContent()
        {
            var appIds = new HashSet<string>();

            if (!_steamService.IsSteamInstalled())
                return appIds;

            var libraryFolders = _steamService.GetLibraryFolders();

            foreach (var folder in libraryFolders)
            {
                var workshopPath = Path.Combine(Path.GetDirectoryName(folder) ?? folder, "workshop", "content");
                if (!Directory.Exists(workshopPath))
                    continue;

                try
                {
                    var appFolders = Directory.GetDirectories(workshopPath);
                    foreach (var appFolder in appFolders)
                    {
                        var appId = Path.GetFileName(appFolder);
                        // Only add if there are actually mods subscribed
                        if (Directory.GetDirectories(appFolder).Length > 0)
                        {
                            appIds.Add(appId);
                        }
                    }
                }
                catch { }
            }

            return appIds;
        }

        /// <summary>
        /// Detects mods installed via Vortex mod manager
        /// </summary>
        public List<ModInfo> GetVortexInstalledMods()
        {
            var mods = new List<ModInfo>();

            var vortexAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vortex");
            if (!Directory.Exists(vortexAppData))
                return mods;

            try
            {
                // Vortex stores mods per game in subdirectories
                // Check for staging folders which contain downloaded/installed mods
                var gamesPath = vortexAppData;
                var gameDirectories = Directory.GetDirectories(gamesPath);

                foreach (var gameDir in gameDirectories)
                {
                    var gameName = Path.GetFileName(gameDir);

                    // Skip non-game directories
                    if (gameName.StartsWith(".") || gameName == "temp" || gameName == "downloads")
                        continue;

                    // Check mods folder
                    var modsPath = Path.Combine(gameDir, "mods");
                    if (Directory.Exists(modsPath))
                    {
                        try
                        {
                            var modFolders = Directory.GetDirectories(modsPath);
                            foreach (var modFolder in modFolders)
                            {
                                var modName = Path.GetFileName(modFolder);
                                if (string.IsNullOrEmpty(modName) || modName.StartsWith("."))
                                    continue;

                                var mod = new ModInfo
                                {
                                    Id = $"vortex_{gameName}_{modName}",
                                    Name = CleanModName(modName),
                                    GameName = FormatGameName(gameName),
                                    Source = ModManagerType.Vortex,
                                    IsInstalled = true,
                                    IsEnabled = true,
                                    InstallPath = modFolder,
                                    FileSizeBytes = GetDirectorySize(modFolder),
                                    IconEmoji = "📦",
                                    IconColor = "#DA8E35"
                                };

                                // Try to get version from folder name (many mods include version)
                                var versionMatch = System.Text.RegularExpressions.Regex.Match(modName, @"[-_]v?(\d+\.?\d*\.?\d*)");
                                if (versionMatch.Success)
                                {
                                    mod.Version = versionMatch.Groups[1].Value;
                                }

                                mods.Add(mod);
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }

            return mods;
        }

        /// <summary>
        /// Detects mods installed via Mod Organizer 2
        /// </summary>
        public List<ModInfo> GetMO2InstalledMods()
        {
            var mods = new List<ModInfo>();

            // Common MO2 installation locations
            string[] mo2Paths = {
                @"C:\Modding\MO2",
                @"C:\MO2",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ModOrganizer")
            };

            foreach (var mo2Path in mo2Paths)
            {
                if (!Directory.Exists(mo2Path))
                    continue;

                try
                {
                    // MO2 can have multiple instances/profiles
                    // Check for mods folder directly or in subdirectories
                    var modsPath = Path.Combine(mo2Path, "mods");
                    if (Directory.Exists(modsPath))
                    {
                        mods.AddRange(ScanMO2ModsFolder(modsPath, "Unknown"));
                    }

                    // Also check for game-specific instances
                    var instanceDirs = Directory.GetDirectories(mo2Path);
                    foreach (var instanceDir in instanceDirs)
                    {
                        var instanceModsPath = Path.Combine(instanceDir, "mods");
                        if (Directory.Exists(instanceModsPath))
                        {
                            var gameName = Path.GetFileName(instanceDir);
                            mods.AddRange(ScanMO2ModsFolder(instanceModsPath, gameName));
                        }
                    }
                }
                catch { }
            }

            return mods;
        }

        private List<ModInfo> ScanMO2ModsFolder(string modsPath, string gameName)
        {
            var mods = new List<ModInfo>();

            try
            {
                var modFolders = Directory.GetDirectories(modsPath);
                foreach (var modFolder in modFolders)
                {
                    var modName = Path.GetFileName(modFolder);
                    if (string.IsNullOrEmpty(modName) || modName.StartsWith("."))
                        continue;

                    // Check if mod is enabled (MO2 uses meta.ini)
                    var metaIni = Path.Combine(modFolder, "meta.ini");
                    bool isEnabled = true; // Default to enabled if no meta.ini

                    var mod = new ModInfo
                    {
                        Id = $"mo2_{gameName}_{modName}",
                        Name = CleanModName(modName),
                        GameName = FormatGameName(gameName),
                        Source = ModManagerType.ModOrganizer2,
                        IsInstalled = true,
                        IsEnabled = isEnabled,
                        InstallPath = modFolder,
                        FileSizeBytes = GetDirectorySize(modFolder),
                        IconEmoji = "📂",
                        IconColor = "#5865F2"
                    };

                    // Try to get version from folder name
                    var versionMatch = System.Text.RegularExpressions.Regex.Match(modName, @"[-_]v?(\d+\.?\d*\.?\d*)");
                    if (versionMatch.Success)
                    {
                        mod.Version = versionMatch.Groups[1].Value;
                    }

                    mods.Add(mod);
                }
            }
            catch { }

            return mods;
        }

        private string CleanModName(string folderName)
        {
            // Remove version numbers, dashes, underscores for cleaner display
            var name = folderName;

            // Remove common suffixes like -1.0.0, _v2.1, etc.
            name = System.Text.RegularExpressions.Regex.Replace(name, @"[-_]v?\d+\.?\d*\.?\d*$", "");

            // Replace underscores and dashes with spaces
            name = name.Replace("_", " ").Replace("-", " ");

            // Clean up multiple spaces
            name = System.Text.RegularExpressions.Regex.Replace(name, @"\s+", " ").Trim();

            return string.IsNullOrEmpty(name) ? folderName : name;
        }

        private string FormatGameName(string rawName)
        {
            // Convert directory names like "skyrimspecialedition" to "Skyrim Special Edition"
            var name = rawName;

            // Insert spaces before capital letters
            name = System.Text.RegularExpressions.Regex.Replace(name, @"([a-z])([A-Z])", "$1 $2");

            // Replace underscores/dashes
            name = name.Replace("_", " ").Replace("-", " ");

            // Capitalize first letter of each word
            name = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(name.ToLower());

            return name;
        }

        public List<ModInfo> GetWorkshopModsForGame(string appId)
        {
            var mods = new List<ModInfo>();

            if (!_steamService.IsSteamInstalled())
                return mods;

            var libraryFolders = _steamService.GetLibraryFolders();

            foreach (var folder in libraryFolders)
            {
                var workshopPath = Path.Combine(Path.GetDirectoryName(folder) ?? folder, "workshop", "content", appId);
                if (!Directory.Exists(workshopPath))
                    continue;

                try
                {
                    var modFolders = Directory.GetDirectories(workshopPath);
                    foreach (var modFolder in modFolders)
                    {
                        var modId = Path.GetFileName(modFolder);

                        var mod = new ModInfo
                        {
                            Id = modId,
                            Name = $"Workshop Mod {modId}",
                            GameId = appId,
                            Source = ModManagerType.SteamWorkshop,
                            IsInstalled = true,
                            IsEnabled = true,
                            InstallPath = modFolder,
                            FileSizeBytes = GetDirectorySize(modFolder),
                            IconEmoji = "🔧",
                            IconColor = "#1B2838"
                        };

                        // Try to get more info from workshop manifest if available
                        var manifestPath = Path.Combine(Path.GetDirectoryName(folder) ?? folder, "workshop", $"appworkshop_{appId}.acf");
                        if (File.Exists(manifestPath))
                        {
                            // Could parse manifest for more details
                        }

                        mods.Add(mod);
                    }
                }
                catch { }
            }

            return mods;
        }

        public InstalledModManager? DetectWeMod()
        {
            var manager = new InstalledModManager
            {
                Type = ModManagerType.Manual, // WeMod is its own category, using Manual as placeholder
                Name = "WeMod",
                IconEmoji = "🎮",
                IconColor = "#00D4AA",
                Description = "Game trainer and mod tool",
                WebsiteUrl = "https://www.wemod.com/",
                DownloadUrl = "https://www.wemod.com/"
            };

            // WeMod installs to LocalAppData
            var wemodPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WeMod");
            var wemodExe = Path.Combine(wemodPath, "WeMod.exe");

            if (File.Exists(wemodExe))
            {
                manager.IsInstalled = true;
                manager.ExecutablePath = wemodExe;
                manager.InstallPath = wemodPath;
                manager.Version = GetFileVersion(wemodExe);
            }

            // Check for WeMod via update folder structure
            if (!manager.IsInstalled && Directory.Exists(wemodPath))
            {
                try
                {
                    var appDirs = Directory.GetDirectories(wemodPath, "app-*");
                    if (appDirs.Length > 0)
                    {
                        var latestApp = appDirs.OrderByDescending(d => d).First();
                        var exeInApp = Path.Combine(latestApp, "WeMod.exe");
                        if (File.Exists(exeInApp))
                        {
                            manager.IsInstalled = true;
                            manager.ExecutablePath = exeInApp;
                            manager.InstallPath = latestApp;
                            manager.Version = GetFileVersion(exeInApp);
                        }
                    }
                }
                catch { }
            }

            manager.IsRunning = IsProcessRunning("WeMod");

            return manager.IsInstalled ? manager : null;
        }

        public InstalledModManager? DetectBepInEx()
        {
            var manager = new InstalledModManager
            {
                Type = ModManagerType.Manual,
                Name = "BepInEx",
                IconEmoji = "🔌",
                IconColor = "#FF6B6B",
                Description = "Unity game modding framework",
                WebsiteUrl = "https://github.com/BepInEx/BepInEx",
                DownloadUrl = "https://github.com/BepInEx/BepInEx/releases"
            };

            // BepInEx is typically installed per-game, check common game locations
            // Check for BepInEx in Steam games
            if (_steamService.IsSteamInstalled())
            {
                var steamPath = _steamService.GetSteamPath();
                if (!string.IsNullOrEmpty(steamPath))
                {
                    var libraryFolders = _steamService.GetLibraryFolders();
                    foreach (var folder in libraryFolders)
                    {
                        var commonPath = Path.Combine(Path.GetDirectoryName(folder) ?? folder, "common");
                        if (Directory.Exists(commonPath))
                        {
                            try
                            {
                                var gameFolders = Directory.GetDirectories(commonPath);
                                foreach (var gameFolder in gameFolders)
                                {
                                    var bepinexPath = Path.Combine(gameFolder, "BepInEx");
                                    if (Directory.Exists(bepinexPath))
                                    {
                                        manager.IsInstalled = true;
                                        manager.InstallPath = bepinexPath;
                                        manager.ModsDirectory = Path.Combine(bepinexPath, "plugins");

                                        // Try to count installed plugins
                                        var pluginsPath = Path.Combine(bepinexPath, "plugins");
                                        if (Directory.Exists(pluginsPath))
                                        {
                                            try
                                            {
                                                manager.InstalledModCount = Directory.GetFiles(pluginsPath, "*.dll", SearchOption.AllDirectories).Length;
                                            }
                                            catch { }
                                        }
                                        break;
                                    }
                                }
                                if (manager.IsInstalled) break;
                            }
                            catch { }
                        }
                    }
                }
            }

            return manager.IsInstalled ? manager : null;
        }

        public InstalledModManager? DetectLOOT()
        {
            var manager = new InstalledModManager
            {
                Type = ModManagerType.Manual,
                Name = "LOOT",
                IconEmoji = "📋",
                IconColor = "#9B59B6",
                Description = "Load Order Optimisation Tool",
                WebsiteUrl = "https://loot.github.io/",
                DownloadUrl = "https://github.com/loot/loot/releases"
            };

            // LOOT common installation paths
            string[] possiblePaths = {
                @"C:\Program Files\LOOT\LOOT.exe",
                @"C:\Program Files (x86)\LOOT\LOOT.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LOOT", "LOOT.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "LOOT", "LOOT.exe")
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    manager.IsInstalled = true;
                    manager.ExecutablePath = path;
                    manager.InstallPath = Path.GetDirectoryName(path) ?? "";
                    manager.Version = GetFileVersion(path);
                    break;
                }
            }

            // Check for LOOT data in AppData
            var lootAppData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LOOT");
            if (Directory.Exists(lootAppData))
            {
                manager.ProfilesDirectory = lootAppData;
                if (!manager.IsInstalled)
                {
                    // LOOT data exists, might be portable installation
                    manager.IsInstalled = true;
                }
            }

            manager.IsRunning = IsProcessRunning("LOOT");

            return manager.IsInstalled ? manager : null;
        }

        private bool IsProcessRunning(string processName)
        {
            try
            {
                return Process.GetProcessesByName(processName).Length > 0;
            }
            catch
            {
                return false;
            }
        }

        private string GetFileVersion(string filePath)
        {
            try
            {
                var versionInfo = FileVersionInfo.GetVersionInfo(filePath);
                return versionInfo.FileVersion ?? "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        private long GetDirectorySize(string path)
        {
            try
            {
                return new DirectoryInfo(path)
                    .GetFiles("*", SearchOption.AllDirectories)
                    .Sum(f => f.Length);
            }
            catch
            {
                return 0;
            }
        }
    }
}
