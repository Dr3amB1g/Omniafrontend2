using System;
using System.Collections.Generic;
using System.Linq;
using OMNIA.Models;

namespace OMNIA.Services
{
    public class GameLibraryService
    {
        private readonly SteamLibraryService _steamService;
        private readonly EpicGamesService _epicService;
        private readonly XboxLibraryService _xboxService;
        private readonly GOGLibraryService _gogService;
        private readonly OriginLibraryService _originService;
        private readonly UbisoftLibraryService _ubisoftService;
        private readonly BattleNetLibraryService _battleNetService;
        private readonly RockstarLibraryService _rockstarService;
        private readonly RiotLibraryService _riotService;

        public GameLibraryService()
        {
            _steamService = new SteamLibraryService();
            _epicService = new EpicGamesService();
            _xboxService = new XboxLibraryService();
            _gogService = new GOGLibraryService();
            _originService = new OriginLibraryService();
            _ubisoftService = new UbisoftLibraryService();
            _battleNetService = new BattleNetLibraryService();
            _rockstarService = new RockstarLibraryService();
            _riotService = new RiotLibraryService();
        }

        public List<GameInfo> GetAllGames()
        {
            var allGames = new List<GameInfo>();

            // Get Steam games
            TryAddGames(allGames, () => _steamService.IsSteamInstalled() ? _steamService.GetInstalledGames() : null, "Steam");

            // Get Epic games
            TryAddGames(allGames, () => _epicService.IsEpicInstalled() ? _epicService.GetInstalledGames() : null, "Epic");

            // Get Xbox/Microsoft Store games
            TryAddGames(allGames, () => _xboxService.IsXboxInstalled() ? _xboxService.GetInstalledGames() : null, "Xbox");

            // Get GOG games
            TryAddGames(allGames, () => _gogService.IsGOGInstalled() ? _gogService.GetInstalledGames() : null, "GOG");

            // Get Origin/EA App games
            TryAddGames(allGames, () => _originService.IsOriginInstalled() ? _originService.GetInstalledGames() : null, "Origin");

            // Get Ubisoft Connect games
            TryAddGames(allGames, () => _ubisoftService.IsUbisoftInstalled() ? _ubisoftService.GetInstalledGames() : null, "Ubisoft");

            // Get Battle.net games
            TryAddGames(allGames, () => _battleNetService.IsBattleNetInstalled() ? _battleNetService.GetInstalledGames() : null, "BattleNet");

            // Get Rockstar games
            TryAddGames(allGames, () => _rockstarService.IsRockstarInstalled() ? _rockstarService.GetInstalledGames() : null, "Rockstar");

            // Get Riot games
            TryAddGames(allGames, () => _riotService.IsRiotInstalled() ? _riotService.GetInstalledGames() : null, "Riot");

            // Sort by name
            return allGames.OrderBy(g => g.Name).ToList();
        }

        /// <summary>
        /// Safely adds games from a service, handling null returns and exceptions
        /// </summary>
        private void TryAddGames(List<GameInfo> allGames, Func<List<GameInfo>?> getGames, string serviceName)
        {
            try
            {
                var games = getGames();
                if (games != null && games.Count > 0)
                {
                    allGames.AddRange(games);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading {serviceName} games: {ex.Message}");
            }
        }

        public Dictionary<GameLauncher, int> GetGameCountByLauncher()
        {
            var counts = new Dictionary<GameLauncher, int>();
            var games = GetAllGames();

            foreach (var game in games)
            {
                if (counts.ContainsKey(game.Launcher))
                    counts[game.Launcher]++;
                else
                    counts[game.Launcher] = 1;
            }

            return counts;
        }

        public long GetTotalSizeBytes()
        {
            return GetAllGames().Sum(g => g.SizeBytes);
        }
    }
}
