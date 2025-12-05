using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OMNIA.Models
{
    /// <summary>
    /// Represents the configuration for a widget displayed on the dashboard
    /// </summary>
    public class DashboardWidgetConfig
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("widget_type")]
        public string WidgetType { get; set; } = string.Empty;

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("description")]
        public string Description { get; set; } = string.Empty;

        [JsonProperty("icon")]
        public string Icon { get; set; } = "📦";

        [JsonProperty("sort_order")]
        public int SortOrder { get; set; }

        [JsonProperty("is_enabled")]
        public bool IsEnabled { get; set; } = true;

        [JsonProperty("size")]
        public string Size { get; set; } = "1x1";

        [JsonProperty("color")]
        public string Color { get; set; } = "#8B5CF6";

        /// <summary>
        /// Gets the color for display purposes
        /// </summary>
        public string DisplayColor => WidgetType switch
        {
            "clock" => "#8B5CF6",
            "system_stats" => "#22C55E",
            "recent_games" => "#FF6B35",
            "weather" => "#22D3EE",
            "notes" => "#FBBF24",
            "goals" => "#EC4899",
            "countdown" => "#F97316",
            _ => Color
        };

        /// <summary>
        /// Gets the icon for display purposes
        /// </summary>
        public string DisplayIcon => WidgetType switch
        {
            "clock" => "🕐",
            "system_stats" => "📊",
            "recent_games" => "🎮",
            "weather" => "🌤️",
            "notes" => "📝",
            "goals" => "🎯",
            "countdown" => "⏰",
            _ => Icon
        };
    }

    /// <summary>
    /// Container for all dashboard widget configurations
    /// </summary>
    public class DashboardWidgetSettings
    {
        [JsonProperty("widgets")]
        public List<DashboardWidgetConfig> Widgets { get; set; } = new();

        [JsonProperty("max_widgets")]
        public int MaxWidgets { get; set; } = 4;

        [JsonProperty("last_modified")]
        public DateTime LastModified { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Available widget types that can be added to the dashboard
    /// </summary>
    public static class AvailableWidgets
    {
        public static List<DashboardWidgetConfig> GetAllWidgets()
        {
            return new List<DashboardWidgetConfig>
            {
                new DashboardWidgetConfig
                {
                    Id = "clock",
                    WidgetType = "clock",
                    Name = "Clock",
                    Description = "Current time display",
                    Size = "1x1"
                },
                new DashboardWidgetConfig
                {
                    Id = "system_stats",
                    WidgetType = "system_stats",
                    Name = "System Stats",
                    Description = "CPU, GPU, RAM usage",
                    Size = "1x1"
                },
                new DashboardWidgetConfig
                {
                    Id = "recent_games",
                    WidgetType = "recent_games",
                    Name = "Recent Games",
                    Description = "Quick launch history",
                    Size = "1x1"
                },
                new DashboardWidgetConfig
                {
                    Id = "weather",
                    WidgetType = "weather",
                    Name = "Weather",
                    Description = "Local weather forecast",
                    Size = "1x1"
                },
                new DashboardWidgetConfig
                {
                    Id = "notes",
                    WidgetType = "notes",
                    Name = "Quick Notes",
                    Description = "Personal notes widget",
                    Size = "1x1"
                },
                new DashboardWidgetConfig
                {
                    Id = "goals",
                    WidgetType = "goals",
                    Name = "Gaming Goals",
                    Description = "Track your gaming goals",
                    Size = "1x1"
                },
                new DashboardWidgetConfig
                {
                    Id = "countdown",
                    WidgetType = "countdown",
                    Name = "Countdown",
                    Description = "Countdown to game releases",
                    Size = "1x1"
                }
            };
        }

        public static List<DashboardWidgetConfig> GetDefaultWidgets()
        {
            return new List<DashboardWidgetConfig>
            {
                new DashboardWidgetConfig
                {
                    Id = "clock",
                    WidgetType = "clock",
                    Name = "Clock",
                    Description = "Current time display",
                    Size = "1x1",
                    SortOrder = 0,
                    IsEnabled = true
                },
                new DashboardWidgetConfig
                {
                    Id = "system_stats",
                    WidgetType = "system_stats",
                    Name = "System Stats",
                    Description = "CPU, GPU, RAM usage",
                    Size = "1x1",
                    SortOrder = 1,
                    IsEnabled = true
                },
                new DashboardWidgetConfig
                {
                    Id = "recent_games",
                    WidgetType = "recent_games",
                    Name = "Recent Games",
                    Description = "Quick launch history",
                    Size = "1x1",
                    SortOrder = 2,
                    IsEnabled = true
                }
            };
        }
    }
}
