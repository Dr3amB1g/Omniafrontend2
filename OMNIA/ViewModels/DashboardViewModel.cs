using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using OMNIA.Models;
using OMNIA.Services;
using OMNIA.Utils;

namespace OMNIA.ViewModels
{
    public class DashboardViewModel : ViewModelBase, IDisposable
    {
        private readonly HardwareMonitorService _hardwareService;
        private readonly GameLibraryService _gameLibraryService;
        private readonly GamePlayHistoryService _playHistoryService;
        private readonly WebShortcutsService _webShortcutsService;
        private readonly WidgetConfigService _widgetConfigService;
        private readonly DispatcherTimer _updateTimer;
        private readonly DispatcherTimer _clockTimer;
        private readonly DispatcherTimer _recentlyPlayedTimer;
        private readonly DispatcherTimer _weatherTimer;
        private readonly DispatcherTimer _countdownTimer;
        private bool _disposed;

        // CPU Stats
        private double _cpuUsage;
        public double CpuUsage
        {
            get => _cpuUsage;
            set => SetProperty(ref _cpuUsage, value);
        }

        private string _cpuUsageText = "0%";
        public string CpuUsageText
        {
            get => _cpuUsageText;
            set => SetProperty(ref _cpuUsageText, value);
        }

        // GPU Stats
        private double _gpuUsage;
        public double GpuUsage
        {
            get => _gpuUsage;
            set => SetProperty(ref _gpuUsage, value);
        }

        private string _gpuUsageText = "0%";
        public string GpuUsageText
        {
            get => _gpuUsageText;
            set => SetProperty(ref _gpuUsageText, value);
        }

        // RAM Stats
        private double _ramUsagePercent;
        public double RamUsagePercent
        {
            get => _ramUsagePercent;
            set => SetProperty(ref _ramUsagePercent, value);
        }

        private string _ramUsageText = "0 GB";
        public string RamUsageText
        {
            get => _ramUsageText;
            set => SetProperty(ref _ramUsageText, value);
        }

        // Temperature
        private double _cpuTemperature;
        public double CpuTemperature
        {
            get => _cpuTemperature;
            set => SetProperty(ref _cpuTemperature, value);
        }

        private string _cpuTempText = "0°C";
        public string CpuTempText
        {
            get => _cpuTempText;
            set => SetProperty(ref _cpuTempText, value);
        }

        // Gaming Platform Detection
        public bool IsSteamInstalled { get; private set; }
        public bool IsEpicInstalled { get; private set; }
        public bool IsGogInstalled { get; private set; }
        public bool IsXboxInstalled { get; private set; }
        public bool IsOriginInstalled { get; private set; }
        public bool IsUbisoftInstalled { get; private set; }
        public bool IsBattleNetInstalled { get; private set; }
        public bool IsRockstarInstalled { get; private set; }
        public bool IsAmazonGamesInstalled { get; private set; }
        public bool IsItchInstalled { get; private set; }
        public bool IsRiotClientInstalled { get; private set; }
        public bool IsParadoxInstalled { get; private set; }
        public bool IsHumbleInstalled { get; private set; }

        // Communication Apps Detection
        public bool IsDiscordInstalled { get; private set; }
        public bool IsTeamSpeakInstalled { get; private set; }
        public bool IsGuildedInstalled { get; private set; }
        public bool IsVentriloInstalled { get; private set; }
        public bool IsMumbleInstalled { get; private set; }

        // Streaming & Recording Apps Detection
        public bool IsOBSInstalled { get; private set; }
        public bool IsStreamlabsInstalled { get; private set; }
        public bool IsShadowPlayInstalled { get; private set; }
        public bool IsMedalInstalled { get; private set; }
        public bool IsXboxGameBarInstalled { get; private set; }

        // Gaming Utilities Detection
        public bool IsMSIAfterburnerInstalled { get; private set; }
        public bool IsGeForceExperienceInstalled { get; private set; }
        public bool IsAMDAdrenalinInstalled { get; private set; }
        public bool IsRazerCortexInstalled { get; private set; }
        public bool IsRTSSInstalled { get; private set; }

        // Category Visibility (hide empty sections)
        public bool HasAnyGamingPlatforms => IsSteamInstalled || IsEpicInstalled || IsGogInstalled ||
            IsXboxInstalled || IsOriginInstalled || IsUbisoftInstalled || IsBattleNetInstalled ||
            IsRockstarInstalled || IsAmazonGamesInstalled || IsItchInstalled || IsRiotClientInstalled ||
            IsParadoxInstalled || IsHumbleInstalled;

        public bool HasAnyCommunicationApps => IsDiscordInstalled || IsTeamSpeakInstalled ||
            IsGuildedInstalled || IsVentriloInstalled || IsMumbleInstalled;

        public bool HasAnyStreamingApps => IsOBSInstalled || IsStreamlabsInstalled ||
            IsShadowPlayInstalled || IsMedalInstalled || IsXboxGameBarInstalled;

        public bool HasAnyHardwareApps => IsMSIAfterburnerInstalled || IsGeForceExperienceInstalled ||
            IsAMDAdrenalinInstalled || IsRazerCortexInstalled || IsRTSSInstalled;

        // Platform Filter Toggle
        private bool _showAllPlatforms = false;
        public bool ShowAllPlatforms
        {
            get => _showAllPlatforms;
            set => SetProperty(ref _showAllPlatforms, value);
        }

        // Communication filter toggle
        private bool _showAllCommunication = false;
        public bool ShowAllCommunication
        {
            get => _showAllCommunication;
            set => SetProperty(ref _showAllCommunication, value);
        }

        // Streaming filter toggle
        private bool _showAllStreaming = false;
        public bool ShowAllStreaming
        {
            get => _showAllStreaming;
            set => SetProperty(ref _showAllStreaming, value);
        }

        // Utilities filter toggle
        private bool _showAllUtilities = false;
        public bool ShowAllUtilities
        {
            get => _showAllUtilities;
            set => SetProperty(ref _showAllUtilities, value);
        }

        // Dashboard Stat Card Properties
        private int _totalGamesCount;
        public int TotalGamesCount
        {
            get => _totalGamesCount;
            set => SetProperty(ref _totalGamesCount, value);
        }

        private int _totalHoursPlayed;
        public int TotalHoursPlayed
        {
            get => _totalHoursPlayed;
            set => SetProperty(ref _totalHoursPlayed, value);
        }

        private int _connectedPlatformsCount;
        public int ConnectedPlatformsCount
        {
            get => _connectedPlatformsCount;
            set => SetProperty(ref _connectedPlatformsCount, value);
        }

        private int _recentSessionsCount;
        public int RecentSessionsCount
        {
            get => _recentSessionsCount;
            set => SetProperty(ref _recentSessionsCount, value);
        }

        // Platform Launch Commands
        public ICommand TogglePlatformFilterCommand { get; }
        public ICommand ToggleCommunicationFilterCommand { get; }
        public ICommand ToggleStreamingFilterCommand { get; }
        public ICommand ToggleUtilitiesFilterCommand { get; }
        public ICommand LaunchSteamCommand { get; }
        public ICommand LaunchEpicCommand { get; }
        public ICommand LaunchGOGCommand { get; }
        public ICommand LaunchXboxCommand { get; }
        public ICommand LaunchOriginCommand { get; }
        public ICommand LaunchUbisoftCommand { get; }
        public ICommand LaunchBattleNetCommand { get; }
        public ICommand LaunchRockstarCommand { get; }
        public ICommand LaunchAmazonGamesCommand { get; }
        public ICommand LaunchItchCommand { get; }
        public ICommand LaunchRiotClientCommand { get; }
        public ICommand LaunchParadoxCommand { get; }
        public ICommand LaunchHumbleCommand { get; }

        // Communication App Launch Commands
        public ICommand LaunchDiscordCommand { get; }
        public ICommand LaunchTeamSpeakCommand { get; }
        public ICommand LaunchGuildedCommand { get; }
        public ICommand LaunchVentriloCommand { get; }
        public ICommand LaunchMumbleCommand { get; }

        // Streaming & Recording Launch Commands
        public ICommand LaunchOBSCommand { get; }
        public ICommand LaunchStreamlabsCommand { get; }
        public ICommand LaunchShadowPlayCommand { get; }
        public ICommand LaunchMedalCommand { get; }
        public ICommand LaunchXboxGameBarCommand { get; }

        // Gaming Utilities Launch Commands
        public ICommand LaunchMSIAfterburnerCommand { get; }
        public ICommand LaunchGeForceExperienceCommand { get; }
        public ICommand LaunchAMDAdrenalinCommand { get; }
        public ICommand LaunchRazerCortexCommand { get; }
        public ICommand LaunchRTSSCommand { get; }

        // Web Shortcuts Commands
        public ICommand OpenTwitchCommand { get; }
        public ICommand OpenYouTubeGamingCommand { get; }
        public ICommand OpenKickCommand { get; }
        public ICommand EditWebShortcutsCommand { get; }

        // Recently Played Games
        public ObservableCollection<GameInfo> RecentlyPlayedGames { get; } = new ObservableCollection<GameInfo>();
        public ICommand LaunchGameCommand { get; }

        // Carousel Navigation for Recently Played Games
        private int _carouselStartIndex = 0;
        private const int CarouselVisibleCount = 3;

        public ObservableCollection<GameInfo> VisibleRecentlyPlayedGames { get; } = new ObservableCollection<GameInfo>();

        public bool CanCarouselPrev => _carouselStartIndex > 0;
        public bool CanCarouselNext => _carouselStartIndex + CarouselVisibleCount < RecentlyPlayedGames.Count;

        public ICommand CarouselPrevCommand { get; }
        public ICommand CarouselNextCommand { get; }

        private void CarouselPrev()
        {
            if (_carouselStartIndex > 0)
            {
                _carouselStartIndex--;
                UpdateVisibleGames();
            }
        }

        private void CarouselNext()
        {
            if (_carouselStartIndex + CarouselVisibleCount < RecentlyPlayedGames.Count)
            {
                _carouselStartIndex++;
                UpdateVisibleGames();
            }
        }

        private void UpdateVisibleGames()
        {
            VisibleRecentlyPlayedGames.Clear();
            var visibleGames = RecentlyPlayedGames.Skip(_carouselStartIndex).Take(CarouselVisibleCount);
            foreach (var game in visibleGames)
            {
                VisibleRecentlyPlayedGames.Add(game);
            }
            OnPropertyChanged(nameof(CanCarouselPrev));
            OnPropertyChanged(nameof(CanCarouselNext));
        }

        // Web Shortcuts
        public ObservableCollection<WebShortcut> WebShortcuts { get; } = new ObservableCollection<WebShortcut>();
        public ICommand OpenWebShortcutCommand { get; }

        // Widget Visibility (based on user configuration)
        private bool _isClockWidgetVisible = true;
        public bool IsClockWidgetVisible
        {
            get => _isClockWidgetVisible;
            set => SetProperty(ref _isClockWidgetVisible, value);
        }

        private bool _isSystemStatsWidgetVisible = true;
        public bool IsSystemStatsWidgetVisible
        {
            get => _isSystemStatsWidgetVisible;
            set => SetProperty(ref _isSystemStatsWidgetVisible, value);
        }

        private bool _isRecentGamesWidgetVisible = true;
        public bool IsRecentGamesWidgetVisible
        {
            get => _isRecentGamesWidgetVisible;
            set => SetProperty(ref _isRecentGamesWidgetVisible, value);
        }

        private bool _isWeatherWidgetVisible;
        public bool IsWeatherWidgetVisible
        {
            get => _isWeatherWidgetVisible;
            set => SetProperty(ref _isWeatherWidgetVisible, value);
        }

        private bool _isNotesWidgetVisible;
        public bool IsNotesWidgetVisible
        {
            get => _isNotesWidgetVisible;
            set => SetProperty(ref _isNotesWidgetVisible, value);
        }

        private bool _isGoalsWidgetVisible;
        public bool IsGoalsWidgetVisible
        {
            get => _isGoalsWidgetVisible;
            set => SetProperty(ref _isGoalsWidgetVisible, value);
        }

        private bool _isCountdownWidgetVisible;
        public bool IsCountdownWidgetVisible
        {
            get => _isCountdownWidgetVisible;
            set => SetProperty(ref _isCountdownWidgetVisible, value);
        }

        private bool _canAddMoreWidgets = true;
        public bool CanAddMoreWidgets
        {
            get => _canAddMoreWidgets;
            set => SetProperty(ref _canAddMoreWidgets, value);
        }

        // Clock Widget Properties
        private string _currentTime = "12:00";
        public string CurrentTime
        {
            get => _currentTime;
            set => SetProperty(ref _currentTime, value);
        }

        private string _timePeriod = "AM";
        public string TimePeriod
        {
            get => _timePeriod;
            set => SetProperty(ref _timePeriod, value);
        }

        private string _currentDate = "";
        public string CurrentDate
        {
            get => _currentDate;
            set => SetProperty(ref _currentDate, value);
        }

        private string _welcomeGreeting = "Welcome back";
        public string WelcomeGreeting
        {
            get => _welcomeGreeting;
            set => SetProperty(ref _welcomeGreeting, value);
        }

        private string _userDisplayName = "Gamer";
        public string UserDisplayName
        {
            get => _userDisplayName;
            set => SetProperty(ref _userDisplayName, value);
        }

        private string _timeZoneDisplay = "";
        public string TimeZoneDisplay
        {
            get => _timeZoneDisplay;
            set => SetProperty(ref _timeZoneDisplay, value);
        }

        // Weather Widget Properties
        private readonly WeatherService _weatherService = new WeatherService();
        private string _weatherTemperature = "--°";
        public string WeatherTemperature
        {
            get => _weatherTemperature;
            set => SetProperty(ref _weatherTemperature, value);
        }

        private string _weatherCondition = "Loading...";
        public string WeatherCondition
        {
            get => _weatherCondition;
            set => SetProperty(ref _weatherCondition, value);
        }

        private string _weatherIcon = "🌡️";
        public string WeatherIcon
        {
            get => _weatherIcon;
            set => SetProperty(ref _weatherIcon, value);
        }

        private string _weatherLocation = "Detecting...";
        public string WeatherLocation
        {
            get => _weatherLocation;
            set => SetProperty(ref _weatherLocation, value);
        }

        private string _weatherHighLow = "";
        public string WeatherHighLow
        {
            get => _weatherHighLow;
            set => SetProperty(ref _weatherHighLow, value);
        }

        private int _weatherHumidity;
        public int WeatherHumidity
        {
            get => _weatherHumidity;
            set => SetProperty(ref _weatherHumidity, value);
        }

        private double _weatherWindSpeed;
        public double WeatherWindSpeed
        {
            get => _weatherWindSpeed;
            set => SetProperty(ref _weatherWindSpeed, value);
        }

        // Notes Widget Properties
        private string _quickNote = "";
        public string QuickNote
        {
            get => _quickNote;
            set
            {
                if (SetProperty(ref _quickNote, value))
                    SaveQuickNote();
            }
        }

        // Goals Widget Properties
        public ObservableCollection<GamingGoal> GamingGoals { get; } = new ObservableCollection<GamingGoal>();

        // Countdown Widget Properties
        public ObservableCollection<CountdownEvent> CountdownEvents { get; } = new ObservableCollection<CountdownEvent>();

        // Enabled widgets collection for dynamic binding
        public ObservableCollection<DashboardWidgetConfig> EnabledWidgets { get; } = new ObservableCollection<DashboardWidgetConfig>();

        public DashboardViewModel()
        {
            _hardwareService = new HardwareMonitorService();
            _hardwareService.Initialize();

            _gameLibraryService = new GameLibraryService();
            _playHistoryService = new GamePlayHistoryService();
            _webShortcutsService = new WebShortcutsService();
            _widgetConfigService = new WidgetConfigService();
            DetectGamingPlatforms();
            LoadWebShortcuts();
            LoadWidgetConfiguration();

            // Initialize carousel commands
            CarouselPrevCommand = new RelayCommand(_ => CarouselPrev());
            CarouselNextCommand = new RelayCommand(_ => CarouselNext());

            // Initialize launch commands
            LaunchSteamCommand = new RelayCommand(_ => LaunchPlatform("Steam"));
            LaunchEpicCommand = new RelayCommand(_ => LaunchPlatform("Epic"));
            LaunchGOGCommand = new RelayCommand(_ => LaunchPlatform("GOG"));
            LaunchXboxCommand = new RelayCommand(_ => LaunchPlatform("Xbox"));
            LaunchOriginCommand = new RelayCommand(_ => LaunchPlatform("Origin"));
            LaunchUbisoftCommand = new RelayCommand(_ => LaunchPlatform("Ubisoft"));
            LaunchBattleNetCommand = new RelayCommand(_ => LaunchPlatform("BattleNet"));
            LaunchRockstarCommand = new RelayCommand(_ => LaunchPlatform("Rockstar"));
            LaunchAmazonGamesCommand = new RelayCommand(_ => LaunchPlatform("AmazonGames"));
            LaunchItchCommand = new RelayCommand(_ => LaunchPlatform("Itch"));
            LaunchRiotClientCommand = new RelayCommand(_ => LaunchPlatform("RiotClient"));
            LaunchParadoxCommand = new RelayCommand(_ => LaunchPlatform("Paradox"));
            LaunchHumbleCommand = new RelayCommand(_ => LaunchPlatform("Humble"));

            // Initialize communication app commands
            LaunchDiscordCommand = new RelayCommand(_ => LaunchApp("Discord"));
            LaunchTeamSpeakCommand = new RelayCommand(_ => LaunchApp("TeamSpeak"));
            LaunchGuildedCommand = new RelayCommand(_ => LaunchApp("Guilded"));
            LaunchVentriloCommand = new RelayCommand(_ => LaunchApp("Ventrilo"));
            LaunchMumbleCommand = new RelayCommand(_ => LaunchApp("Mumble"));

            // Initialize streaming & recording commands
            LaunchOBSCommand = new RelayCommand(_ => LaunchApp("OBS"));
            LaunchStreamlabsCommand = new RelayCommand(_ => LaunchApp("Streamlabs"));
            LaunchShadowPlayCommand = new RelayCommand(_ => LaunchApp("ShadowPlay"));
            LaunchMedalCommand = new RelayCommand(_ => LaunchApp("Medal"));
            LaunchXboxGameBarCommand = new RelayCommand(_ => LaunchApp("XboxGameBar"));

            // Initialize gaming utilities commands
            LaunchMSIAfterburnerCommand = new RelayCommand(_ => LaunchApp("MSIAfterburner"));
            LaunchGeForceExperienceCommand = new RelayCommand(_ => LaunchApp("GeForceExperience"));
            LaunchAMDAdrenalinCommand = new RelayCommand(_ => LaunchApp("AMDAdrenalin"));
            LaunchRazerCortexCommand = new RelayCommand(_ => LaunchApp("RazerCortex"));
            LaunchRTSSCommand = new RelayCommand(_ => LaunchApp("RTSS"));

            // Initialize web shortcuts commands
            OpenTwitchCommand = new RelayCommand(_ => OpenUrl("https://www.twitch.tv"));
            OpenYouTubeGamingCommand = new RelayCommand(_ => OpenUrl("https://www.youtube.com/gaming"));
            OpenKickCommand = new RelayCommand(_ => OpenUrl("https://kick.com"));
            EditWebShortcutsCommand = new RelayCommand(_ => EditWebShortcuts());
            OpenWebShortcutCommand = new RelayCommand(OpenWebShortcut);

            // Initialize toggle filter commands
            TogglePlatformFilterCommand = new RelayCommand(_ => ShowAllPlatforms = !ShowAllPlatforms);
            ToggleCommunicationFilterCommand = new RelayCommand(_ => ShowAllCommunication = !ShowAllCommunication);
            ToggleStreamingFilterCommand = new RelayCommand(_ => ShowAllStreaming = !ShowAllStreaming);
            ToggleUtilitiesFilterCommand = new RelayCommand(_ => ShowAllUtilities = !ShowAllUtilities);

            // Initialize game launch command
            LaunchGameCommand = new RelayCommand(LaunchGame);

            // Load recently played games
            LoadRecentlyPlayedGames();

            // Initialize stat card values
            UpdateDashboardStats();

            // Subscribe to game launch events to update recently played immediately
            GameLaunchEventService.Instance.GameLaunched += (s, e) =>
            {
                // Use Dispatcher to ensure UI thread access
                System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                {
                    // Add a small delay to ensure the play history file is saved
                    var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
                    timer.Tick += (ts, te) =>
                    {
                        timer.Stop();
                        LoadRecentlyPlayedGames();
                    };
                    timer.Start();
                }));
            };

            // Initial update
            UpdateStats();

            // Setup timer for updates every 2 seconds (lighter than hardware page)
            _updateTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2)
            };
            _updateTimer.Tick += (s, e) => UpdateStats();
            _updateTimer.Start();

            // Setup timer for refreshing recently played games and stats every 10 seconds
            _recentlyPlayedTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(10)
            };
            _recentlyPlayedTimer.Tick += (s, e) =>
            {
                LoadRecentlyPlayedGames();
                UpdateDashboardStats();
            };
            _recentlyPlayedTimer.Start();

            // Setup clock timer (updates every second for accurate time)
            UpdateClock();
            _clockTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _clockTimer.Tick += (s, e) => UpdateClock();
            _clockTimer.Start();

            // Load widget data
            LoadQuickNote();
            LoadGamingGoals();
            LoadCountdownEvents();

            // Load weather data asynchronously
            _ = LoadWeatherAsync();

            // Setup weather refresh timer (every 30 minutes)
            _weatherTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(30)
            };
            _weatherTimer.Tick += async (s, e) => await LoadWeatherAsync();
            _weatherTimer.Start();

            // Setup countdown refresh timer (every minute for accurate countdowns)
            _countdownTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(1)
            };
            _countdownTimer.Tick += (s, e) => RefreshCountdownDisplays();
            _countdownTimer.Start();
        }

        private void UpdateStats()
        {
            try
            {
                // Update CPU
                var cpuInfo = _hardwareService.GetCpuInfo();
                CpuUsage = Math.Round(cpuInfo.Usage, 0);
                CpuUsageText = $"{CpuUsage:F0}%";
                CpuTemperature = Math.Round(cpuInfo.Temperature, 0);
                CpuTempText = $"{CpuTemperature:F0}°C";

                // Update GPU
                var gpuInfo = _hardwareService.GetGpuInfo();
                GpuUsage = Math.Round(gpuInfo.Usage, 0);
                GpuUsageText = $"{GpuUsage:F0}%";

                // Update RAM
                var memoryInfo = _hardwareService.GetMemoryInfo();
                RamUsagePercent = Math.Round(memoryInfo.UsagePercent, 0);
                RamUsageText = $"{memoryInfo.UsedGB:F1} GB";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Dashboard monitoring error: {ex.Message}");
            }
        }

        private void UpdateClock()
        {
            var now = DateTime.Now;
            CurrentTime = now.ToString("h:mm");
            TimePeriod = now.ToString("tt");
            CurrentDate = now.ToString("dddd, MMMM d");
            TimeZoneDisplay = TimeZoneInfo.Local.DisplayName;

            // Time-based greeting
            WelcomeGreeting = now.Hour switch
            {
                >= 5 and < 12 => "Good morning",
                >= 12 and < 17 => "Good afternoon",
                >= 17 and < 21 => "Good evening",
                _ => "Good night"
            };
        }

        private void DetectGamingPlatforms()
        {
            try
            {
                var steamService = new SteamLibraryService();
                var epicService = new EpicGamesService();
                var gogService = new GOGLibraryService();
                var xboxService = new XboxLibraryService();
                var originService = new OriginLibraryService();
                var ubisoftService = new UbisoftLibraryService();

                IsSteamInstalled = steamService.IsSteamInstalled();
                IsEpicInstalled = epicService.IsEpicInstalled();
                IsGogInstalled = gogService.IsGOGInstalled();
                IsXboxInstalled = xboxService.IsXboxInstalled();
                IsOriginInstalled = originService.IsOriginInstalled();
                IsUbisoftInstalled = ubisoftService.IsUbisoftInstalled();

                // Detect Battle.net
                IsBattleNetInstalled = CheckBattleNetInstalled();

                // Detect Rockstar Games Launcher
                IsRockstarInstalled = CheckRockstarInstalled();

                // Detect Amazon Games
                IsAmazonGamesInstalled = CheckAmazonGamesInstalled();

                // Detect Itch.io
                IsItchInstalled = CheckItchInstalled();

                // Detect Riot Client
                IsRiotClientInstalled = CheckRiotClientInstalled();

                // Detect Paradox Launcher
                IsParadoxInstalled = CheckParadoxInstalled();

                // Detect Humble App
                IsHumbleInstalled = CheckHumbleInstalled();

                // Detect Communication Apps
                IsDiscordInstalled = CheckDiscordInstalled();
                IsTeamSpeakInstalled = CheckTeamSpeakInstalled();
                IsGuildedInstalled = CheckGuildedInstalled();
                IsVentriloInstalled = CheckVentriloInstalled();
                IsMumbleInstalled = CheckMumbleInstalled();

                // Detect Streaming & Recording Apps
                IsOBSInstalled = CheckOBSInstalled();
                IsStreamlabsInstalled = CheckStreamlabsInstalled();
                IsShadowPlayInstalled = CheckShadowPlayInstalled();
                IsMedalInstalled = CheckMedalInstalled();
                IsXboxGameBarInstalled = true; // Built into Windows 10/11

                // Detect Gaming Utilities
                IsMSIAfterburnerInstalled = CheckMSIAfterburnerInstalled();
                IsGeForceExperienceInstalled = CheckGeForceExperienceInstalled();
                IsAMDAdrenalinInstalled = CheckAMDAdrenalinInstalled();
                IsRazerCortexInstalled = CheckRazerCortexInstalled();
                IsRTSSInstalled = CheckRTSSInstalled();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Platform detection error: {ex.Message}");
            }
        }

        private bool CheckBattleNetInstalled()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Blizzard Entertainment\Battle.net") ??
                               Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Blizzard Entertainment\Battle.net");
                return key != null;
            }
            catch { return false; }
        }

        private bool CheckRockstarInstalled()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Rockstar Games\Launcher") ??
                               Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Rockstar Games\Launcher");
                return key != null;
            }
            catch { return false; }
        }

        private bool CheckAmazonGamesInstalled()
        {
            try
            {
                var amazonPath = @"C:\Users\" + Environment.UserName + @"\AppData\Local\Amazon Games\App\Amazon Games.exe";
                return System.IO.File.Exists(amazonPath);
            }
            catch { return false; }
        }

        private bool CheckItchInstalled()
        {
            try
            {
                var itchPath = @"C:\Users\" + Environment.UserName + @"\AppData\Local\itch\itch.exe";
                return System.IO.File.Exists(itchPath);
            }
            catch { return false; }
        }

        private bool CheckRiotClientInstalled()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Riot Games\Riot Client") ??
                               Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Riot Games\Riot Client");
                if (key != null) return true;

                // Fallback: Check common install path
                var riotPath = @"C:\Riot Games\Riot Client\RiotClientServices.exe";
                return System.IO.File.Exists(riotPath);
            }
            catch { return false; }
        }

        private bool CheckParadoxInstalled()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Paradox Interactive\Paradox Launcher") ??
                               Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Paradox Interactive\Paradox Launcher");
                return key != null;
            }
            catch { return false; }
        }

        private bool CheckHumbleInstalled()
        {
            try
            {
                var humblePath = @"C:\Users\" + Environment.UserName + @"\AppData\Local\Programs\Humble\Humble App.exe";
                return System.IO.File.Exists(humblePath);
            }
            catch { return false; }
        }

        private void LaunchPlatform(string platform)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"Attempting to launch {platform}");
                string? executablePath = null;

                switch (platform)
                {
                    case "Steam":
                        // Get Steam path from registry
                        using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam") ??
                                        Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Valve\Steam"))
                        {
                            if (key != null)
                            {
                                var installPath = key.GetValue("InstallPath") as string;
                                if (!string.IsNullOrEmpty(installPath))
                                {
                                    executablePath = System.IO.Path.Combine(installPath, "steam.exe");
                                    System.Diagnostics.Debug.WriteLine($"Found Steam at: {executablePath}");
                                }
                            }
                        }
                        break;

                    case "Epic":
                        // Launch Epic Games Launcher using protocol
                        System.Diagnostics.Debug.WriteLine("Launching Epic Games via protocol");
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = "com.epicgames.launcher://",
                            UseShellExecute = true
                        });
                        return;

                    case "GOG":
                        using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\GOG.com\GalaxyClient\paths") ??
                                        Registry.LocalMachine.OpenSubKey(@"SOFTWARE\GOG.com\GalaxyClient\paths"))
                        {
                            if (key != null)
                            {
                                var installPath = key.GetValue("client") as string;
                                if (!string.IsNullOrEmpty(installPath))
                                {
                                    executablePath = System.IO.Path.Combine(installPath, "GalaxyClient.exe");
                                    System.Diagnostics.Debug.WriteLine($"Found GOG at: {executablePath}");
                                }
                            }
                        }
                        break;

                    case "Xbox":
                        // Launch Xbox app using Windows protocol
                        System.Diagnostics.Debug.WriteLine("Launching Xbox via protocol");
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = "msxbox://",
                            UseShellExecute = true
                        });
                        return;

                    case "Origin":
                        using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Origin") ??
                                        Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Origin"))
                        {
                            if (key != null)
                            {
                                var installPath = key.GetValue("ClientPath") as string;
                                if (!string.IsNullOrEmpty(installPath))
                                {
                                    executablePath = installPath;
                                    System.Diagnostics.Debug.WriteLine($"Found Origin at: {executablePath}");
                                }
                            }
                        }
                        // Fallback: Try EA Desktop
                        if (string.IsNullOrEmpty(executablePath))
                        {
                            var eaPath = @"C:\Program Files\Electronic Arts\EA Desktop\EA Desktop\EADesktop.exe";
                            if (System.IO.File.Exists(eaPath))
                            {
                                executablePath = eaPath;
                                System.Diagnostics.Debug.WriteLine($"Found EA Desktop at: {executablePath}");
                            }
                        }
                        break;

                    case "Ubisoft":
                        // Launch Ubisoft Connect using protocol
                        System.Diagnostics.Debug.WriteLine("Launching Ubisoft via protocol");
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = "uplay://",
                            UseShellExecute = true
                        });
                        return;

                    case "BattleNet":
                        using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Blizzard Entertainment\Battle.net\Capabilities") ??
                                        Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Blizzard Entertainment\Battle.net\Capabilities"))
                        {
                            if (key != null)
                            {
                                var installPath = key.GetValue("ApplicationIcon") as string;
                                if (!string.IsNullOrEmpty(installPath))
                                {
                                    executablePath = installPath.Replace("\"", "").Split(',')[0];
                                    System.Diagnostics.Debug.WriteLine($"Found Battle.net at: {executablePath}");
                                }
                            }
                        }
                        // Fallback: Try default path
                        if (string.IsNullOrEmpty(executablePath))
                        {
                            var battleNetPath = @"C:\Program Files (x86)\Battle.net\Battle.net Launcher.exe";
                            if (System.IO.File.Exists(battleNetPath))
                            {
                                executablePath = battleNetPath;
                                System.Diagnostics.Debug.WriteLine($"Found Battle.net at default path: {executablePath}");
                            }
                        }
                        break;

                    case "Rockstar":
                        using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Rockstar Games\Launcher") ??
                                        Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Rockstar Games\Launcher"))
                        {
                            if (key != null)
                            {
                                var installPath = key.GetValue("InstallFolder") as string;
                                if (!string.IsNullOrEmpty(installPath))
                                {
                                    executablePath = System.IO.Path.Combine(installPath, "Launcher.exe");
                                    System.Diagnostics.Debug.WriteLine($"Found Rockstar at: {executablePath}");
                                }
                            }
                        }
                        break;

                    case "AmazonGames":
                        var amazonPath = @"C:\Users\" + Environment.UserName + @"\AppData\Local\Amazon Games\App\Amazon Games.exe";
                        if (System.IO.File.Exists(amazonPath))
                        {
                            executablePath = amazonPath;
                            System.Diagnostics.Debug.WriteLine($"Found Amazon Games at: {executablePath}");
                        }
                        break;

                    case "Itch":
                        var itchPath = @"C:\Users\" + Environment.UserName + @"\AppData\Local\itch\itch.exe";
                        if (System.IO.File.Exists(itchPath))
                        {
                            executablePath = itchPath;
                            System.Diagnostics.Debug.WriteLine($"Found Itch at: {executablePath}");
                        }
                        break;

                    case "RiotClient":
                        // Try registry first
                        using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Riot Games\Riot Client") ??
                                        Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Riot Games\Riot Client"))
                        {
                            if (key != null)
                            {
                                var installPath = key.GetValue("InstallLocation") as string;
                                if (!string.IsNullOrEmpty(installPath))
                                {
                                    executablePath = System.IO.Path.Combine(installPath, "RiotClientServices.exe");
                                    System.Diagnostics.Debug.WriteLine($"Found Riot Client at: {executablePath}");
                                }
                            }
                        }
                        // Fallback: Try default path
                        if (string.IsNullOrEmpty(executablePath))
                        {
                            var riotPath = @"C:\Riot Games\Riot Client\RiotClientServices.exe";
                            if (System.IO.File.Exists(riotPath))
                            {
                                executablePath = riotPath;
                                System.Diagnostics.Debug.WriteLine($"Found Riot Client at default path: {executablePath}");
                            }
                        }
                        break;

                    case "Paradox":
                        using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Paradox Interactive\Paradox Launcher") ??
                                        Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Paradox Interactive\Paradox Launcher"))
                        {
                            if (key != null)
                            {
                                var installPath = key.GetValue("InstallDir") as string;
                                if (!string.IsNullOrEmpty(installPath))
                                {
                                    executablePath = System.IO.Path.Combine(installPath, "Paradox Launcher.exe");
                                    System.Diagnostics.Debug.WriteLine($"Found Paradox at: {executablePath}");
                                }
                            }
                        }
                        break;

                    case "Humble":
                        var humblePath = @"C:\Users\" + Environment.UserName + @"\AppData\Local\Programs\Humble\Humble App.exe";
                        if (System.IO.File.Exists(humblePath))
                        {
                            executablePath = humblePath;
                            System.Diagnostics.Debug.WriteLine($"Found Humble at: {executablePath}");
                        }
                        break;
                }

                // Launch the executable if we found a path
                if (!string.IsNullOrEmpty(executablePath))
                {
                    if (System.IO.File.Exists(executablePath))
                    {
                        System.Diagnostics.Debug.WriteLine($"Launching: {executablePath}");
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = executablePath,
                            UseShellExecute = true
                        });
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"File not found: {executablePath}");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"No launch path found for {platform}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to launch {platform}: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }

        public void LoadRecentlyPlayedGames()
        {
            try
            {
                // Get all games from the library service
                var allGames = _gameLibraryService.GetAllGames();

                // Get ALL played game IDs from play history, ordered by most recent
                var allPlayedGames = _playHistoryService.GetAllPlayedGames();

                // Clear the collection
                RecentlyPlayedGames.Clear();

                // Find matching games and add them to the collection (up to 10 for carousel)
                foreach (var kvp in allPlayedGames)
                {
                    if (RecentlyPlayedGames.Count >= 10)
                        break;

                    var gameId = kvp.Key;
                    var game = allGames.FirstOrDefault(g => GamePlayHistoryService.GetGameKey(g) == gameId);
                    if (game != null)
                    {
                        // Update the LastPlayed property with the tracked time
                        game.LastPlayed = kvp.Value;

                        // Load VERTICAL cover image for recently played cards (portrait 2:3 ratio)
                        // Priority: library_600x900.jpg > CoverImagePath > header.jpg fallback
                        string? coverImagePath = null;

                        if (!string.IsNullOrEmpty(game.CoverImagePath))
                        {
                            var imageDir = Path.GetDirectoryName(game.CoverImagePath);
                            if (imageDir != null)
                            {
                                // Try library_600x900.jpg first (Steam portrait cover)
                                var portraitPath = Path.Combine(imageDir, "library_600x900.jpg");
                                if (File.Exists(portraitPath))
                                {
                                    coverImagePath = portraitPath;
                                }
                                else if (File.Exists(game.CoverImagePath))
                                {
                                    // Use existing CoverImagePath
                                    coverImagePath = game.CoverImagePath;
                                }
                            }
                        }

                        if (!string.IsNullOrEmpty(coverImagePath) && File.Exists(coverImagePath))
                        {
                            try
                            {
                                var bitmap = new BitmapImage();
                                bitmap.BeginInit();
                                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                                bitmap.UriSource = new Uri(coverImagePath, UriKind.Absolute);
                                bitmap.DecodePixelHeight = 540; // Optimize for 270px card height
                                bitmap.EndInit();
                                bitmap.Freeze();
                                game.CoverImage = bitmap;
                            }
                            catch (Exception imgEx)
                            {
                                System.Diagnostics.Debug.WriteLine($"Failed to load cover image for {game.Name}: {imgEx.Message}");
                                game.CoverImage = null;
                            }
                        }

                        RecentlyPlayedGames.Add(game);
                    }
                }

                // Update visible games for carousel (reset to start)
                _carouselStartIndex = 0;
                UpdateVisibleGames();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load recently played games: {ex.Message}");
            }
        }

        public void LaunchGame(object? parameter)
        {
            if (parameter is GameInfo game)
            {
                try
                {
                    // Record the game launch in play history
                    var gameKey = GamePlayHistoryService.GetGameKey(game);
                    _playHistoryService.RecordGameLaunch(gameKey, game.Name);

                    // Launch game using its launch command
                    if (!string.IsNullOrEmpty(game.LaunchCommand))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = game.LaunchCommand,
                            UseShellExecute = true
                        });

                        // Start monitoring the game process for session tracking
                        GameProcessMonitoringService.Instance.StartMonitoring(game);

                        // Reload recently played games to reflect the change
                        LoadRecentlyPlayedGames();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to launch game {game.Name}: {ex.Message}");
                }
            }
        }

        private void UpdateDashboardStats()
        {
            // Count total games
            var allGames = _gameLibraryService.GetAllGames();
            TotalGamesCount = allGames?.Count ?? 0;

            // Get real playtime data
            TotalHoursPlayed = (int)Math.Round(_playHistoryService.GetTotalPlaytimeHours());

            // Count connected platforms (installed ones)
            var platformCount = 0;
            if (IsSteamInstalled) platformCount++;
            if (IsEpicInstalled) platformCount++;
            if (IsGogInstalled) platformCount++;
            if (IsXboxInstalled) platformCount++;
            if (IsOriginInstalled) platformCount++;
            if (IsUbisoftInstalled) platformCount++;
            if (IsBattleNetInstalled) platformCount++;
            if (IsRockstarInstalled) platformCount++;
            if (IsAmazonGamesInstalled) platformCount++;
            if (IsItchInstalled) platformCount++;
            if (IsRiotClientInstalled) platformCount++;
            if (IsParadoxInstalled) platformCount++;
            if (IsHumbleInstalled) platformCount++;
            ConnectedPlatformsCount = platformCount;

            // Count recent sessions (last 7 days)
            RecentSessionsCount = _playHistoryService.GetSessionCountInLastDays(7);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            // Stop all timers
            _updateTimer?.Stop();
            _clockTimer?.Stop();
            _recentlyPlayedTimer?.Stop();
            _weatherTimer?.Stop();
            _countdownTimer?.Stop();

            // Dispose hardware service
            _hardwareService?.Dispose();
        }

        private bool CheckDiscordInstalled() => System.IO.File.Exists(@"C:\Users\" + Environment.UserName + @"\AppData\Local\Discord\Update.exe");
        private bool CheckTeamSpeakInstalled() => System.IO.File.Exists(@"C:\Program Files\TeamSpeak 3 Client\ts3client_win64.exe");
        private bool CheckGuildedInstalled() => System.IO.File.Exists(@"C:\Users\" + Environment.UserName + @"\AppData\Local\Programs\Guilded\Guilded.exe");
        private bool CheckVentriloInstalled() => System.IO.File.Exists(@"C:\Program Files (x86)\Ventrilo\Ventrilo.exe");
        private bool CheckMumbleInstalled() => System.IO.File.Exists(@"C:\Program Files\Mumble\mumble.exe");
        private bool CheckOBSInstalled() => System.IO.File.Exists(@"C:\Program Files\obs-studio\bin\64bit\obs64.exe");
        private bool CheckStreamlabsInstalled() => System.IO.File.Exists(@"C:\Program Files\Streamlabs OBS\Streamlabs OBS.exe");
        private bool CheckShadowPlayInstalled() => System.IO.File.Exists(@"C:\Program Files\NVIDIA Corporation\NVIDIA GeForce Experience\NVIDIA GeForce Experience.exe");
        private bool CheckMedalInstalled() => System.IO.File.Exists(@"C:\Users\" + Environment.UserName + @"\AppData\Local\Medal\app\Medal.exe");
        private bool CheckMSIAfterburnerInstalled() => System.IO.File.Exists(@"C:\Program Files (x86)\MSI Afterburner\MSIAfterburner.exe");
        private bool CheckGeForceExperienceInstalled() => System.IO.File.Exists(@"C:\Program Files\NVIDIA Corporation\NVIDIA GeForce Experience\NVIDIA GeForce Experience.exe");
        private bool CheckAMDAdrenalinInstalled() => System.IO.File.Exists(@"C:\Program Files\AMD\CNext\CNext\RadeonSoftware.exe");
        private bool CheckRazerCortexInstalled() => System.IO.File.Exists(@"C:\Program Files (x86)\Razer\Razer Cortex\RazerCortex.exe");
        private bool CheckRTSSInstalled() => System.IO.File.Exists(@"C:\Program Files (x86)\RivaTuner Statistics Server\RTSS.exe");

        private void LaunchApp(string appName)
        {
            try
            {
                if (appName == "XboxGameBar") { Process.Start(new ProcessStartInfo { FileName = "ms-gamebar://", UseShellExecute = true }); return; }
                var paths = new System.Collections.Generic.Dictionary<string, string>
                {
                    ["Discord"] = @"C:\Users\" + Environment.UserName + @"\AppData\Local\Discord\Update.exe",
                    ["TeamSpeak"] = @"C:\Program Files\TeamSpeak 3 Client\ts3client_win64.exe",
                    ["Guilded"] = @"C:\Users\" + Environment.UserName + @"\AppData\Local\Programs\Guilded\Guilded.exe",
                    ["Ventrilo"] = @"C:\Program Files (x86)\Ventrilo\Ventrilo.exe",
                    ["Mumble"] = @"C:\Program Files\Mumble\mumble.exe",
                    ["OBS"] = @"C:\Program Files\obs-studio\bin\64bit\obs64.exe",
                    ["Streamlabs"] = @"C:\Program Files\Streamlabs OBS\Streamlabs OBS.exe",
                    ["ShadowPlay"] = @"C:\Program Files\NVIDIA Corporation\NVIDIA GeForce Experience\NVIDIA GeForce Experience.exe",
                    ["Medal"] = @"C:\Users\" + Environment.UserName + @"\AppData\Local\Medal\app\Medal.exe",
                    ["MSIAfterburner"] = @"C:\Program Files (x86)\MSI Afterburner\MSIAfterburner.exe",
                    ["GeForceExperience"] = @"C:\Program Files\NVIDIA Corporation\NVIDIA GeForce Experience\NVIDIA GeForce Experience.exe",
                    ["AMDAdrenalin"] = @"C:\Program Files\AMD\CNext\CNext\RadeonSoftware.exe",
                    ["RazerCortex"] = @"C:\Program Files (x86)\Razer\Razer Cortex\RazerCortex.exe",
                    ["RTSS"] = @"C:\Program Files (x86)\RivaTuner Statistics Server\RTSS.exe"
                };
                if (paths.TryGetValue(appName, out var path) && System.IO.File.Exists(path))
                {
                    var args = appName == "Discord" ? "--processStart Discord.exe" : "";
                    Process.Start(new ProcessStartInfo { FileName = path, Arguments = args, UseShellExecute = true });
                }
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Failed to launch {appName}: {ex.Message}"); }
        }

        private void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true }); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Failed to open URL {url}: {ex.Message}"); }
        }

        private void EditWebShortcuts()
        {
            var editor = new Views.WebShortcutsEditorWindow();
            editor.Owner = System.Windows.Application.Current.MainWindow;
            if (editor.ShowDialog() == true && editor.WasSaved)
            {
                LoadWebShortcuts();
            }
        }

        private void LoadWebShortcuts()
        {
            WebShortcuts.Clear();
            var shortcuts = _webShortcutsService.LoadShortcuts();
            foreach (var shortcut in shortcuts)
            {
                WebShortcuts.Add(shortcut);
            }
        }

        private void OpenWebShortcut(object? parameter)
        {
            if (parameter is WebShortcut shortcut && !string.IsNullOrEmpty(shortcut.Url))
            {
                OpenUrl(shortcut.Url);
            }
        }

        private void LoadWidgetConfiguration()
        {
            try
            {
                var enabledWidgets = _widgetConfigService.GetEnabledWidgets();
                var enabledIds = enabledWidgets.Select(w => w.Id).ToHashSet();

                // Update visibility for each widget type
                IsClockWidgetVisible = enabledIds.Contains("clock");
                IsSystemStatsWidgetVisible = enabledIds.Contains("system_stats");
                IsRecentGamesWidgetVisible = enabledIds.Contains("recent_games");
                IsWeatherWidgetVisible = enabledIds.Contains("weather");
                IsNotesWidgetVisible = enabledIds.Contains("notes");
                IsGoalsWidgetVisible = enabledIds.Contains("goals");
                IsCountdownWidgetVisible = enabledIds.Contains("countdown");

                // Update can add more widgets
                CanAddMoreWidgets = _widgetConfigService.CanAddWidget();

                // Update enabled widgets collection
                EnabledWidgets.Clear();
                foreach (var widget in enabledWidgets)
                {
                    EnabledWidgets.Add(widget);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load widget config: {ex.Message}");
            }
        }

        /// <summary>
        /// Refreshes widget configuration (called after editing widgets)
        /// </summary>
        public void RefreshWidgets()
        {
            LoadWidgetConfiguration();
        }

        #region Weather Widget Methods

        private async Task LoadWeatherAsync()
        {
            try
            {
                var weather = await _weatherService.GetWeatherAsync();
                WeatherTemperature = weather.TemperatureDisplay;
                WeatherCondition = weather.Condition;
                WeatherIcon = weather.Icon;
                WeatherLocation = weather.LocationDisplay;
                WeatherHighLow = weather.HighLowDisplay;
                WeatherHumidity = weather.Humidity;
                WeatherWindSpeed = weather.WindSpeed;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Weather load error: {ex.Message}");
                WeatherCondition = "Unavailable";
            }
        }

        #endregion

        #region Notes Widget Methods

        private static readonly string NotesFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "OMNIA", "quick_note.txt");

        private void LoadQuickNote()
        {
            try
            {
                if (File.Exists(NotesFilePath))
                {
                    _quickNote = File.ReadAllText(NotesFilePath);
                    OnPropertyChanged(nameof(QuickNote));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Notes load error: {ex.Message}");
            }
        }

        private void SaveQuickNote()
        {
            try
            {
                var dir = Path.GetDirectoryName(NotesFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(NotesFilePath, _quickNote ?? "");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Notes save error: {ex.Message}");
            }
        }

        #endregion

        #region Goals Widget Methods

        private static readonly string GoalsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "OMNIA", "gaming_goals.json");

        private void LoadGamingGoals()
        {
            try
            {
                GamingGoals.Clear();
                if (File.Exists(GoalsFilePath))
                {
                    var json = File.ReadAllText(GoalsFilePath);
                    var goals = System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.List<GamingGoal>>(json);
                    if (goals != null)
                    {
                        foreach (var goal in goals.OrderBy(g => g.IsCompleted).ThenByDescending(g => g.CreatedDate))
                            GamingGoals.Add(goal);
                    }
                }

                // Add sample goals if empty
                if (GamingGoals.Count == 0)
                {
                    GamingGoals.Add(new GamingGoal { Title = "Reach Diamond Rank", GameName = "Valorant" });
                    GamingGoals.Add(new GamingGoal { Title = "100% Completion", GameName = "Elden Ring" });
                    GamingGoals.Add(new GamingGoal { Title = "Win 10 matches", GameName = "Apex Legends" });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Goals load error: {ex.Message}");
            }
        }

        public void SaveGamingGoals()
        {
            try
            {
                var dir = Path.GetDirectoryName(GoalsFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                var json = System.Text.Json.JsonSerializer.Serialize(GamingGoals.ToList());
                File.WriteAllText(GoalsFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Goals save error: {ex.Message}");
            }
        }

        public void ToggleGoalComplete(GamingGoal goal)
        {
            goal.IsCompleted = !goal.IsCompleted;
            goal.CompletedDate = goal.IsCompleted ? DateTime.Now : null;
            SaveGamingGoals();
            OnPropertyChanged(nameof(GamingGoals));
        }

        #endregion

        #region Countdown Widget Methods

        private static readonly string CountdownFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "OMNIA", "countdowns.json");

        private void LoadCountdownEvents()
        {
            try
            {
                CountdownEvents.Clear();
                if (File.Exists(CountdownFilePath))
                {
                    var json = File.ReadAllText(CountdownFilePath);
                    var events = System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.List<CountdownEvent>>(json);
                    if (events != null)
                    {
                        foreach (var evt in events.OrderBy(e => e.TargetDate))
                            CountdownEvents.Add(evt);
                    }
                }

                // Add sample events if empty
                if (CountdownEvents.Count == 0)
                {
                    CountdownEvents.Add(new CountdownEvent
                    {
                        Title = "GTA VI",
                        TargetDate = new DateTime(2025, 10, 1),
                        AccentColor = "#FF6B35"
                    });
                    CountdownEvents.Add(new CountdownEvent
                    {
                        Title = "Next Gaming Session",
                        TargetDate = DateTime.Today.AddDays(1).AddHours(19),
                        AccentColor = "#8B5CF6"
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Countdown load error: {ex.Message}");
            }
        }

        public void SaveCountdownEvents()
        {
            try
            {
                var dir = Path.GetDirectoryName(CountdownFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                var json = System.Text.Json.JsonSerializer.Serialize(CountdownEvents.ToList());
                File.WriteAllText(CountdownFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Countdown save error: {ex.Message}");
            }
        }

        private void RefreshCountdownDisplays()
        {
            // Trigger property changed for all countdown events to update displays
            foreach (var evt in CountdownEvents)
            {
                // Force UI refresh by notifying collection changed
            }
            OnPropertyChanged(nameof(CountdownEvents));
        }

        #endregion
    }
}
