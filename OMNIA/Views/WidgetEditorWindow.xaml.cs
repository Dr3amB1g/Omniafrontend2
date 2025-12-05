using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using OMNIA.Models;
using OMNIA.Services;

namespace OMNIA.Views
{
    public partial class WidgetEditorWindow : Window
    {
        private readonly WidgetConfigService _widgetService;
        private readonly Dictionary<string, ToggleButton> _toggleButtons = new();
        public bool WasSaved { get; private set; }

        public WidgetEditorWindow()
        {
            InitializeComponent();
            _widgetService = new WidgetConfigService();
            LoadWidgets();
        }

        private void LoadWidgets()
        {
            WidgetList.Children.Clear();
            _toggleButtons.Clear();

            var allWidgets = AvailableWidgets.GetAllWidgets();
            var settings = _widgetService.LoadSettings();
            var enabledIds = settings.Widgets.Where(w => w.IsEnabled).Select(w => w.Id).ToHashSet();
            var maxWidgets = settings.MaxWidgets;
            var enabledCount = enabledIds.Count;

            UpdateWidgetCount(enabledCount, maxWidgets);

            foreach (var widget in allWidgets)
            {
                var isEnabled = enabledIds.Contains(widget.Id);
                var widgetRow = CreateWidgetRow(widget, isEnabled);
                WidgetList.Children.Add(widgetRow);
            }
        }

        private void UpdateWidgetCount(int enabled, int max)
        {
            WidgetCountText.Text = $"{enabled} of {max} widgets enabled";
        }

        private Border CreateWidgetRow(DashboardWidgetConfig widget, bool isEnabled)
        {
            var row = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(20, 20, 22)),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Icon
            var iconBorder = new Border
            {
                Width = 40,
                Height = 40,
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(Color.FromRgb(26, 26, 28))
            };

            var iconText = new TextBlock
            {
                Text = widget.DisplayIcon,
                FontSize = 18,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            iconBorder.Child = iconText;
            Grid.SetColumn(iconBorder, 0);
            grid.Children.Add(iconBorder);

            // Name and Description
            var infoPanel = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };

            var nameText = new TextBlock
            {
                Text = widget.Name,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(240, 246, 252)),
                FontFamily = new FontFamily("Segoe UI Variable")
            };

            var descText = new TextBlock
            {
                Text = widget.Description,
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(139, 148, 158)),
                FontFamily = new FontFamily("Segoe UI Variable"),
                Margin = new Thickness(0, 2, 0, 0)
            };

            infoPanel.Children.Add(nameText);
            infoPanel.Children.Add(descText);
            Grid.SetColumn(infoPanel, 1);
            grid.Children.Add(infoPanel);

            // Toggle Button
            var toggle = new ToggleButton
            {
                IsChecked = isEnabled,
                Style = (Style)FindResource("WidgetToggle"),
                Tag = widget.Id
            };
            toggle.Click += Toggle_Click;
            _toggleButtons[widget.Id] = toggle;

            Grid.SetColumn(toggle, 2);
            grid.Children.Add(toggle);

            row.Child = grid;
            return row;
        }

        private void Toggle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is ToggleButton toggle && toggle.Tag is string widgetId)
            {
                var settings = _widgetService.LoadSettings();
                var enabledCount = settings.Widgets.Count(w => w.IsEnabled);
                var maxWidgets = settings.MaxWidgets;

                if (toggle.IsChecked == true)
                {
                    // Trying to enable
                    if (enabledCount >= maxWidgets)
                    {
                        // Can't enable more - revert
                        toggle.IsChecked = false;
                        MessageBox.Show($"Maximum {maxWidgets} widgets allowed. Disable another widget first.",
                            "Widget Limit Reached", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    _widgetService.AddWidget(widgetId);
                    enabledCount++;
                }
                else
                {
                    // Disabling
                    _widgetService.RemoveWidget(widgetId);
                    enabledCount--;
                }

                UpdateWidgetCount(enabledCount, maxWidgets);
                WasSaved = true;
            }
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = WasSaved;
            Close();
        }

        private void Done_Click(object sender, RoutedEventArgs e)
        {
            WasSaved = true;
            DialogResult = true;
            Close();
        }
    }
}
