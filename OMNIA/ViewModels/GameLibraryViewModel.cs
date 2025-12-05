using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using OMNIA.Models;
using OMNIA.Services;
using OMNIA.Utils;

namespace OMNIA.ViewModels
{
    public class GameLibraryViewModel : ViewModelBase
    {
        private readonly GameLibraryService _gameService;
        private readonly GamePreferencesService _preferencesService;
        private readonly GamePlayHistoryService _playHistoryService;
        private readonly GameCategoryService _categoryService;
        private readonly Dispatcher _dispatcher;
        private ObservableCollection<GameInfo> _allGames = new ObservableCollection<GameInfo>();

        public ObservableCollection<GameInfo> Games { get; } = new ObservableCollection<GameInfo>();
        public ObservableCollection<GameGroup> GroupedGames { get; } = new ObservableCollection<GameGroup>();
        public ObservableCollection<GameCategory> Categories { get; } = new ObservableCollection<GameCategory>();
        public ObservableCollection<PlatformItem> MorePlatforms { get; } = new ObservableCollection<PlatformItem>();

        // Selected platform from dropdown
        private PlatformItem? _selectedMorePlatform;
        public PlatformItem? SelectedMorePlatform
        {
            get => _selectedMorePlatform;
            set
            {
                if (SetProperty(ref _selectedMorePlatform, value) && value != null)
                {
                    // When platform selected from dropdown, filter by that platform
                    SelectedLauncher = value.Launcher;
                    ShowFavoritesOnly = false;
                    ShowUpdatesOnly = false;
                    SelectedCategory = null;
                }
            }
        }

        private bool _isLoading = true;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        private string _statusText = "Loading games...";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private int _totalGames;
        public int TotalGames
        {
            get => _totalGames;
            set => SetProperty(ref _totalGames, value);
        }

        private GameLauncher? _selectedLauncher = null;
        public GameLauncher? SelectedLauncher
        {
            get => _selectedLauncher;
            set
            {
                if (SetProperty(ref _selectedLauncher, value))
                {
                    FilterGames();
                    UpdateFilterButtonStates();
                }
            }
        }

        private bool _showFavoritesOnly = false;
        public bool ShowFavoritesOnly
        {
            get => _showFavoritesOnly;
            set
            {
                if (SetProperty(ref _showFavoritesOnly, value))
                {
                    FilterGames();
                    UpdateFilterButtonStates();
                }
            }
        }

        // Game Library Filter Toggle
        private bool _showAllGames = false;
        public bool ShowAllGames
        {
            get => _showAllGames;
            set
            {
                if (SetProperty(ref _showAllGames, value))
                {
                    FilterGames();
                }
            }
        }

        // Search functionality
        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    FilterGames();
                }
            }
        }

        // Favorite count for stats display
        private int _favoriteCount;
        public int FavoriteCount
        {
            get => _favoriteCount;
            set => SetProperty(ref _favoriteCount, value);
        }

        // Category filtering
        private GameCategory? _selectedCategory;
        public GameCategory? SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                if (SetProperty(ref _selectedCategory, value))
                {
                    FilterGames();
                    UpdateFilterButtonStates();
                }
            }
        }

        // Update count for stats display
        private int _updateCount;
        public int UpdateCount
        {
            get => _updateCount;
            set => SetProperty(ref _updateCount, value);
        }

        // Show games with updates only
        private bool _showUpdatesOnly;
        public bool ShowUpdatesOnly
        {
            get => _showUpdatesOnly;
            set
            {
                if (SetProperty(ref _showUpdatesOnly, value))
                {
                    FilterGames();
                    UpdateFilterButtonStates();
                }
            }
        }

        public bool IsUpdatesActive => ShowUpdatesOnly;
        public bool IsCategoryActive => SelectedCategory != null;

        // Track which platforms are installed
        public HashSet<GameLauncher> InstalledLaunchers { get; } = new HashSet<GameLauncher>();

        // Platform installation status properties for binding
        public bool IsSteamInstalled => InstalledLaunchers.Contains(GameLauncher.Steam);
        public bool IsEpicInstalled => InstalledLaunchers.Contains(GameLauncher.EpicGames);
        public bool IsGogInstalled => InstalledLaunchers.Contains(GameLauncher.GOG);
        public bool IsXboxInstalled => InstalledLaunchers.Contains(GameLauncher.Xbox);
        public bool IsOriginInstalled => InstalledLaunchers.Contains(GameLauncher.Origin);
        public bool IsUbisoftInstalled => InstalledLaunchers.Contains(GameLauncher.Ubisoft);
        public bool IsBattleNetInstalled => InstalledLaunchers.Contains(GameLauncher.BattleNet);
        public bool IsRockstarInstalled => InstalledLaunchers.Contains(GameLauncher.Rockstar);
        public bool IsRiotClientInstalled => InstalledLaunchers.Contains(GameLauncher.RiotClient);
        public bool IsParadoxInstalled => InstalledLaunchers.Contains(GameLauncher.Paradox);
        public bool IsAmazonGamesInstalled => InstalledLaunchers.Contains(GameLauncher.AmazonGames);
        public bool IsItchInstalled => InstalledLaunchers.Contains(GameLauncher.Itch);
        public bool IsHumbleInstalled => InstalledLaunchers.Contains(GameLauncher.Humble);

        public enum ViewMode
        {
            Grouped,
            Grid,
            List
        }

        private ViewMode _currentViewMode = ViewMode.Grid;
        public ViewMode CurrentViewMode
        {
            get => _currentViewMode;
            set
            {
                if (SetProperty(ref _currentViewMode, value))
                {
                    OnPropertyChanged(nameof(IsGroupedView));
                    OnPropertyChanged(nameof(IsGridView));
                    OnPropertyChanged(nameof(IsListView));
                    OnPropertyChanged(nameof(IsGroupedViewActive));
                    OnPropertyChanged(nameof(IsGridViewActive));
                    OnPropertyChanged(nameof(IsListViewActive));
                }
            }
        }

        public bool IsGroupedView => _currentViewMode == ViewMode.Grouped;
        public bool IsGridView => _currentViewMode == ViewMode.Grid;
        public bool IsListView => _currentViewMode == ViewMode.List;
        public bool IsGroupedViewActive => _currentViewMode == ViewMode.Grouped;
        public bool IsGridViewActive => _currentViewMode == ViewMode.Grid;
        public bool IsListViewActive => _currentViewMode == ViewMode.List;

        // Properties to track active filter button
        public bool IsAllActive => !SelectedLauncher.HasValue && !ShowFavoritesOnly;
        public bool IsFavoritesActive => ShowFavoritesOnly;
        public bool IsSteamActive => SelectedLauncher == GameLauncher.Steam;
        public bool IsEpicActive => SelectedLauncher == GameLauncher.EpicGames;
        public bool IsGogActive => SelectedLauncher == GameLauncher.GOG;
        public bool IsXboxActive => SelectedLauncher == GameLauncher.Xbox;
        public bool IsOriginActive => SelectedLauncher == GameLauncher.Origin;
        public bool IsUbisoftActive => SelectedLauncher == GameLauncher.Ubisoft;
        public bool IsBattleNetActive => SelectedLauncher == GameLauncher.BattleNet;
        public bool IsRockstarActive => SelectedLauncher == GameLauncher.Rockstar;
        public bool IsRiotClientActive => SelectedLauncher == GameLauncher.RiotClient;
        public bool IsParadoxActive => SelectedLauncher == GameLauncher.Paradox;
        public bool IsAmazonGamesActive => SelectedLauncher == GameLauncher.AmazonGames;
        public bool IsItchActive => SelectedLauncher == GameLauncher.Itch;
        public bool IsHumbleActive => SelectedLauncher == GameLauncher.Humble;

        public RelayCommand LaunchGameCommand { get; }
        public RelayCommand FilterCommand { get; }
        public RelayCommand ToggleViewCommand { get; }
        public RelayCommand ToggleFavoriteCommand { get; }
        public RelayCommand ToggleGameFilterCommand { get; }
        public RelayCommand RefreshCommand { get; }
        public RelayCommand OpenInstallFolderCommand { get; }
        public RelayCommand CreateShortcutCommand { get; }
        public RelayCommand CopyGameNameCommand { get; }
        public RelayCommand ToggleUpdateCommand { get; }
        public RelayCommand FilterByCategoryCommand { get; }
        public RelayCommand AddCategoryToGameCommand { get; }
        public RelayCommand RemoveCategoryFromGameCommand { get; }
        public RelayCommand ShowUpdatesCommand { get; }
        public RelayCommand AddNewCategoryCommand { get; }
        public RelayCommand DeleteCategoryCommand { get; }

        public GameLibraryViewModel()
        {
            _gameService = new GameLibraryService();
            _preferencesService = new GamePreferencesService();
            _playHistoryService = new GamePlayHistoryService();
            _categoryService = GameCategoryService.Instance;
            _dispatcher = Dispatcher.CurrentDispatcher;

            LaunchGameCommand = new RelayCommand(LaunchGame);
            FilterCommand = new RelayCommand(FilterByLauncher);
            ToggleViewCommand = new RelayCommand(ToggleView);
            ToggleFavoriteCommand = new RelayCommand(ToggleFavorite);
            ToggleGameFilterCommand = new RelayCommand(_ => ShowAllGames = !ShowAllGames);
            RefreshCommand = new RelayCommand(_ => Task.Run(() => LoadGames()));
            OpenInstallFolderCommand = new RelayCommand(OpenInstallFolder);
            CreateShortcutCommand = new RelayCommand(CreateDesktopShortcut);
            CopyGameNameCommand = new RelayCommand(CopyGameName);
            ToggleUpdateCommand = new RelayCommand(ToggleGameUpdate);
            FilterByCategoryCommand = new RelayCommand(FilterByCategory);
            AddCategoryToGameCommand = new RelayCommand(AddCategoryToGame);
            RemoveCategoryFromGameCommand = new RelayCommand(RemoveCategoryFromGame);
            ShowUpdatesCommand = new RelayCommand(_ => ShowUpdatesOnly = !ShowUpdatesOnly);
            AddNewCategoryCommand = new RelayCommand(AddNewCategory);
            DeleteCategoryCommand = new RelayCommand(DeleteCategory);

            // Detect installed platforms
            DetectInstalledPlatforms();

            // Initialize More Platforms dropdown
            InitializeMorePlatforms();

            // Load categories
            LoadCategories();

            // Load games asynchronously
            Task.Run(() => LoadGames());
        }

        private void InitializeMorePlatforms()
        {
            MorePlatforms.Add(new PlatformItem { Name = "Origin / EA", Icon = "EA", Color = "#F56C2D", Launcher = GameLauncher.Origin });
            MorePlatforms.Add(new PlatformItem { Name = "Ubisoft Connect", Icon = "U", Color = "#0082FF", Launcher = GameLauncher.Ubisoft });
            MorePlatforms.Add(new PlatformItem { Name = "Battle.net", Icon = "B", Color = "#148EFF", Launcher = GameLauncher.BattleNet });
            MorePlatforms.Add(new PlatformItem { Name = "Rockstar Games", Icon = "R", Color = "#FCAF17", Launcher = GameLauncher.Rockstar });
            MorePlatforms.Add(new PlatformItem { Name = "Riot Client", Icon = "R", Color = "#D32936", Launcher = GameLauncher.RiotClient });
            MorePlatforms.Add(new PlatformItem { Name = "Paradox", Icon = "P", Color = "#E30613", Launcher = GameLauncher.Paradox });
            MorePlatforms.Add(new PlatformItem { Name = "Amazon Games", Icon = "A", Color = "#FF9900", Launcher = GameLauncher.AmazonGames });
            MorePlatforms.Add(new PlatformItem { Name = "itch.io", Icon = "i", Color = "#FA5C5C", Launcher = GameLauncher.Itch });
            MorePlatforms.Add(new PlatformItem { Name = "Humble Bundle", Icon = "H", Color = "#CC2929", Launcher = GameLauncher.Humble });
        }

        private void LoadCategories()
        {
            Categories.Clear();
            foreach (var category in _categoryService.GetAllCategories())
            {
                Categories.Add(category);
            }
            UpdateCount = _categoryService.GetUpdateCount();
        }

        public void RefreshCategories()
        {
            LoadCategories();
        }

        private void ToggleGameUpdate(object? parameter)
        {
            if (parameter is GameInfo game)
            {
                _categoryService.ToggleUpdate(game);
                game.HasUpdate = _categoryService.HasUpdate(game);
                UpdateCount = _categoryService.GetUpdateCount();
                ToastService.Instance.Info(game.HasUpdate
                    ? $"{game.Name} marked as having update"
                    : $"{game.Name} update cleared");
            }
        }

        private void FilterByCategory(object? parameter)
        {
            if (parameter is GameCategory category)
            {
                SelectedCategory = SelectedCategory?.Id == category.Id ? null : category;
                SelectedLauncher = null;
                ShowFavoritesOnly = false;
                ShowUpdatesOnly = false;
            }
            else if (parameter is string categoryId)
            {
                if (categoryId == "All")
                    SelectedCategory = null;
                else
                {
                    var cat = _categoryService.GetCategory(categoryId);
                    if (cat != null)
                        SelectedCategory = cat;
                }
            }
        }

        private void AddCategoryToGame(object? parameter)
        {
            if (parameter is Tuple<GameInfo, GameCategory> tuple)
            {
                _categoryService.AddCategoryToGame(tuple.Item1, tuple.Item2.Id);
                tuple.Item1.Categories = _categoryService.GetCategoriesForGame(tuple.Item1);
                ToastService.Instance.Success($"Added {tuple.Item2.Name} to {tuple.Item1.Name}");
            }
            else if (parameter is Tuple<GameInfo, string> idTuple)
            {
                _categoryService.AddCategoryToGame(idTuple.Item1, idTuple.Item2);
                idTuple.Item1.Categories = _categoryService.GetCategoriesForGame(idTuple.Item1);
            }
        }

        private void RemoveCategoryFromGame(object? parameter)
        {
            if (parameter is Tuple<GameInfo, GameCategory> tuple)
            {
                _categoryService.RemoveCategoryFromGame(tuple.Item1, tuple.Item2.Id);
                tuple.Item1.Categories = _categoryService.GetCategoriesForGame(tuple.Item1);
                ToastService.Instance.Info($"Removed {tuple.Item2.Name} from {tuple.Item1.Name}");
            }
            else if (parameter is Tuple<GameInfo, string> idTuple)
            {
                _categoryService.RemoveCategoryFromGame(idTuple.Item1, idTuple.Item2);
                idTuple.Item1.Categories = _categoryService.GetCategoriesForGame(idTuple.Item1);
            }
        }

        private void AddNewCategory(object? parameter)
        {
            if (parameter is string name && !string.IsNullOrWhiteSpace(name))
            {
                var category = new GameCategory { Name = name };
                _categoryService.AddCategory(category);
                Categories.Add(category);
                ToastService.Instance.Success($"Category \"{name}\" created");
            }
            else if (parameter is GameCategory category)
            {
                _categoryService.AddCategory(category);
                Categories.Add(category);
                ToastService.Instance.Success($"Category \"{category.Name}\" created");
            }
        }

        private void DeleteCategory(object? parameter)
        {
            if (parameter is GameCategory category)
            {
                _categoryService.DeleteCategory(category.Id);
                Categories.Remove(category);
                if (SelectedCategory?.Id == category.Id)
                    SelectedCategory = null;
                ToastService.Instance.Info($"Category \"{category.Name}\" deleted");
            }
            else if (parameter is string categoryId)
            {
                var cat = Categories.FirstOrDefault(c => c.Id == categoryId);
                if (cat != null)
                    DeleteCategory(cat);
            }
        }

        private void ToggleView(object? parameter)
        {
            if (parameter is string viewType)
            {
                CurrentViewMode = viewType switch
                {
                    "Grouped" => ViewMode.Grouped,
                    "Grid" => ViewMode.Grid,
                    "List" => ViewMode.List,
                    _ => ViewMode.Grouped
                };
            }
        }

        private void FilterByLauncher(object? parameter)
        {
            if (parameter is string launcherName)
            {
                if (launcherName == "All")
                {
                    SelectedLauncher = null;
                    ShowFavoritesOnly = false;
                }
                else if (launcherName == "Favorites")
                {
                    SelectedLauncher = null;
                    ShowFavoritesOnly = true;
                }
                else if (Enum.TryParse<GameLauncher>(launcherName, out var launcher))
                {
                    SelectedLauncher = launcher;
                    ShowFavoritesOnly = false;
                }
            }
        }

        private void FilterGames()
        {
            Games.Clear();
            GroupedGames.Clear();

            IEnumerable<GameInfo> filteredGames = _allGames;

            // Filter by search text
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var searchLower = SearchText.ToLowerInvariant();
                filteredGames = filteredGames.Where(g =>
                    g.Name.ToLowerInvariant().Contains(searchLower));
            }

            // Filter by installed platforms only when ShowAllGames is FALSE
            if (!ShowAllGames && InstalledLaunchers.Any())
            {
                filteredGames = filteredGames.Where(g => InstalledLaunchers.Contains(g.Launcher));
            }

            // Filter by launcher if selected
            if (SelectedLauncher.HasValue)
            {
                filteredGames = filteredGames.Where(g => g.Launcher == SelectedLauncher.Value);
            }

            // Filter by favorites if selected
            if (ShowFavoritesOnly)
            {
                filteredGames = filteredGames.Where(g => g.IsFavorite);
            }

            // Filter by category if selected
            if (SelectedCategory != null)
            {
                filteredGames = filteredGames.Where(g =>
                    _categoryService.IsGameInCategory(g, SelectedCategory.Id));
            }

            // Filter by updates if selected
            if (ShowUpdatesOnly)
            {
                filteredGames = filteredGames.Where(g => g.HasUpdate);
            }

            // Sort alphabetically by game name
            var sortedGames = filteredGames.OrderBy(g => g.Name).ToList();

            // Update stats from all games
            FavoriteCount = _allGames.Count(g => g.IsFavorite);
            UpdateCount = _allGames.Count(g => g.HasUpdate);

            // Group by first letter
            var grouped = sortedGames.GroupBy(g => char.ToUpper(g.Name.FirstOrDefault()).ToString())
                                    .OrderBy(g => g.Key);

            foreach (var group in grouped)
            {
                var gameGroup = new GameGroup
                {
                    Letter = string.IsNullOrEmpty(group.Key) ? "#" : group.Key,
                    Games = group.ToList()
                };
                GroupedGames.Add(gameGroup);
            }

            // Also keep flat list for backward compatibility
            foreach (var game in sortedGames)
            {
                Games.Add(game);
            }

            TotalGames = Games.Count;

            // Update status text based on active filter
            if (SelectedCategory != null)
                StatusText = $"{TotalGames} games in {SelectedCategory.Name}";
            else if (ShowUpdatesOnly)
                StatusText = $"{TotalGames} games with updates";
            else if (SelectedLauncher.HasValue)
                StatusText = $"{TotalGames} {SelectedLauncher.Value} games";
            else
                StatusText = $"{TotalGames} games found";
        }

        private void UpdateFilterButtonStates()
        {
            OnPropertyChanged(nameof(IsAllActive));
            OnPropertyChanged(nameof(IsFavoritesActive));
            OnPropertyChanged(nameof(IsSteamActive));
            OnPropertyChanged(nameof(IsEpicActive));
            OnPropertyChanged(nameof(IsGogActive));
            OnPropertyChanged(nameof(IsXboxActive));
            OnPropertyChanged(nameof(IsOriginActive));
            OnPropertyChanged(nameof(IsUbisoftActive));
            OnPropertyChanged(nameof(IsBattleNetActive));
            OnPropertyChanged(nameof(IsRockstarActive));
            OnPropertyChanged(nameof(IsRiotClientActive));
            OnPropertyChanged(nameof(IsParadoxActive));
            OnPropertyChanged(nameof(IsAmazonGamesActive));
            OnPropertyChanged(nameof(IsItchActive));
            OnPropertyChanged(nameof(IsHumbleActive));
            OnPropertyChanged(nameof(IsUpdatesActive));
            OnPropertyChanged(nameof(IsCategoryActive));
        }

        private void LoadGames()
        {
            try
            {
                var games = _gameService.GetAllGames();

                // Load saved favorites
                var favoriteGames = _preferencesService.LoadFavorites();

                // Load images and apply categories on background thread
                foreach (var game in games)
                {
                    // Apply favorite status
                    if (favoriteGames.Contains(game.Name))
                    {
                        game.IsFavorite = true;
                    }

                    // Apply category and update status
                    game.Categories = _categoryService.GetCategoriesForGame(game);
                    game.HasUpdate = _categoryService.HasUpdate(game);

                    // Load cover image if available
                    if (!string.IsNullOrEmpty(game.CoverImagePath) && File.Exists(game.CoverImagePath))
                    {
                        try
                        {
                            var bitmap = new BitmapImage();
                            bitmap.BeginInit();
                            bitmap.CacheOption = BitmapCacheOption.OnLoad;
                            bitmap.UriSource = new Uri(game.CoverImagePath, UriKind.Absolute);
                            bitmap.DecodePixelWidth = 200; // Reduce memory usage
                            bitmap.EndInit();
                            bitmap.Freeze();
                            game.CoverImage = bitmap;
                        }
                        catch (Exception imgEx)
                        {
                            // Use placeholder if image fails to load
                            System.Diagnostics.Debug.WriteLine($"Failed to load image for {game.Name}: {imgEx.Message}");
                            game.CoverImage = null;
                        }
                    }
                }

                _dispatcher.Invoke(() =>
                {
                    _allGames.Clear();
                    Games.Clear();

                    foreach (var game in games)
                    {
                        _allGames.Add(game);
                        Games.Add(game);
                    }

                    TotalGames = Games.Count;
                    StatusText = $"{TotalGames} games found";
                    IsLoading = false;
                });
            }
            catch (Exception ex)
            {
                _dispatcher.Invoke(() =>
                {
                    StatusText = $"Error loading games: {ex.Message}";
                    IsLoading = false;
                });
            }
        }

        private void LaunchGame(object? parameter)
        {
            if (parameter is GameInfo game)
            {
                try
                {
                    // Record the game launch in play history
                    var gameKey = GamePlayHistoryService.GetGameKey(game);
                    _playHistoryService.RecordGameLaunch(gameKey, game.Name);

                    // Start monitoring the game process
                    GameProcessMonitoringService.Instance.StartMonitoring(game);

                    // Notify that a game was launched (triggers Dashboard update)
                    GameLaunchEventService.Instance.NotifyGameLaunched();

                    // Launch game using its launch command
                    if (!string.IsNullOrEmpty(game.LaunchCommand))
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = game.LaunchCommand,
                            UseShellExecute = true
                        });
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to launch game: {ex.Message}");
                }
            }
        }

        private void DetectInstalledPlatforms()
        {
            try
            {
                // Initialize services to detect installed platforms
                var steamService = new SteamLibraryService();
                var epicService = new EpicGamesService();
                var gogService = new GOGLibraryService();
                var xboxService = new XboxLibraryService();
                var originService = new OriginLibraryService();
                var ubisoftService = new UbisoftLibraryService();
                var battleNetService = new BattleNetLibraryService();
                var rockstarService = new RockstarLibraryService();
                var riotService = new RiotLibraryService();

                // Check each platform and add to installed list
                if (steamService.IsSteamInstalled())
                    InstalledLaunchers.Add(GameLauncher.Steam);

                if (epicService.IsEpicInstalled())
                    InstalledLaunchers.Add(GameLauncher.EpicGames);

                if (gogService.IsGOGInstalled())
                    InstalledLaunchers.Add(GameLauncher.GOG);

                if (xboxService.IsXboxInstalled())
                    InstalledLaunchers.Add(GameLauncher.Xbox);

                if (originService.IsOriginInstalled())
                    InstalledLaunchers.Add(GameLauncher.Origin);

                if (ubisoftService.IsUbisoftInstalled())
                    InstalledLaunchers.Add(GameLauncher.Ubisoft);

                // Use proper services for these platforms
                if (battleNetService.IsBattleNetInstalled())
                    InstalledLaunchers.Add(GameLauncher.BattleNet);

                if (rockstarService.IsRockstarInstalled())
                    InstalledLaunchers.Add(GameLauncher.Rockstar);

                if (riotService.IsRiotInstalled())
                    InstalledLaunchers.Add(GameLauncher.RiotClient);

                // Check other platforms (using basic path checking)
                if (Directory.Exists(@"C:\Program Files (x86)\Paradox Interactive") || Directory.Exists(@"C:\Program Files\Paradox Interactive"))
                    InstalledLaunchers.Add(GameLauncher.Paradox);

                if (Directory.Exists(@"C:\Program Files\Amazon Games") || Directory.Exists(@"C:\Users\" + Environment.UserName + @"\AppData\Local\Amazon Games"))
                    InstalledLaunchers.Add(GameLauncher.AmazonGames);

                if (Directory.Exists(@"C:\Users\" + Environment.UserName + @"\AppData\Local\itch") || Directory.Exists(@"C:\Program Files\itch"))
                    InstalledLaunchers.Add(GameLauncher.Itch);

                if (Directory.Exists(@"C:\Program Files\Humble App") || Directory.Exists(@"C:\Users\" + Environment.UserName + @"\AppData\Local\Programs\Humble"))
                    InstalledLaunchers.Add(GameLauncher.Humble);

                // Notify property changes for all platform installation status
                OnPropertyChanged(nameof(IsSteamInstalled));
                OnPropertyChanged(nameof(IsEpicInstalled));
                OnPropertyChanged(nameof(IsGogInstalled));
                OnPropertyChanged(nameof(IsXboxInstalled));
                OnPropertyChanged(nameof(IsOriginInstalled));
                OnPropertyChanged(nameof(IsUbisoftInstalled));
                OnPropertyChanged(nameof(IsBattleNetInstalled));
                OnPropertyChanged(nameof(IsRockstarInstalled));
                OnPropertyChanged(nameof(IsRiotClientInstalled));
                OnPropertyChanged(nameof(IsParadoxInstalled));
                OnPropertyChanged(nameof(IsAmazonGamesInstalled));
                OnPropertyChanged(nameof(IsItchInstalled));
                OnPropertyChanged(nameof(IsHumbleInstalled));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error detecting installed platforms: {ex.Message}");
            }
        }

        private void ToggleFavorite(object? parameter)
        {
            if (parameter is GameInfo game)
            {
                // Toggle the favorite status (GameInfo will handle UI notification)
                game.IsFavorite = !game.IsFavorite;

                // Save the updated favorites to persist across sessions
                _preferencesService.ToggleFavorite(game.Name, game.IsFavorite);
            }
        }

        private void OpenInstallFolder(object? parameter)
        {
            if (parameter is GameInfo game && !string.IsNullOrEmpty(game.InstallPath))
            {
                try
                {
                    var folderPath = Path.GetDirectoryName(game.InstallPath);
                    if (!string.IsNullOrEmpty(folderPath) && Directory.Exists(folderPath))
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = folderPath,
                            UseShellExecute = true
                        });
                        ToastService.Instance.Success($"Opened folder for {game.Name}");
                    }
                    else
                    {
                        ToastService.Instance.Warning("Install folder not found");
                    }
                }
                catch (Exception ex)
                {
                    ToastService.Instance.Error($"Failed to open folder: {ex.Message}");
                }
            }
        }

        private void CreateDesktopShortcut(object? parameter)
        {
            if (parameter is GameInfo game && !string.IsNullOrEmpty(game.InstallPath))
            {
                try
                {
                    var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    var shortcutPath = Path.Combine(desktopPath, $"{game.Name}.lnk");

                    // Use PowerShell to create shortcut
                    var psScript = $@"
                        $shell = New-Object -ComObject WScript.Shell
                        $shortcut = $shell.CreateShortcut('{shortcutPath.Replace("'", "''")}')
                        $shortcut.TargetPath = '{game.InstallPath.Replace("'", "''")}'
                        $shortcut.WorkingDirectory = '{(Path.GetDirectoryName(game.InstallPath) ?? "").Replace("'", "''")}'
                        $shortcut.Description = 'Launch {game.Name.Replace("'", "''")}'
                        $shortcut.Save()
                    ";

                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{psScript.Replace("\"", "\\\"")}\"",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    System.Diagnostics.Process.Start(psi)?.WaitForExit(5000);

                    ToastService.Instance.Success($"Desktop shortcut created for {game.Name}");
                }
                catch (Exception ex)
                {
                    ToastService.Instance.Error($"Failed to create shortcut: {ex.Message}");
                }
            }
        }

        private void CopyGameName(object? parameter)
        {
            if (parameter is GameInfo game)
            {
                try
                {
                    System.Windows.Clipboard.SetText(game.Name);
                    ToastService.Instance.Info($"Copied \"{game.Name}\" to clipboard");
                }
                catch (Exception ex)
                {
                    ToastService.Instance.Error($"Failed to copy: {ex.Message}");
                }
            }
        }
    }

    /// <summary>
    /// Represents a platform item for the "More Platforms" dropdown
    /// </summary>
    public class PlatformItem
    {
        public string Name { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Color { get; set; } = "#FFFFFF";
        public GameLauncher Launcher { get; set; }
        public int GameCount { get; set; }
    }
}
