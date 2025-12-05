using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using OMNIA.Models;
using OMNIA.Services;
using OMNIA.Utils;

namespace OMNIA.ViewModels
{
    public class ModAssistantViewModel : ViewModelBase
    {
        private readonly GameLibraryService _gameService;
        private readonly ModManagerDetectionService _modDetectionService;
        private readonly Dispatcher _dispatcher;

        // Collections
        public ObservableCollection<InstalledModManager> ModManagers { get; } = new ObservableCollection<InstalledModManager>();
        public ObservableCollection<GameInfo> Games { get; } = new ObservableCollection<GameInfo>();
        public ObservableCollection<ModInfo> InstalledMods { get; } = new ObservableCollection<ModInfo>();
        public ObservableCollection<ModInfo> WorkshopMods { get; } = new ObservableCollection<ModInfo>();

        // Loading state
        private bool _isLoading = true;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        private string _statusText = "Detecting mod managers...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        // Selected game
        private GameInfo? _selectedGame;
        public GameInfo? SelectedGame
        {
            get => _selectedGame;
            set
            {
                if (SetProperty(ref _selectedGame, value))
                {
                    OnGameSelected();
                    OnPropertyChanged(nameof(CanOpenWorkshop));
                }
            }
        }

        // Stats
        private int _totalModsInstalled;
        public int TotalModsInstalled
        {
            get => _totalModsInstalled;
            set => SetProperty(ref _totalModsInstalled, value);
        }

        private int _enabledModsCount;
        public int EnabledModsCount
        {
            get => _enabledModsCount;
            set => SetProperty(ref _enabledModsCount, value);
        }

        private int _modManagersFound;
        public int ModManagersFound
        {
            get => _modManagersFound;
            set
            {
                SetProperty(ref _modManagersFound, value);
                OnPropertyChanged(nameof(HasNoModManagers));
            }
        }

        // Workshop stats
        private int _workshopModCount;
        public int WorkshopModCount
        {
            get => _workshopModCount;
            set => SetProperty(ref _workshopModCount, value);
        }

        private long _workshopTotalSize;
        public long WorkshopTotalSize
        {
            get => _workshopTotalSize;
            set
            {
                SetProperty(ref _workshopTotalSize, value);
                OnPropertyChanged(nameof(WorkshopSizeFormatted));
            }
        }

        public string WorkshopSizeFormatted
        {
            get
            {
                if (_workshopTotalSize < 1024) return $"{_workshopTotalSize} B";
                if (_workshopTotalSize < 1024 * 1024) return $"{_workshopTotalSize / 1024.0:F1} KB";
                if (_workshopTotalSize < 1024 * 1024 * 1024) return $"{_workshopTotalSize / (1024.0 * 1024.0):F1} MB";
                return $"{_workshopTotalSize / (1024.0 * 1024.0 * 1024.0):F2} GB";
            }
        }

        // Computed properties
        public bool HasNoModManagers => ModManagersFound == 0;
        public bool HasWorkshopMods => WorkshopMods.Count > 0;
        public bool CanOpenWorkshop => SelectedGame?.Launcher == GameLauncher.Steam;

        // Warning visibility
        private bool _showBanWarning = true;
        public bool ShowBanWarning
        {
            get => _showBanWarning;
            set => SetProperty(ref _showBanWarning, value);
        }

        // Commands
        public RelayCommand RefreshCommand { get; }
        public RelayCommand UninstallModCommand { get; }
        public RelayCommand ToggleModCommand { get; }
        public RelayCommand OpenModManagerCommand { get; }
        public RelayCommand DismissWarningCommand { get; }
        public RelayCommand OpenWorkshopCommand { get; }

        public ModAssistantViewModel()
        {
            _gameService = new GameLibraryService();
            _modDetectionService = new ModManagerDetectionService();
            _dispatcher = Dispatcher.CurrentDispatcher;

            // Initialize commands
            RefreshCommand = new RelayCommand(_ => Task.Run(() => LoadData()));
            UninstallModCommand = new RelayCommand(UninstallMod);
            ToggleModCommand = new RelayCommand(ToggleMod);
            OpenModManagerCommand = new RelayCommand(OpenModManager);
            DismissWarningCommand = new RelayCommand(_ => ShowBanWarning = false);
            OpenWorkshopCommand = new RelayCommand(OpenWorkshop);

            // Load data asynchronously
            Task.Run(() => LoadData());
        }

        private void LoadData()
        {
            try
            {
                _dispatcher.Invoke(() =>
                {
                    IsLoading = true;
                    StatusText = "Detecting mod managers...";
                });

                // Detect installed mod managers
                var managers = _modDetectionService.GetInstalledModManagers();

                _dispatcher.Invoke(() =>
                {
                    ModManagers.Clear();
                    foreach (var manager in managers)
                    {
                        ModManagers.Add(manager);
                    }
                    ModManagersFound = managers.Count;
                    StatusText = "Scanning for Workshop content...";
                });

                // Get games that actually have Workshop content (subscribed mods)
                var gamesWithWorkshop = _modDetectionService.GetGamesWithWorkshopContent();

                // Load all games
                var allGames = _gameService.GetAllGames().ToList();

                // Filter to only show:
                // 1. Steam games that have Workshop content (subscribed mods)
                // 2. Or games that might have mods from other managers
                var moddableGames = allGames
                    .Where(g =>
                        // Steam games with actual Workshop content
                        (g.Launcher == GameLauncher.Steam && gamesWithWorkshop.Contains(g.AppId)) ||
                        // Keep a few popular moddable games even without workshop mods
                        IsKnownModdableGame(g.Name))
                    .OrderByDescending(g => g.Launcher == GameLauncher.Steam && gamesWithWorkshop.Contains(g.AppId))
                    .ThenBy(g => g.Name)
                    .ToList();

                _dispatcher.Invoke(() =>
                {
                    Games.Clear();
                    foreach (var game in moddableGames)
                    {
                        // Only mark as Workshop support if actually has workshop content
                        if (game.Launcher == GameLauncher.Steam && gamesWithWorkshop.Contains(game.AppId))
                        {
                            game.HasWorkshopSupport = true;
                        }
                        Games.Add(game);
                    }

                    // Select first game with Workshop support, or first game
                    SelectedGame = Games.FirstOrDefault(g => g.HasWorkshopSupport) ?? Games.FirstOrDefault();

                    StatusText = "Loading installed mods...";
                });

                // Load actual installed mods from mod managers
                LoadInstalledMods();

                _dispatcher.Invoke(() =>
                {
                    var modsFound = InstalledMods.Count;
                    StatusText = $"Found {ModManagersFound} mod managers, {Games.Count} moddable games, {modsFound} mods";
                    IsLoading = false;
                });
            }
            catch (Exception ex)
            {
                _dispatcher.Invoke(() =>
                {
                    StatusText = $"Error: {ex.Message}";
                    IsLoading = false;
                });
            }
        }

        private bool IsKnownModdableGame(string gameName)
        {
            // List of known popular moddable games (even without Workshop)
            var moddableGames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Skyrim", "Skyrim Special Edition", "Fallout 4", "Fallout New Vegas",
                "Fallout 3", "Oblivion", "Morrowind", "Cyberpunk 2077",
                "The Witcher 3", "Witcher 3", "Baldur's Gate 3", "Elden Ring",
                "Minecraft", "Stardew Valley", "RimWorld", "Valheim",
                "Mount & Blade II: Bannerlord", "Bannerlord"
            };

            return moddableGames.Any(g => gameName.Contains(g, StringComparison.OrdinalIgnoreCase));
        }

        private void LoadInstalledMods()
        {
            var allMods = new List<ModInfo>();

            // Load mods from Vortex
            try
            {
                var vortexMods = _modDetectionService.GetVortexInstalledMods();
                allMods.AddRange(vortexMods);
            }
            catch { }

            // Load mods from MO2
            try
            {
                var mo2Mods = _modDetectionService.GetMO2InstalledMods();
                allMods.AddRange(mo2Mods);
            }
            catch { }

            // Load Workshop mods for all games with workshop content
            try
            {
                var workshopGames = _modDetectionService.GetSteamWorkshopGames();
                foreach (var game in workshopGames)
                {
                    var workshopMods = _modDetectionService.GetWorkshopModsForGame(game.AppId);
                    foreach (var mod in workshopMods)
                    {
                        // Try to match game name
                        var matchingGame = Games.FirstOrDefault(g => g.AppId == game.AppId);
                        if (matchingGame != null)
                        {
                            mod.GameName = matchingGame.Name;
                        }
                        allMods.Add(mod);
                    }
                }
            }
            catch { }

            _dispatcher.Invoke(() =>
            {
                InstalledMods.Clear();

                // Remove duplicates and add to collection
                var uniqueMods = allMods
                    .GroupBy(m => m.InstallPath)
                    .Select(g => g.First())
                    .OrderBy(m => m.GameName)
                    .ThenBy(m => m.Name)
                    .ToList();

                foreach (var mod in uniqueMods)
                {
                    InstalledMods.Add(mod);
                }

                TotalModsInstalled = InstalledMods.Count;
                EnabledModsCount = InstalledMods.Count(m => m.IsEnabled);
            });
        }

        private void OnGameSelected()
        {
            if (SelectedGame == null) return;

            _dispatcher.Invoke(() =>
            {
                WorkshopMods.Clear();
                WorkshopModCount = 0;
                WorkshopTotalSize = 0;
            });

            // For Steam games with Workshop support, load workshop mods
            if (SelectedGame.Launcher == GameLauncher.Steam && !string.IsNullOrEmpty(SelectedGame.AppId))
            {
                var workshopMods = _modDetectionService.GetWorkshopModsForGame(SelectedGame.AppId);

                _dispatcher.Invoke(() =>
                {
                    long totalSize = 0;
                    foreach (var mod in workshopMods)
                    {
                        mod.GameName = SelectedGame.Name;
                        WorkshopMods.Add(mod);
                        totalSize += mod.FileSizeBytes;
                    }

                    WorkshopModCount = WorkshopMods.Count;
                    WorkshopTotalSize = totalSize;
                    OnPropertyChanged(nameof(HasWorkshopMods));
                });
            }
        }

        private void UninstallMod(object? parameter)
        {
            if (parameter is ModInfo mod)
            {
                mod.IsInstalled = false;
                mod.IsEnabled = false;

                var installedMod = InstalledMods.FirstOrDefault(m => m.Id == mod.Id);
                if (installedMod != null)
                {
                    InstalledMods.Remove(installedMod);
                }

                TotalModsInstalled = InstalledMods.Count;
                EnabledModsCount = InstalledMods.Count(m => m.IsEnabled);

                StatusText = $"Uninstalled {mod.Name}";
            }
        }

        private void ToggleMod(object? parameter)
        {
            if (parameter is ModInfo mod)
            {
                mod.IsEnabled = !mod.IsEnabled;
                EnabledModsCount = InstalledMods.Count(m => m.IsEnabled);

                StatusText = mod.IsEnabled
                    ? $"Enabled {mod.Name}"
                    : $"Disabled {mod.Name}";
            }
        }

        private void OpenModManager(object? parameter)
        {
            if (parameter is InstalledModManager manager && !string.IsNullOrEmpty(manager.ExecutablePath))
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = manager.ExecutablePath,
                        UseShellExecute = true
                    });
                    StatusText = $"Opened {manager.Name}";
                }
                catch (Exception ex)
                {
                    StatusText = $"Failed to open {manager.Name}: {ex.Message}";
                }
            }
            else if (parameter is InstalledModManager m)
            {
                // For managers without executable (like Steam Workshop), open website
                if (!string.IsNullOrEmpty(m.WebsiteUrl))
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = m.WebsiteUrl,
                            UseShellExecute = true
                        });
                        StatusText = $"Opened {m.Name} website";
                    }
                    catch { }
                }
            }
        }

        private void OpenWorkshop(object? parameter)
        {
            if (SelectedGame != null && SelectedGame.Launcher == GameLauncher.Steam)
            {
                try
                {
                    // Open Steam Workshop for this game
                    var workshopUrl = $"steam://openurl/https://steamcommunity.com/app/{SelectedGame.AppId}/workshop/";
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = workshopUrl,
                        UseShellExecute = true
                    });
                    StatusText = $"Opened Workshop for {SelectedGame.Name}";
                }
                catch (Exception ex)
                {
                    StatusText = $"Failed to open Workshop: {ex.Message}";
                }
            }
        }
    }
}
