using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using OMNIA.Models;
using OMNIA.Services;
using OMNIA.Utils;

namespace OMNIA.ViewModels
{
    /// <summary>
    /// Simplified Performance ViewModel - One-click optimization experience
    /// </summary>
    public class PerformanceViewModel : INotifyPropertyChanged, IDisposable
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        private readonly GamingPerformanceService _performanceService;
        private readonly GameOptimizationService _optimizationService;
        private readonly GameLibraryService _libraryService;
        private readonly SupabaseService _supabaseService;
        private readonly Dispatcher _dispatcher;
        private readonly Timer _monitoringTimer;
        private bool _isMonitoring;
        private bool _isDisposed;

        #region Properties - Hardware Profile

        private HardwareProfile? _hardwareProfile;
        public HardwareProfile? HardwareProfile
        {
            get => _hardwareProfile;
            set { _hardwareProfile = value; OnPropertyChanged(); }
        }

        #endregion

        #region Properties - Real-time Performance

        private SystemPerformanceInfo _currentPerformance = new();
        public SystemPerformanceInfo CurrentPerformance
        {
            get => _currentPerformance;
            set { _currentPerformance = value; OnPropertyChanged(); }
        }

        #endregion

        #region Properties - Games

        private ObservableCollection<GameOptimizationInfo> _gamesForOptimization = new();
        public ObservableCollection<GameOptimizationInfo> GamesForOptimization
        {
            get => _gamesForOptimization;
            set
            {
                _gamesForOptimization = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasGames));
                OnPropertyChanged(nameof(HasNoGames));
                OnPropertyChanged(nameof(GamesCountText));
                OnPropertyChanged(nameof(OptimizedGamesText));
            }
        }

        public bool HasGames => GamesForOptimization.Any();
        public bool HasNoGames => !HasGames;

        public string GamesCountText => GamesForOptimization.Count == 1
            ? "1 game detected"
            : $"{GamesForOptimization.Count} games detected";

        public string OptimizedGamesText
        {
            get
            {
                var optimized = GamesForOptimization.Count(g => g.IsOptimized);
                return $"{optimized} of {GamesForOptimization.Count} optimized";
            }
        }

        #endregion

        #region Properties - Optimization State

        private bool _isOptimizing;
        public bool IsOptimizing
        {
            get => _isOptimizing;
            set { _isOptimizing = value; OnPropertyChanged(); }
        }

        private string _optimizationProgress = string.Empty;
        public string OptimizationProgress
        {
            get => _optimizationProgress;
            set { _optimizationProgress = value; OnPropertyChanged(); }
        }

        private int _optimizationProgressPercent;
        public int OptimizationProgressPercent
        {
            get => _optimizationProgressPercent;
            set { _optimizationProgressPercent = value; OnPropertyChanged(); }
        }

        #endregion

        #region Properties - Preset Selection

        private string _selectedPreset = "Balanced";
        public string SelectedPreset
        {
            get => _selectedPreset;
            set
            {
                _selectedPreset = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsQualityPreset));
                OnPropertyChanged(nameof(IsBalancedPreset));
                OnPropertyChanged(nameof(IsPerformancePreset));
                OnPropertyChanged(nameof(SelectedPresetDescription));
                OnPropertyChanged(nameof(SelectedPresetColor));
                OnPropertyChanged(nameof(SelectedPresetEmoji));
            }
        }

        public bool IsQualityPreset => SelectedPreset == "Quality";
        public bool IsBalancedPreset => SelectedPreset == "Balanced";
        public bool IsPerformancePreset => SelectedPreset == "Performance";

        public string SelectedPresetDescription => SelectedPreset switch
        {
            "Quality" => "Best visuals, ray tracing enabled. May reduce FPS on demanding games.",
            "Balanced" => "Good mix of visuals and performance. Recommended for most users.",
            "Performance" => "Maximum FPS, competitive advantage. Lower visual quality.",
            _ => "Select a preset"
        };

        public string SelectedPresetColor => SelectedPreset switch
        {
            "Quality" => "#8B5CF6",
            "Balanced" => "#22C55E",
            "Performance" => "#F59E0B",
            _ => "#22C55E"
        };

        public string SelectedPresetEmoji => SelectedPreset switch
        {
            "Quality" => "🎨",
            "Balanced" => "⚖️",
            "Performance" => "⚡",
            _ => "⚡"
        };

        private void SelectPreset(string preset)
        {
            SelectedPreset = preset;
        }

        private OptimizationProfile GetSelectedOptimizationProfile() => SelectedPreset switch
        {
            "Quality" => OptimizationProfile.Quality,
            "Balanced" => OptimizationProfile.Recommended,
            "Performance" => OptimizationProfile.Performance,
            _ => OptimizationProfile.Recommended
        };

        #endregion

        #region Commands

        public ICommand OptimizeAllGamesCommand { get; }
        public ICommand OptimizeGameCommand { get; }
        public ICommand ToggleExpandCommand { get; }
        public ICommand RefreshGamesCommand { get; }
        public ICommand ToggleGameModeCommand { get; }
        public ICommand TogglePowerPlanCommand { get; }
        public ICommand QuickBoostCommand { get; }
        public ICommand SelectPresetCommand { get; }
        public ICommand SelectGamePreviewPresetCommand { get; }

        #endregion

        public PerformanceViewModel()
        {
            _performanceService = new GamingPerformanceService();
            _optimizationService = new GameOptimizationService();
            _libraryService = new GameLibraryService();
            _supabaseService = App.SupabaseService;
            _dispatcher = Application.Current.Dispatcher;

            // Initialize commands
            OptimizeAllGamesCommand = new RelayCommand(async _ => await OptimizeAllGames(), _ => !IsOptimizing && HasGames);
            OptimizeGameCommand = new RelayCommand(async param => await OptimizeSingleGame(param as GameOptimizationInfo), param => param is GameOptimizationInfo && !IsOptimizing);
            ToggleExpandCommand = new RelayCommand(param => ToggleGameExpand(param as GameOptimizationInfo));
            RefreshGamesCommand = new RelayCommand(async _ => await LoadGamesForOptimization());
            ToggleGameModeCommand = new RelayCommand(_ => ToggleGameMode());
            TogglePowerPlanCommand = new RelayCommand(_ => TogglePowerPlan());
            QuickBoostCommand = new RelayCommand(async _ => await RunQuickBoost());
            SelectPresetCommand = new RelayCommand(param => SelectPreset(param?.ToString() ?? "Balanced"));
            SelectGamePreviewPresetCommand = new RelayCommand(param => SelectGamePreviewPreset(param));

            // Start monitoring timer (every second)
            _monitoringTimer = new Timer(MonitoringCallback, null, Timeout.Infinite, Timeout.Infinite);

            // Initialize on load
            Task.Run(async () =>
            {
                await Task.Delay(300);
                await Initialize();
            });
        }

        private async Task Initialize()
        {
            await AnalyzeHardware();
            await LoadGamesForOptimization();
            StartMonitoring();
        }

        #region Hardware Analysis

        private async Task AnalyzeHardware()
        {
            try
            {
                HardwareProfile = await _optimizationService.AnalyzeHardwareAsync(true);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Hardware analysis failed: {ex.Message}");
            }
        }

        #endregion

        #region Real-time Monitoring

        private void StartMonitoring()
        {
            if (_isMonitoring) return;
            _isMonitoring = true;
            _monitoringTimer.Change(0, 1000);
        }

        private void StopMonitoring()
        {
            _isMonitoring = false;
            _monitoringTimer.Change(Timeout.Infinite, Timeout.Infinite);
        }

        /// <summary>
        /// Pauses performance monitoring when the view is not active (tab lifecycle management)
        /// </summary>
        public void PauseMonitoring()
        {
            StopMonitoring();
            System.Diagnostics.Debug.WriteLine("PerformanceViewModel: Monitoring paused");
        }

        /// <summary>
        /// Resumes performance monitoring when the view becomes active
        /// </summary>
        public void ResumeMonitoring()
        {
            StartMonitoring();
            System.Diagnostics.Debug.WriteLine("PerformanceViewModel: Monitoring resumed");
        }

        /// <summary>
        /// Gets whether monitoring is currently active
        /// </summary>
        public bool IsMonitoringActive => _isMonitoring;

        private void MonitoringCallback(object? state)
        {
            if (!_isMonitoring || _isDisposed) return;

            try
            {
                var performance = _performanceService.GetCurrentPerformance();
                _dispatcher.Invoke(() => CurrentPerformance = performance);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Monitoring error: {ex.Message}");
            }
        }

        #endregion

        #region Game Loading

        private async Task LoadGamesForOptimization()
        {
            try
            {
                var games = _libraryService.GetAllGames();
                var hardware = HardwareProfile ?? await _optimizationService.AnalyzeHardwareAsync();

                var optimizations = new List<GameOptimizationInfo>();

                // Fetch user's previously applied optimizations
                var userOptimizations = new List<UserGameOptimization>();
                try
                {
                    userOptimizations = await _supabaseService.GetUserGameOptimizationsAsync();
                }
                catch { }

                foreach (var game in games.Where(g => !string.IsNullOrEmpty(g.InstallPath)))
                {
                    var opt = _optimizationService.GenerateOptimalSettings(game, hardware);
                    await EnrichWithBackendProfile(opt, game, userOptimizations);

                    // Load cover image from game's CoverImagePath
                    opt.CoverImagePath = game.CoverImagePath ?? string.Empty;
                    if (!string.IsNullOrEmpty(game.CoverImagePath) && File.Exists(game.CoverImagePath))
                    {
                        try
                        {
                            var bitmap = new BitmapImage();
                            bitmap.BeginInit();
                            bitmap.CacheOption = BitmapCacheOption.OnLoad;
                            bitmap.UriSource = new Uri(game.CoverImagePath, UriKind.Absolute);
                            bitmap.DecodePixelWidth = 200;
                            bitmap.EndInit();
                            bitmap.Freeze();
                            opt.CoverImage = bitmap;
                        }
                        catch (Exception imgEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"Failed to load image for {game.Name}: {imgEx.Message}");
                        }
                    }

                    optimizations.Add(opt);
                }

                _dispatcher.Invoke(() =>
                {
                    GamesForOptimization = new ObservableCollection<GameOptimizationInfo>(
                        optimizations.OrderBy(g => g.GameName));
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load games: {ex.Message}");
            }
        }

        private async Task EnrichWithBackendProfile(GameOptimizationInfo opt, GameInfo game, List<UserGameOptimization> userOptimizations)
        {
            try
            {
                GameOptimizationProfile? backendProfile = null;

                if (int.TryParse(game.AppId, out var steamAppId))
                {
                    backendProfile = await _supabaseService.GetGameOptimizationProfileAsync(steamAppId);
                }

                if (backendProfile == null && !string.IsNullOrEmpty(game.Name))
                {
                    backendProfile = await _supabaseService.GetGameOptimizationProfileByNameAsync(game.Name);
                }

                if (backendProfile != null)
                {
                    opt.HasVerifiedProfile = true;
                    opt.BackendProfileId = backendProfile.Id;

                    if (!string.IsNullOrEmpty(backendProfile.ConfigFilePath))
                    {
                        opt.ConfigFilePath = Environment.ExpandEnvironmentVariables(backendProfile.ConfigFilePath);
                        opt.ConfigFileType = backendProfile.ConfigFormat ?? "ini";
                        opt.HasKnownConfig = true;
                    }

                    if (!string.IsNullOrEmpty(backendProfile.LaunchOptions))
                    {
                        opt.RecommendedLaunchOptions = backendProfile.LaunchOptions;
                    }

                    if (backendProfile.TargetFpsUltra > 0)
                        opt.EstimatedFpsRecommended = backendProfile.TargetFpsUltra;
                }

                var userOpt = userOptimizations.FirstOrDefault(u => u.ProfileId == opt.BackendProfileId);
                if (userOpt != null && userOpt.IsActive)
                {
                    opt.IsOptimized = true;
                    opt.LastOptimized = userOpt.AppliedAt;
                }
            }
            catch { }
        }

        #endregion

        #region One-Click Optimization

        private async Task OptimizeAllGames()
        {
            if (!GamesForOptimization.Any()) return;

            IsOptimizing = true;
            int total = GamesForOptimization.Count;
            int current = 0;
            int optimized = 0;

            try
            {
                // First, enable system optimizations
                var presetName = SelectedPreset.ToLower();
                OptimizationProgress = $"Applying {SelectedPreset} preset...";
                OptimizationProgressPercent = 5;

                _performanceService.SetGameMode(true);
                _performanceService.SetHighPerformancePlan();

                // Optimize each game
                foreach (var game in GamesForOptimization)
                {
                    current++;
                    OptimizationProgress = $"Optimizing {game.GameName}...";
                    OptimizationProgressPercent = 10 + (int)((current / (double)total) * 85);

                    try
                    {
                        var selectedProfile = GetSelectedOptimizationProfile();
                        var result = await _optimizationService.ApplyOptimizationAsync(game, selectedProfile);

                        if (result.Success || result.Changes.Any())
                        {
                            game.IsOptimized = true;
                            game.LastOptimized = DateTime.Now;
                            optimized++;

                            // Record to backend
                            if (!string.IsNullOrEmpty(game.BackendProfileId))
                            {
                                try
                                {
                                    await _supabaseService.RecordGameOptimizationAsync(
                                        game.BackendProfileId, presetName, null);
                                }
                                catch { }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to optimize {game.GameName}: {ex.Message}");
                    }

                    // Small delay for UI feedback
                    await Task.Delay(100);
                }

                OptimizationProgress = "Complete!";
                OptimizationProgressPercent = 100;

                // Update UI
                _dispatcher.Invoke(() => OnPropertyChanged(nameof(OptimizedGamesText)));

                // Show completion message
                await Task.Delay(500);

                _dispatcher.Invoke(() =>
                {
                    var message = optimized == total
                        ? $"All {optimized} games optimized with {SelectedPreset} preset!"
                        : $"{optimized} of {total} games optimized ({SelectedPreset} preset). Some games may need manual configuration.";

                    MessageBox.Show(message, "Optimization Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                });
            }
            finally
            {
                IsOptimizing = false;
                OptimizationProgress = string.Empty;
                OptimizationProgressPercent = 0;
            }
        }

        private async Task OptimizeSingleGame(GameOptimizationInfo? game)
        {
            if (game == null) return;

            game.IsOptimizing = true;

            try
            {
                var selectedProfile = GetSelectedOptimizationProfile();
                var result = await _optimizationService.ApplyOptimizationAsync(game, selectedProfile);

                if (result.Success || result.Changes.Any())
                {
                    game.IsOptimized = true;
                    game.LastOptimized = DateTime.Now;
                    game.CurrentProfile = selectedProfile;

                    // Record to backend
                    if (!string.IsNullOrEmpty(game.BackendProfileId))
                    {
                        try
                        {
                            await _supabaseService.RecordGameOptimizationAsync(
                                game.BackendProfileId, SelectedPreset.ToLower(), null);
                        }
                        catch { }
                    }

                    _dispatcher.Invoke(() =>
                    {
                        OnPropertyChanged(nameof(OptimizedGamesText));
                        MessageBox.Show($"{game.GameName} optimized with {SelectedPreset} preset!",
                            "Optimization Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                    });
                }
                else
                {
                    _dispatcher.Invoke(() =>
                    {
                        MessageBox.Show($"Could not optimize {game.GameName}. Config file may not be accessible.",
                            "Optimization Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error optimizing {game.GameName}: {ex.Message}");
            }
            finally
            {
                game.IsOptimizing = false;
            }
        }

        private void ToggleGameExpand(GameOptimizationInfo? game)
        {
            if (game == null) return;

            // Collapse all other games when expanding one
            if (!game.IsExpanded)
            {
                foreach (var g in GamesForOptimization)
                {
                    if (g != game) g.IsExpanded = false;
                }
            }

            game.IsExpanded = !game.IsExpanded;
        }

        private void SelectGamePreviewPreset(object? param)
        {
            if (param is object[] args && args.Length == 2)
            {
                var game = args[0] as GameOptimizationInfo;
                var preset = args[1]?.ToString();
                if (game != null && !string.IsNullOrEmpty(preset))
                {
                    game.SelectedPreviewPreset = preset;
                }
            }
        }

        #endregion

        #region Quick Actions

        private void ToggleGameMode()
        {
            var newState = !CurrentPerformance.IsGameModeEnabled;
            _performanceService.SetGameMode(newState);

            // Force refresh
            var performance = _performanceService.GetCurrentPerformance();
            _dispatcher.Invoke(() => CurrentPerformance = performance);
        }

        private void TogglePowerPlan()
        {
            if (CurrentPerformance.IsHighPerformance)
            {
                // Switch to balanced
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "powercfg",
                        Arguments = "/setactive 381b4222-f694-41f0-9685-ff5bb260df2e",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    })?.WaitForExit();
                }
                catch { }
            }
            else
            {
                _performanceService.SetHighPerformancePlan();
            }

            // Force refresh
            var performance = _performanceService.GetCurrentPerformance();
            _dispatcher.Invoke(() => CurrentPerformance = performance);
        }

        private async Task RunQuickBoost()
        {
            try
            {
                var result = await _performanceService.RunQuickOptimization();

                _dispatcher.Invoke(() =>
                {
                    MessageBox.Show(
                        $"Quick Boost Complete!\n\n" +
                        $"• {result.OptimizationsApplied} optimizations applied\n" +
                        $"• {result.ProcessesClosed} background apps closed\n" +
                        $"• {result.MemoryFreedFormatted} freed\n" +
                        $"• Est. +{result.EstimatedPerformanceGain}% performance",
                        "Quick Boost",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                });
            }
            catch (Exception ex)
            {
                _dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Quick Boost failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                });
            }
        }

        #endregion

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            StopMonitoring();
            _monitoringTimer.Dispose();
            _performanceService.Dispose();
        }
    }
}
