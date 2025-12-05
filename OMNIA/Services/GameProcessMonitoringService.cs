using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Threading;
using OMNIA.Models;

namespace OMNIA.Services
{
    /// <summary>
    /// Monitors game processes to track which games are currently running
    /// </summary>
    public class GameProcessMonitoringService : IDisposable
    {
        private static GameProcessMonitoringService? _instance;
        private static readonly object _lock = new object();

        public static GameProcessMonitoringService Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new GameProcessMonitoringService();
                        }
                    }
                }
                return _instance;
            }
        }

        private readonly Dictionary<string, MonitoredGame> _monitoredGames = new Dictionary<string, MonitoredGame>();
        private readonly DispatcherTimer _monitorTimer;
        private readonly GamePlayHistoryService _playHistoryService;

        // Event that fires when a game's running status changes
        public event EventHandler<GameStatusChangedEventArgs>? GameStatusChanged;

        private GameProcessMonitoringService()
        {
            _playHistoryService = new GamePlayHistoryService();

            // Check for running processes every 2 seconds
            _monitorTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2)
            };
            _monitorTimer.Tick += MonitorTimer_Tick;
            _monitorTimer.Start();
        }

        /// <summary>
        /// Start monitoring a game that was just launched
        /// </summary>
        public void StartMonitoring(GameInfo game)
        {
            var gameKey = GamePlayHistoryService.GetGameKey(game);

            lock (_lock)
            {
                if (!_monitoredGames.ContainsKey(gameKey))
                {
                    _monitoredGames[gameKey] = new MonitoredGame
                    {
                        Game = game,
                        GameKey = gameKey,
                        LaunchTime = DateTime.Now,
                        IsRunning = true
                    };

                    // Try to find the process
                    TryFindProcess(gameKey);

                    // Mark as currently playing
                    game.IsCurrentlyPlaying = true;
                    OnGameStatusChanged(gameKey, true);
                }
            }
        }

        private void TryFindProcess(string gameKey)
        {
            if (!_monitoredGames.TryGetValue(gameKey, out var monitoredGame))
                return;

            var game = monitoredGame.Game;

            try
            {
                // Try to find process by executable name
                if (!string.IsNullOrEmpty(game.ExePath) && File.Exists(game.ExePath))
                {
                    var exeName = Path.GetFileNameWithoutExtension(game.ExePath);
                    var processes = Process.GetProcessesByName(exeName);
                    if (processes.Length > 0)
                    {
                        monitoredGame.ProcessId = processes[0].Id;
                        monitoredGame.ProcessName = exeName;
                        return;
                    }
                }

                // Fallback: try to match by game name
                var gameNameProcess = Process.GetProcesses()
                    .FirstOrDefault(p =>
                    {
                        try
                        {
                            return p.ProcessName.Contains(game.Name, StringComparison.OrdinalIgnoreCase) ||
                                   game.Name.Contains(p.ProcessName, StringComparison.OrdinalIgnoreCase);
                        }
                        catch
                        {
                            return false;
                        }
                    });

                if (gameNameProcess != null)
                {
                    monitoredGame.ProcessId = gameNameProcess.Id;
                    monitoredGame.ProcessName = gameNameProcess.ProcessName;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error finding process for {game.Name}: {ex.Message}");
            }
        }

        private void MonitorTimer_Tick(object? sender, EventArgs e)
        {
            lock (_lock)
            {
                var gamesToCheck = _monitoredGames.Values.ToList();

                foreach (var monitoredGame in gamesToCheck)
                {
                    bool isStillRunning = false;

                    // If we have a process ID, check if it's still running
                    if (monitoredGame.ProcessId.HasValue)
                    {
                        try
                        {
                            var process = Process.GetProcessById(monitoredGame.ProcessId.Value);
                            isStillRunning = !process.HasExited;
                        }
                        catch
                        {
                            isStillRunning = false;
                        }
                    }
                    else
                    {
                        // We don't have a process ID yet, try to find it
                        TryFindProcess(monitoredGame.GameKey);

                        // Assume it's still running for a grace period (30 seconds)
                        var gracePeriod = TimeSpan.FromSeconds(30);
                        isStillRunning = (DateTime.Now - monitoredGame.LaunchTime) < gracePeriod;
                    }

                    // If status changed from running to not running
                    if (monitoredGame.IsRunning && !isStillRunning)
                    {
                        monitoredGame.IsRunning = false;
                        monitoredGame.Game.IsCurrentlyPlaying = false;

                        var endTime = DateTime.Now;

                        // Record full session with duration
                        _playHistoryService.RecordGameSession(
                            monitoredGame.GameKey,
                            monitoredGame.Game.Name,
                            monitoredGame.LaunchTime,
                            endTime);

                        monitoredGame.Game.LastPlayed = endTime;

                        // Notify listeners
                        OnGameStatusChanged(monitoredGame.GameKey, false);

                        // Remove from monitoring after it stops
                        _monitoredGames.Remove(monitoredGame.GameKey);
                    }
                }
            }
        }

        private void OnGameStatusChanged(string gameKey, bool isRunning)
        {
            GameStatusChanged?.Invoke(this, new GameStatusChangedEventArgs
            {
                GameKey = gameKey,
                IsRunning = isRunning
            });
        }

        public void Dispose()
        {
            _monitorTimer?.Stop();
        }

        private class MonitoredGame
        {
            public GameInfo Game { get; set; } = null!;
            public string GameKey { get; set; } = string.Empty;
            public int? ProcessId { get; set; }
            public string? ProcessName { get; set; }
            public DateTime LaunchTime { get; set; }
            public bool IsRunning { get; set; }
        }
    }

    public class GameStatusChangedEventArgs : EventArgs
    {
        public string GameKey { get; set; } = string.Empty;
        public bool IsRunning { get; set; }
    }
}
