using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OMNIA.Utils
{
    #region Responsive Layout Converters

    /// <summary>
    /// Layout breakpoint enum for responsive design
    /// </summary>
    public enum LayoutBreakpoint { Compact, Small, Medium, Large, UltraWide }

    /// <summary>
    /// Converts container width to responsive margin based on breakpoints.
    /// Large (1920+): 48px, Medium (1440+): 36px, Small (1200+): 24px, Compact: 16px
    /// </summary>
    public class ResponsiveMarginConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double width) return new Thickness(24);

            return width switch
            {
                >= 1920 => new Thickness(48, 36, 48, 36),
                >= 1440 => new Thickness(36, 28, 36, 28),
                >= 1200 => new Thickness(24, 24, 24, 24),
                _ => new Thickness(16, 20, 16, 20)
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Controls stats sidebar visibility/width based on viewport.
    /// Parameter: "width" returns GridLength, "visibility" returns Visibility,
    /// "inline-visibility" returns inverse visibility for inline stats bar
    /// </summary>
    public class SidebarModeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double width) return Visibility.Visible;
            string param = parameter?.ToString() ?? "visibility";

            return param switch
            {
                "width" => width >= 1200 ? new GridLength(260) : new GridLength(0),
                "gap-width" => width >= 1200 ? new GridLength(24) : new GridLength(0),
                "visibility" => width >= 1200 ? Visibility.Visible : Visibility.Collapsed,
                "inline-visibility" => width < 1200 ? Visibility.Visible : Visibility.Collapsed,
                _ => Visibility.Visible
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Converts container width to optimal game card dimensions.
    /// Parameter: "width" or "height" - maintains 2:3 aspect ratio
    /// </summary>
    public class GameCardSizeConverter : IValueConverter
    {
        private const double BaseWidth = 240;
        private const double AspectRatio = 1.5; // 2:3 ratio (height/width)

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double containerWidth) return BaseWidth;

            double scale = containerWidth switch
            {
                >= 1920 => 1.0,
                >= 1600 => 0.95,
                >= 1440 => 0.9,
                >= 1200 => 0.85,
                >= 1024 => 0.75,
                _ => 0.65
            };

            double cardWidth = BaseWidth * scale;
            string param = parameter?.ToString() ?? "width";

            return param == "height" ? cardWidth * AspectRatio : cardWidth;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Converts container width to number of visible cards.
    /// </summary>
    public class VisibleCardCountConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double width) return 3;

            return width switch
            {
                >= 1600 => 4,
                >= 1200 => 3,
                >= 900 => 2,
                _ => 1
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Converts container width to widget column count for WrapPanel sizing.
    /// </summary>
    public class WidgetColumnCountConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double width) return 3;

            return width switch
            {
                >= 1440 => 3,
                >= 1024 => 2,
                _ => 1
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Converts container width to individual widget width.
    /// </summary>
    public class WidgetWidthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double containerWidth) return 350.0;

            double gap = 16;
            int columns = containerWidth switch
            {
                >= 1440 => 3,
                >= 1024 => 2,
                _ => 1
            };

            return (containerWidth - (gap * (columns - 1))) / columns - 1;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Converts container width to platform section layout mode.
    /// Returns "grid" for wide screens, "stack" for narrow screens.
    /// Use with parameter "grid-visibility" or "stack-visibility"
    /// </summary>
    public class PlatformLayoutConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double width) return Visibility.Visible;
            string param = parameter?.ToString() ?? "grid-visibility";

            bool useGrid = width >= 1024;

            return param switch
            {
                "grid-visibility" => useGrid ? Visibility.Visible : Visibility.Collapsed,
                "stack-visibility" => !useGrid ? Visibility.Visible : Visibility.Collapsed,
                "columns" => useGrid ? 2 : 1,
                _ => Visibility.Visible
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Converts width to platform button size (smaller on narrow screens).
    /// </summary>
    public class PlatformButtonSizeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double width) return 60.0;

            return width switch
            {
                >= 1440 => 60.0,
                >= 1200 => 54.0,
                >= 1024 => 48.0,
                _ => 44.0
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Converts width to platform icon size.
    /// </summary>
    public class PlatformIconSizeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double width) return 30.0;

            return width switch
            {
                >= 1440 => 30.0,
                >= 1200 => 28.0,
                >= 1024 => 24.0,
                _ => 22.0
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    /// <summary>
    /// Returns current breakpoint as enum for DataTriggers.
    /// </summary>
    public class BreakpointConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double width) return LayoutBreakpoint.Medium;

            return width switch
            {
                >= 2200 => LayoutBreakpoint.UltraWide,
                >= 1600 => LayoutBreakpoint.Large,
                >= 1200 => LayoutBreakpoint.Medium,
                >= 1024 => LayoutBreakpoint.Small,
                _ => LayoutBreakpoint.Compact
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    #endregion

    public class InverseBoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return boolValue ? Visibility.Collapsed : Visibility.Visible;
            }
            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class NullToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value == null ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToButtonStyleConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isActive && isActive)
            {
                return Application.Current.FindResource("AccentButton");
            }
            return Application.Current.FindResource("ModernButton");
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class CountToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int count)
            {
                return count > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ZeroToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int count)
            {
                return count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class FavoriteToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isFavorite && isFavorite)
            {
                // Gold color for favorited stars
                return new SolidColorBrush(Color.FromRgb(255, 215, 0));
            }
            // Gray color for unfavorited stars
            return new SolidColorBrush(Color.FromRgb(150, 150, 150));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isRunning && isRunning)
            {
                return "Running";
            }
            return "Stopped";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToStatusColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isRunning && isRunning)
            {
                return new SolidColorBrush(Color.FromRgb(76, 175, 80)); // Green
            }
            return new SolidColorBrush(Color.FromRgb(244, 67, 54)); // Red
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToOpacityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isRunning && isRunning)
            {
                return 1.0;
            }
            return 0.5;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class PlatformVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string platform && parameter is string targetPlatform)
            {
                return platform.Equals(targetPlatform, StringComparison.OrdinalIgnoreCase)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class PercentageToWidthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double percentage)
            {
                // Scale percentage to pixel width (base width of 400px for the category bar)
                // Using 4x multiplier so 100% = 400px total
                double width = percentage * 4;
                return Math.Max(width, percentage > 0 ? 2 : 0); // Minimum 2px for visible categories
            }
            return 0.0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class PercentageToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double percentage)
            {
                return percentage > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class HexColorToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string hexColor && !string.IsNullOrEmpty(hexColor))
            {
                try
                {
                    return (SolidColorBrush)(new BrushConverter().ConvertFromString(hexColor) ?? new SolidColorBrush(Colors.Gray));
                }
                catch
                {
                    return new SolidColorBrush(Colors.Gray);
                }
            }
            return new SolidColorBrush(Colors.Gray);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return boolValue ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Visibility visibility)
            {
                return visibility == Visibility.Visible;
            }
            return false;
        }
    }

    public class CollectionHasItemsConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int count)
            {
                return count > 0;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToViewDetailsTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isExpanded && isExpanded)
            {
                return "Hide Details";
            }
            return "View Details";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToCheckConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isChecked && isChecked)
            {
                return "✓";
            }
            return "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToToggleTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isEnabled && isEnabled)
            {
                return "Enabled";
            }
            return "Disabled";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class PercentageToGridLengthConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double percentage)
            {
                return new GridLength(percentage, GridUnitType.Star);
            }
            return new GridLength(0);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolOrConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2)
                return Visibility.Collapsed;

            bool firstValue = values[0] is bool b1 && b1;
            bool secondValue = values[1] is bool b2 && b2;

            // Returns Visible if either value is true
            return (firstValue || secondValue) ? Visibility.Visible : Visibility.Collapsed;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToExpandTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isExpanded)
            {
                return isExpanded ? "Collapse ▲" : "View More ▼";
            }
            return "View More ▼";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class InverseBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return !boolValue;
            }
            return true;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return !boolValue;
            }
            return false;
        }
    }

    public class PercentageToPixelWidthConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2)
                return 0.0;

            // values[0] = percentage (0-100)
            // values[1] = parent width in pixels
            if (values[0] is double percentage && values[1] is double parentWidth)
            {
                // Convert percentage to actual pixels
                return (percentage / 100.0) * parentWidth;
            }

            return 0.0;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class EnableDisableTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isEnabled)
            {
                return isEnabled ? "Disable" : "Enable";
            }
            return "Enable";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class SteamVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is OMNIA.Models.GameLauncher launcher)
            {
                return launcher == OMNIA.Models.GameLauncher.Steam ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converts a percentage value and max width to actual pixel width for progress bars.
    /// Usage: MultiBinding with values[0] = percentage (0-100), values[1] = maxWidth (e.g., "60")
    /// </summary>
    public class PercentToWidthConverter : IMultiValueConverter
    {
        public static readonly PercentToWidthConverter Instance = new();

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2)
                return 0.0;

            double percentage = 0;
            double maxWidth = 60; // Default max width

            // Get percentage from first value
            if (values[0] is double d)
                percentage = d;
            else if (values[0] is int i)
                percentage = i;
            else if (values[0] is string s && double.TryParse(s, out double parsed))
                percentage = parsed;

            // Get max width from second value
            if (values[1] is double dw)
                maxWidth = dw;
            else if (values[1] is int iw)
                maxWidth = iw;
            else if (values[1] is string sw && double.TryParse(sw, out double parsedWidth))
                maxWidth = parsedWidth;

            // Calculate width based on percentage
            double width = (percentage / 100.0) * maxWidth;
            return Math.Max(0, Math.Min(width, maxWidth)); // Clamp between 0 and maxWidth
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Controls visibility of app tiles based on installation status and "Show All" toggle.
    /// Usage: MultiBinding with values[0] = IsInstalled (bool), values[1] = ShowAll (bool)
    /// Returns Visible if installed OR if ShowAll is true, otherwise Collapsed.
    /// </summary>
    public class AppVisibilityConverter : IMultiValueConverter
    {
        public static readonly AppVisibilityConverter Instance = new();

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2)
                return Visibility.Collapsed;

            bool isInstalled = values[0] is bool b1 && b1;
            bool showAll = values[1] is bool b2 && b2;

            // Show if installed OR if "Show All" is enabled
            return (isInstalled || showAll) ? Visibility.Visible : Visibility.Collapsed;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Returns opacity based on installation status. Installed apps = 1.0, Uninstalled = 0.4
    /// </summary>
    public class InstalledToOpacityConverter : IValueConverter
    {
        public static readonly InstalledToOpacityConverter Instance = new();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isInstalled)
            {
                return isInstalled ? 1.0 : 0.4;
            }
            return 1.0;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Returns a themed purple border brush when installed, transparent when not.
    /// Used to visually distinguish installed platforms from non-installed ones.
    /// </summary>
    public class InstalledToBorderBrushConverter : IValueConverter
    {
        public static readonly InstalledToBorderBrushConverter Instance = new();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isInstalled && isInstalled)
            {
                // Return a purple/violet gradient-like solid brush for installed apps
                return new SolidColorBrush(Color.FromRgb(139, 92, 246)); // #8B5CF6
            }
            return new SolidColorBrush(Colors.Transparent);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converts a URI string (pack:// URI or file path) to an ImageSource for binding.
    /// Returns null if the URI is invalid or image cannot be loaded.
    /// </summary>
    public class StringToImageSourceConverter : IValueConverter
    {
        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string uriString && !string.IsNullOrEmpty(uriString))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;

                    if (uriString.StartsWith("pack://"))
                    {
                        bitmap.UriSource = new Uri(uriString, UriKind.Absolute);
                    }
                    else if (File.Exists(uriString))
                    {
                        bitmap.UriSource = new Uri(uriString, UriKind.Absolute);
                    }
                    else
                    {
                        return null;
                    }

                    bitmap.EndInit();
                    bitmap.Freeze(); // Make it thread-safe
                    return bitmap;
                }
                catch
                {
                    return null;
                }
            }
            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Returns Visible if string is NOT null or empty, otherwise Collapsed.
    /// Inverse of NullToVisibilityConverter behavior.
    /// </summary>
    public class StringNotEmptyToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string str)
            {
                return !string.IsNullOrEmpty(str) ? Visibility.Visible : Visibility.Collapsed;
            }
            return value != null ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Returns Visible if string IS null or empty, otherwise Collapsed.
    /// Useful for showing fallback elements when no logo is available.
    /// </summary>
    public class StringEmptyToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string str)
            {
                return string.IsNullOrEmpty(str) ? Visibility.Visible : Visibility.Collapsed;
            }
            return value == null ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converts a boolean to one of two colors specified in parameter as "trueColor|falseColor"
    /// Example: ConverterParameter='#22C55E|#555'
    /// </summary>
    public class BoolToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool boolValue = value is bool b && b;

            if (parameter is string paramStr && paramStr.Contains('|'))
            {
                var parts = paramStr.Split('|');
                var colorStr = boolValue ? parts[0] : parts[1];

                try
                {
                    if (targetType == typeof(Brush) || targetType == typeof(SolidColorBrush))
                    {
                        return (SolidColorBrush)(new BrushConverter().ConvertFromString(colorStr) ?? new SolidColorBrush(Colors.Gray));
                    }
                    return colorStr;
                }
                catch
                {
                    return new SolidColorBrush(Colors.Gray);
                }
            }

            return new SolidColorBrush(Colors.Gray);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converts a boolean to HorizontalAlignment (Right when true, Left when false)
    /// Used for toggle switch indicators
    /// </summary>
    public class BoolToAlignmentConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue && boolValue)
            {
                return HorizontalAlignment.Right;
            }
            return HorizontalAlignment.Left;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converts a boolean to one of two text values specified in parameter as "trueText|falseText"
    /// Example: ConverterParameter='✓ Optimized|Pending'
    /// </summary>
    public class BoolToTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool boolValue = value is bool b && b;

            if (parameter is string paramStr && paramStr.Contains('|'))
            {
                var parts = paramStr.Split('|');
                return boolValue ? parts[0] : parts[1];
            }

            return boolValue ? "Yes" : "No";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Converts a percentage (0-100) to a pixel width using the ConverterParameter as max width.
    /// Usage: Converter={StaticResource PercentToWidthSimpleConverter}, ConverterParameter=200
    /// </summary>
    public class PercentToWidthSimpleConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            double percentage = 0;
            double maxWidth = 200; // Default max width

            if (value is double d)
                percentage = d;
            else if (value is int i)
                percentage = i;

            if (parameter is string s && double.TryParse(s, out double parsed))
                maxWidth = parsed;
            else if (parameter is double dw)
                maxWidth = dw;
            else if (parameter is int iw)
                maxWidth = iw;

            return Math.Max(0, Math.Min((percentage / 100.0) * maxWidth, maxWidth));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Returns true if value is greater than 90 (for critical storage alerts)
    /// </summary>
    public class GreaterThan90Converter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double d) return d > 90;
            if (value is int i) return i > 90;
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }

    /// <summary>
    /// Returns true if value is greater than 75 (for warning storage alerts)
    /// </summary>
    public class GreaterThan75Converter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double d) return d > 75 && d <= 90;
            if (value is int i) return i > 75 && i <= 90;
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
    }

    /// <summary>
    /// Centralized error handling helper for user-friendly error messages
    /// </summary>
    public static class ErrorHelper
    {
        /// <summary>
        /// Shows a user-friendly error message based on the error type
        /// </summary>
        public static void ShowError(string operation, Exception? ex = null, string? customMessage = null)
        {
            var message = customMessage ?? GetFriendlyMessage(operation, ex);
            MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        /// <summary>
        /// Shows a user-friendly error message without an exception
        /// </summary>
        public static void ShowError(string message)
        {
            MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        /// <summary>
        /// Gets a user-friendly error message based on the operation and exception
        /// </summary>
        public static string GetFriendlyMessage(string operation, Exception? ex)
        {
            // Network errors
            if (ex?.Message?.Contains("network") == true ||
                ex?.Message?.Contains("connection") == true ||
                ex?.Message?.Contains("Unable to connect") == true)
            {
                return "Unable to connect to the server. Please check your internet connection and try again.";
            }

            // Timeout errors
            if (ex?.Message?.Contains("timeout") == true || ex?.Message?.Contains("timed out") == true)
            {
                return "The request took too long. Please try again.";
            }

            // Auth errors
            if (ex?.Message?.Contains("401") == true || ex?.Message?.Contains("unauthorized") == true)
            {
                return "Your session has expired. Please sign in again.";
            }

            // Permission errors
            if (ex?.Message?.Contains("403") == true || ex?.Message?.Contains("forbidden") == true)
            {
                return "You don't have permission to perform this action.";
            }

            // Not found errors
            if (ex?.Message?.Contains("404") == true || ex?.Message?.Contains("not found") == true)
            {
                return "The requested item was not found.";
            }

            // Generic operation-specific messages
            return operation switch
            {
                "login" => "Unable to sign in. Please check your credentials and try again.",
                "signup" => "Unable to create account. The email may already be in use.",
                "logout" => "There was an issue signing out. You may need to close the app.",
                "load" => "Unable to load data. Please try refreshing.",
                "save" => "Unable to save changes. Please try again.",
                "purchase" => "Unable to complete purchase. Please try again or contact support.",
                "checkout" => "Unable to process checkout. Please try again.",
                "upload" => "Unable to upload file. Please try again.",
                "delete" => "Unable to delete. Please try again.",
                _ => $"Something went wrong while {operation}. Please try again."
            };
        }
    }

    /// <summary>
    /// Async image converter that loads images via ImageCacheService with LRU caching.
    /// Returns cached image immediately or triggers background load.
    /// </summary>
    public class AsyncImageConverter : IValueConverter
    {
        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not string path || string.IsNullOrEmpty(path))
                return null;

            var isThumbnail = parameter?.ToString() != "full";

            // Try cache first (synchronous)
            var cached = Services.ImageCacheService.Instance.GetCachedImage(path, isThumbnail);
            if (cached != null)
                return cached;

            // Load in background - binding will update when complete
            _ = Services.ImageCacheService.Instance.GetImageAsync(path, isThumbnail);

            // Return placeholder or null (image will load async)
            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    /// <summary>
    /// Optimized image loader that uses DecodePixelWidth for memory efficiency.
    /// Falls back to path if loading fails.
    /// </summary>
    public class OptimizedImageConverter : IValueConverter
    {
        public int DecodeWidth { get; set; } = 300;

        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not string path || string.IsNullOrEmpty(path))
                return null;

            try
            {
                if (!System.IO.File.Exists(path))
                    return null;

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.DecodePixelWidth = DecodeWidth;
                bitmap.EndInit();
                bitmap.Freeze();

                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
