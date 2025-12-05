using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace OMNIA.Models
{
    /// <summary>
    /// Represents a custom category/tag for organizing games
    /// </summary>
    public class GameCategory : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        public string Id { get; set; } = Guid.NewGuid().ToString();

        private string _name = string.Empty;
        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        private string _icon = "📁";
        public string Icon
        {
            get => _icon;
            set { _icon = value; OnPropertyChanged(); }
        }

        private string _color = "#8B5CF6";
        public string Color
        {
            get => _color;
            set { _color = value; OnPropertyChanged(); }
        }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // For UI binding
        public string DisplayText => $"{Icon} {Name}";
    }

    /// <summary>
    /// Tracks update status for a game
    /// </summary>
    public class GameUpdateStatus : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        public string GameKey { get; set; } = string.Empty; // "Launcher:AppId" or "Launcher:Name"

        private bool _hasUpdate;
        public bool HasUpdate
        {
            get => _hasUpdate;
            set { _hasUpdate = value; OnPropertyChanged(); OnPropertyChanged(nameof(UpdateIcon)); }
        }

        private string _updateNotes = string.Empty;
        public string UpdateNotes
        {
            get => _updateNotes;
            set { _updateNotes = value; OnPropertyChanged(); }
        }

        public DateTime? MarkedDate { get; set; }

        public string UpdateIcon => HasUpdate ? "🔄" : "";
    }

    /// <summary>
    /// Maps games to their categories
    /// </summary>
    public class GameCategoryMapping
    {
        public string GameKey { get; set; } = string.Empty; // "Launcher:AppId" or "Launcher:Name"
        public List<string> CategoryIds { get; set; } = new List<string>();
    }

    /// <summary>
    /// Persisted data for categories and mappings
    /// </summary>
    public class GameCategoryData
    {
        public List<GameCategory> Categories { get; set; } = new List<GameCategory>();
        public List<GameCategoryMapping> Mappings { get; set; } = new List<GameCategoryMapping>();
        public List<GameUpdateStatus> UpdateStatuses { get; set; } = new List<GameUpdateStatus>();
    }
}
