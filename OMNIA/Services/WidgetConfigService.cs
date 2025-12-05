using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using OMNIA.Models;

namespace OMNIA.Services
{
    /// <summary>
    /// Service for managing dashboard widget configurations locally
    /// </summary>
    public class WidgetConfigService
    {
        private static readonly string ConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "OMNIA", "widget_config.json");

        private DashboardWidgetSettings? _settings;

        public WidgetConfigService()
        {
            EnsureDirectoryExists();
        }

        private void EnsureDirectoryExists()
        {
            var directory = Path.GetDirectoryName(ConfigPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }

        /// <summary>
        /// Loads the widget configuration from disk (always reloads fresh)
        /// </summary>
        public DashboardWidgetSettings LoadSettings()
        {
            // Always reload from disk
            _settings = null;

            try
            {
                if (File.Exists(ConfigPath))
                {
                    var json = File.ReadAllText(ConfigPath);
                    _settings = JsonConvert.DeserializeObject<DashboardWidgetSettings>(json);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load widget config: {ex.Message}");
            }

            // Return defaults if nothing loaded
            if (_settings == null || _settings.Widgets.Count == 0)
            {
                _settings = new DashboardWidgetSettings
                {
                    Widgets = AvailableWidgets.GetDefaultWidgets(),
                    MaxWidgets = 4,
                    LastModified = DateTime.UtcNow
                };
                SaveSettings(_settings);
            }

            return _settings;
        }

        /// <summary>
        /// Saves the widget configuration to disk
        /// </summary>
        public void SaveSettings(DashboardWidgetSettings settings)
        {
            try
            {
                settings.LastModified = DateTime.UtcNow;
                var json = JsonConvert.SerializeObject(settings, Formatting.Indented);
                File.WriteAllText(ConfigPath, json);
                _settings = settings;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save widget config: {ex.Message}");
            }
        }

        /// <summary>
        /// Gets only the enabled widgets, sorted by order (always reloads from disk)
        /// </summary>
        public List<DashboardWidgetConfig> GetEnabledWidgets()
        {
            // Always reload from disk to get latest changes
            var settings = LoadSettings();
            return settings.Widgets
                .Where(w => w.IsEnabled)
                .OrderBy(w => w.SortOrder)
                .ToList();
        }

        /// <summary>
        /// Gets all widgets (enabled and disabled), sorted by order
        /// </summary>
        public List<DashboardWidgetConfig> GetAllWidgets()
        {
            var settings = _settings ?? LoadSettings();
            return settings.Widgets.OrderBy(w => w.SortOrder).ToList();
        }

        /// <summary>
        /// Adds a widget to the dashboard
        /// </summary>
        public bool AddWidget(string widgetId)
        {
            var settings = _settings ?? LoadSettings();

            // Check if already exists
            if (settings.Widgets.Any(w => w.Id == widgetId))
            {
                // Enable it if disabled
                var existing = settings.Widgets.First(w => w.Id == widgetId);
                if (!existing.IsEnabled)
                {
                    existing.IsEnabled = true;
                    existing.SortOrder = settings.Widgets.Where(w => w.IsEnabled).Count() - 1;
                    SaveSettings(settings);
                    return true;
                }
                return false;
            }

            // Check max widgets limit
            var enabledCount = settings.Widgets.Count(w => w.IsEnabled);
            if (enabledCount >= settings.MaxWidgets)
            {
                return false;
            }

            // Find the widget template
            var template = AvailableWidgets.GetAllWidgets().FirstOrDefault(w => w.Id == widgetId);
            if (template == null)
            {
                return false;
            }

            // Create new widget config
            var newWidget = new DashboardWidgetConfig
            {
                Id = template.Id,
                WidgetType = template.WidgetType,
                Name = template.Name,
                Description = template.Description,
                Size = template.Size,
                SortOrder = settings.Widgets.Count,
                IsEnabled = true
            };

            settings.Widgets.Add(newWidget);
            SaveSettings(settings);
            return true;
        }

        /// <summary>
        /// Removes a widget from the dashboard (disables it)
        /// </summary>
        public bool RemoveWidget(string widgetId)
        {
            var settings = _settings ?? LoadSettings();

            var widget = settings.Widgets.FirstOrDefault(w => w.Id == widgetId);
            if (widget == null)
            {
                return false;
            }

            widget.IsEnabled = false;

            // Reorder remaining enabled widgets
            var enabledWidgets = settings.Widgets.Where(w => w.IsEnabled).OrderBy(w => w.SortOrder).ToList();
            for (int i = 0; i < enabledWidgets.Count; i++)
            {
                enabledWidgets[i].SortOrder = i;
            }

            SaveSettings(settings);
            return true;
        }

        /// <summary>
        /// Moves a widget to a new position
        /// </summary>
        public void MoveWidget(string widgetId, int newPosition)
        {
            var settings = _settings ?? LoadSettings();

            var enabledWidgets = settings.Widgets.Where(w => w.IsEnabled).OrderBy(w => w.SortOrder).ToList();
            var widget = enabledWidgets.FirstOrDefault(w => w.Id == widgetId);

            if (widget == null)
                return;

            var oldPosition = enabledWidgets.IndexOf(widget);
            if (oldPosition == newPosition || newPosition < 0 || newPosition >= enabledWidgets.Count)
                return;

            enabledWidgets.RemoveAt(oldPosition);
            enabledWidgets.Insert(newPosition, widget);

            for (int i = 0; i < enabledWidgets.Count; i++)
            {
                enabledWidgets[i].SortOrder = i;
            }

            SaveSettings(settings);
        }

        /// <summary>
        /// Gets available widgets that are not currently enabled
        /// </summary>
        public List<DashboardWidgetConfig> GetAvailableToAdd()
        {
            var settings = _settings ?? LoadSettings();
            var allWidgets = AvailableWidgets.GetAllWidgets();
            var enabledIds = settings.Widgets.Where(w => w.IsEnabled).Select(w => w.Id).ToHashSet();

            return allWidgets.Where(w => !enabledIds.Contains(w.Id)).ToList();
        }

        /// <summary>
        /// Gets the maximum number of widgets allowed
        /// </summary>
        public int GetMaxWidgets()
        {
            var settings = _settings ?? LoadSettings();
            return settings.MaxWidgets;
        }

        /// <summary>
        /// Checks if more widgets can be added
        /// </summary>
        public bool CanAddWidget()
        {
            var settings = _settings ?? LoadSettings();
            var enabledCount = settings.Widgets.Count(w => w.IsEnabled);
            return enabledCount < settings.MaxWidgets;
        }
    }
}
