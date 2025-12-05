using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OMNIA.Models;

namespace OMNIA.Services
{
    /// <summary>
    /// Session data for a single play session
    /// </summary>
    public class GameSession
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public int DurationMinutes { get; set; }
    }

    /// <summary>
    /// Complete play data for a game
    /// </summary>
    public class GamePlayData
    {
        public string GameId { get; set; } = string.Empty;
        public string GameName { get; set; } = string.Empty;
        public DateTime LastPlayed { get; set; }
        public int TotalPlaytimeMinutes { get; set; }
        public int SessionCount { get; set; }
        public List<GameSession> RecentSessions { get; set; } = new();
    }

    /// <summary>
    /// Tracks games launched through OMNIA with actual playtime data
    /// </summary>
    public class GamePlayHistoryService
    {
        private readonly string _historyFilePath;
        private readonly string _playtimeFilePath;
        private Dictionary<string, DateTime> _playHistory = new();
        private Dictionary<string, GamePlayData> _playtimeData = new();

        public GamePlayHistoryService()
        {
            var appDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "OMNIA"
            );
            Directory.CreateDirectory(appDataPath);
            _historyFilePath = Path.Combine(appDataPath, "play_history.json");
            _playtimeFilePath = Path.Combine(appDataPath, "playtime_data.json");

            LoadHistory();
            LoadPlaytimeData();
        }

        private void LoadHistory()
        {
            try
            {
                if (File.Exists(_historyFilePath))
                {
                    var json = File.ReadAllText(_historyFilePath);
                    _playHistory = JsonSerializer.Deserialize<Dictionary<string, DateTime>>(json)
                                  ?? new Dictionary<string, DateTime>();
                }
                else
                {
                    _playHistory = new Dictionary<string, DateTime>();
                }
            }
            catch
            {
                _playHistory = new Dictionary<string, DateTime>();
            }
        }

        private void SaveHistory()
        {
            try
            {
                var json = JsonSerializer.Serialize(_playHistory, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_historyFilePath, json);
            }
            catch { }
        }

        private void LoadPlaytimeData()
        {
            try
            {
                if (File.Exists(_playtimeFilePath))
                {
                    var json = File.ReadAllText(_playtimeFilePath);
                    _playtimeData = JsonSerializer.Deserialize<Dictionary<string, GamePlayData>>(json)
                                   ?? new Dictionary<string, GamePlayData>();
                }
                else
                {
                    _playtimeData = new Dictionary<string, GamePlayData>();
                }
            }
            catch
            {
                _playtimeData = new Dictionary<string, GamePlayData>();
            }
        }

        private void SavePlaytimeData()
        {
            try
            {
                var json = JsonSerializer.Serialize(_playtimeData, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_playtimeFilePath, json);
            }
            catch { }
        }

        /// <summary>
        /// Record that a game was launched (legacy - updates last played time)
        /// </summary>
        public void RecordGameLaunch(string gameId, string gameName)
        {
            _playHistory[gameId] = DateTime.Now;
            SaveHistory();
        }

        /// <summary>
        /// Record a complete game session with duration
        /// </summary>
        public void RecordGameSession(string gameId, string gameName, DateTime startTime, DateTime endTime)
        {
            var durationMinutes = (int)(endTime - startTime).TotalMinutes;
            if (durationMinutes < 1) durationMinutes = 1; // Minimum 1 minute

            // Update legacy history
            _playHistory[gameId] = endTime;
            SaveHistory();

            // Update playtime data
            if (!_playtimeData.TryGetValue(gameId, out var playData))
            {
                playData = new GamePlayData { GameId = gameId, GameName = gameName };
                _playtimeData[gameId] = playData;
            }

            playData.LastPlayed = endTime;
            playData.TotalPlaytimeMinutes += durationMinutes;
            playData.SessionCount++;

            // Store last 10 sessions
            playData.RecentSessions.Insert(0, new GameSession
            {
                StartTime = startTime,
                EndTime = endTime,
                DurationMinutes = durationMinutes
            });
            if (playData.RecentSessions.Count > 10)
                playData.RecentSessions.RemoveAt(playData.RecentSessions.Count - 1);

            SavePlaytimeData();
        }

        /// <summary>
        /// Get total playtime across all games in hours
        /// </summary>
        public double GetTotalPlaytimeHours()
        {
            return _playtimeData.Values.Sum(p => p.TotalPlaytimeMinutes) / 60.0;
        }

        /// <summary>
        /// Get playtime for a specific game in hours
        /// </summary>
        public double GetGamePlaytimeHours(string gameId)
        {
            return _playtimeData.TryGetValue(gameId, out var data) ? data.TotalPlaytimeMinutes / 60.0 : 0;
        }

        /// <summary>
        /// Get total session count in the last N days
        /// </summary>
        public int GetSessionCountInLastDays(int days)
        {
            var cutoff = DateTime.Now.AddDays(-days);
            return _playtimeData.Values
                .SelectMany(p => p.RecentSessions)
                .Count(s => s.EndTime >= cutoff);
        }

        /// <summary>
        /// Get playtime data for a game
        /// </summary>
        public GamePlayData? GetPlayData(string gameId)
        {
            return _playtimeData.TryGetValue(gameId, out var data) ? data : null;
        }

        /// <summary>
        /// Get the last played time for a game
        /// </summary>
        public DateTime? GetLastPlayed(string gameId)
        {
            if (_playHistory.TryGetValue(gameId, out DateTime lastPlayed))
                return lastPlayed;
            return null;
        }

        /// <summary>
        /// Get the most recently played games
        /// </summary>
        public List<string> GetRecentlyPlayedGameIds(int count = 3)
        {
            return _playHistory
                .OrderByDescending(kvp => kvp.Value)
                .Take(count)
                .Select(kvp => kvp.Key)
                .ToList();
        }

        /// <summary>
        /// Get all games that have been played, ordered by most recent first
        /// </summary>
        public Dictionary<string, DateTime> GetAllPlayedGames()
        {
            return _playHistory
                .OrderByDescending(kvp => kvp.Value)
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }

        /// <summary>
        /// Clear all play history
        /// </summary>
        public void ClearHistory()
        {
            _playHistory.Clear();
            _playtimeData.Clear();
            SaveHistory();
            SavePlaytimeData();
        }

        /// <summary>
        /// Generate a unique key for a game
        /// </summary>
        public static string GetGameKey(GameInfo game)
        {
            if (!string.IsNullOrEmpty(game.AppId))
                return $"{game.Launcher}:{game.AppId}";
            return $"{game.Launcher}:{game.Name}";
        }
    }
}
