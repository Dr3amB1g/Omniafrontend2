using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using OMNIA.Models;

namespace OMNIA.Services
{
    /// <summary>
    /// Service for managing game categories, tags, and update tracking
    /// </summary>
    public class GameCategoryService
    {
        private static readonly string DataFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "OMNIA", "game_categories.json");

        private GameCategoryData _data = new GameCategoryData();
        private static GameCategoryService? _instance;
        public static GameCategoryService Instance => _instance ??= new GameCategoryService();

        // Default categories with gaming-themed icons and brand colors
        private static readonly List<GameCategory> DefaultCategories = new List<GameCategory>
        {
            new GameCategory { Name = "Currently Playing", Icon = "🎮", Color = "#FF6B35" },
            new GameCategory { Name = "Backlog", Icon = "📚", Color = "#8B5CF6" },
            new GameCategory { Name = "Completed", Icon = "✅", Color = "#10B981" },
            new GameCategory { Name = "Multiplayer", Icon = "👥", Color = "#3B82F6" },
            new GameCategory { Name = "Singleplayer", Icon = "🎯", Color = "#EC4899" }
        };

        public GameCategoryService()
        {
            Load();
        }

        #region Category CRUD

        public List<GameCategory> GetAllCategories() => _data.Categories.ToList();

        public GameCategory? GetCategory(string id)
            => _data.Categories.FirstOrDefault(c => c.Id == id);

        public void AddCategory(GameCategory category)
        {
            if (string.IsNullOrWhiteSpace(category.Id))
                category.Id = Guid.NewGuid().ToString();

            _data.Categories.Add(category);
            Save();
        }

        public void UpdateCategory(GameCategory category)
        {
            var existing = _data.Categories.FirstOrDefault(c => c.Id == category.Id);
            if (existing != null)
            {
                existing.Name = category.Name;
                existing.Icon = category.Icon;
                existing.Color = category.Color;
                Save();
            }
        }

        public void DeleteCategory(string categoryId)
        {
            _data.Categories.RemoveAll(c => c.Id == categoryId);
            // Also remove from all mappings
            foreach (var mapping in _data.Mappings)
            {
                mapping.CategoryIds.Remove(categoryId);
            }
            Save();
        }

        #endregion

        #region Game-Category Mapping

        public static string GetGameKey(GameInfo game)
            => $"{game.Launcher}:{(string.IsNullOrEmpty(game.AppId) ? game.Name : game.AppId)}";

        public List<GameCategory> GetCategoriesForGame(GameInfo game)
        {
            var key = GetGameKey(game);
            var mapping = _data.Mappings.FirstOrDefault(m => m.GameKey == key);
            if (mapping == null) return new List<GameCategory>();

            return _data.Categories
                .Where(c => mapping.CategoryIds.Contains(c.Id))
                .ToList();
        }

        public void SetCategoriesForGame(GameInfo game, List<string> categoryIds)
        {
            var key = GetGameKey(game);
            var mapping = _data.Mappings.FirstOrDefault(m => m.GameKey == key);

            if (mapping == null)
            {
                mapping = new GameCategoryMapping { GameKey = key };
                _data.Mappings.Add(mapping);
            }

            mapping.CategoryIds = categoryIds;
            Save();
        }

        public void AddCategoryToGame(GameInfo game, string categoryId)
        {
            var key = GetGameKey(game);
            var mapping = _data.Mappings.FirstOrDefault(m => m.GameKey == key);

            if (mapping == null)
            {
                mapping = new GameCategoryMapping { GameKey = key };
                _data.Mappings.Add(mapping);
            }

            if (!mapping.CategoryIds.Contains(categoryId))
            {
                mapping.CategoryIds.Add(categoryId);
                Save();
            }
        }

        public void RemoveCategoryFromGame(GameInfo game, string categoryId)
        {
            var key = GetGameKey(game);
            var mapping = _data.Mappings.FirstOrDefault(m => m.GameKey == key);

            if (mapping != null && mapping.CategoryIds.Remove(categoryId))
            {
                Save();
            }
        }

        public List<GameInfo> GetGamesInCategory(string categoryId, List<GameInfo> allGames)
        {
            var gameKeys = _data.Mappings
                .Where(m => m.CategoryIds.Contains(categoryId))
                .Select(m => m.GameKey)
                .ToHashSet();

            return allGames.Where(g => gameKeys.Contains(GetGameKey(g))).ToList();
        }

        public bool IsGameInCategory(GameInfo game, string categoryId)
        {
            var key = GetGameKey(game);
            var mapping = _data.Mappings.FirstOrDefault(m => m.GameKey == key);
            return mapping?.CategoryIds.Contains(categoryId) ?? false;
        }

        #endregion

        #region Update Tracking

        public GameUpdateStatus? GetUpdateStatus(GameInfo game)
        {
            var key = GetGameKey(game);
            return _data.UpdateStatuses.FirstOrDefault(u => u.GameKey == key);
        }

        public bool HasUpdate(GameInfo game)
        {
            var status = GetUpdateStatus(game);
            return status?.HasUpdate ?? false;
        }

        public void MarkAsHasUpdate(GameInfo game, string? notes = null)
        {
            var key = GetGameKey(game);
            var status = _data.UpdateStatuses.FirstOrDefault(u => u.GameKey == key);

            if (status == null)
            {
                status = new GameUpdateStatus { GameKey = key };
                _data.UpdateStatuses.Add(status);
            }

            status.HasUpdate = true;
            status.UpdateNotes = notes ?? string.Empty;
            status.MarkedDate = DateTime.Now;
            Save();
        }

        public void ClearUpdate(GameInfo game)
        {
            var key = GetGameKey(game);
            var status = _data.UpdateStatuses.FirstOrDefault(u => u.GameKey == key);

            if (status != null)
            {
                status.HasUpdate = false;
                status.UpdateNotes = string.Empty;
                status.MarkedDate = null;
                Save();
            }
        }

        public void ToggleUpdate(GameInfo game)
        {
            if (HasUpdate(game))
                ClearUpdate(game);
            else
                MarkAsHasUpdate(game);
        }

        public List<GameInfo> GetGamesWithUpdates(List<GameInfo> allGames)
        {
            var keysWithUpdates = _data.UpdateStatuses
                .Where(u => u.HasUpdate)
                .Select(u => u.GameKey)
                .ToHashSet();

            return allGames.Where(g => keysWithUpdates.Contains(GetGameKey(g))).ToList();
        }

        public int GetUpdateCount()
        {
            return _data.UpdateStatuses.Count(u => u.HasUpdate);
        }

        #endregion

        #region Persistence

        private void Load()
        {
            try
            {
                if (File.Exists(DataFilePath))
                {
                    var json = File.ReadAllText(DataFilePath);
                    _data = JsonSerializer.Deserialize<GameCategoryData>(json) ?? new GameCategoryData();
                }

                // Initialize with default categories if empty
                if (_data.Categories.Count == 0)
                {
                    _data.Categories.AddRange(DefaultCategories);
                    Save();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading categories: {ex.Message}");
                _data = new GameCategoryData();
                _data.Categories.AddRange(DefaultCategories);
            }
        }

        private void Save()
        {
            try
            {
                var dir = Path.GetDirectoryName(DataFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                var json = JsonSerializer.Serialize(_data, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(DataFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving categories: {ex.Message}");
            }
        }

        #endregion
    }
}
