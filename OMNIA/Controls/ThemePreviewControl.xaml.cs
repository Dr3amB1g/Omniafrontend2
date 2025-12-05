using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OMNIA.Models;

namespace OMNIA.Controls
{
    /// <summary>
    /// Mini-dashboard preview that shows how a theme will look when applied
    /// </summary>
    public partial class ThemePreviewControl : UserControl
    {
        public ThemePreviewControl()
        {
            InitializeComponent();
        }

        #region Dependency Properties

        public static readonly DependencyProperty ThemeColorsProperty =
            DependencyProperty.Register(nameof(ThemeColors), typeof(ThemeColors), typeof(ThemePreviewControl),
                new PropertyMetadata(null, OnThemeColorsChanged));

        public ThemeColors ThemeColors
        {
            get => (ThemeColors)GetValue(ThemeColorsProperty);
            set => SetValue(ThemeColorsProperty, value);
        }

        private static void OnThemeColorsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ThemePreviewControl control && e.NewValue is ThemeColors colors)
            {
                control.UpdateBrushes(colors);
            }
        }

        #endregion

        #region Brush Properties (for binding in XAML)

        public Brush BackgroundBrush
        {
            get => (Brush)GetValue(BackgroundBrushProperty);
            private set => SetValue(BackgroundBrushProperty, value);
        }
        public static readonly DependencyProperty BackgroundBrushProperty =
            DependencyProperty.Register(nameof(BackgroundBrush), typeof(Brush), typeof(ThemePreviewControl),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x0A, 0x0A, 0x0C))));

        public Brush SecondaryBrush
        {
            get => (Brush)GetValue(SecondaryBrushProperty);
            private set => SetValue(SecondaryBrushProperty, value);
        }
        public static readonly DependencyProperty SecondaryBrushProperty =
            DependencyProperty.Register(nameof(SecondaryBrush), typeof(Brush), typeof(ThemePreviewControl),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x0E, 0x0E, 0x10))));

        public Brush TertiaryBrush
        {
            get => (Brush)GetValue(TertiaryBrushProperty);
            private set => SetValue(TertiaryBrushProperty, value);
        }
        public static readonly DependencyProperty TertiaryBrushProperty =
            DependencyProperty.Register(nameof(TertiaryBrush), typeof(Brush), typeof(ThemePreviewControl),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x14, 0x14, 0x16))));

        public Brush AccentBrush
        {
            get => (Brush)GetValue(AccentBrushProperty);
            private set => SetValue(AccentBrushProperty, value);
        }
        public static readonly DependencyProperty AccentBrushProperty =
            DependencyProperty.Register(nameof(AccentBrush), typeof(Brush), typeof(ThemePreviewControl),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0x8B, 0x5C, 0xF6))));

        public Brush PrimaryBrush
        {
            get => (Brush)GetValue(PrimaryBrushProperty);
            private set => SetValue(PrimaryBrushProperty, value);
        }
        public static readonly DependencyProperty PrimaryBrushProperty =
            DependencyProperty.Register(nameof(PrimaryBrush), typeof(Brush), typeof(ThemePreviewControl),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0xFF, 0x6B, 0x35))));

        public Brush TextBrush
        {
            get => (Brush)GetValue(TextBrushProperty);
            private set => SetValue(TextBrushProperty, value);
        }
        public static readonly DependencyProperty TextBrushProperty =
            DependencyProperty.Register(nameof(TextBrush), typeof(Brush), typeof(ThemePreviewControl),
                new PropertyMetadata(new SolidColorBrush(Colors.White)));

        public Brush TextSecondaryBrush
        {
            get => (Brush)GetValue(TextSecondaryBrushProperty);
            private set => SetValue(TextSecondaryBrushProperty, value);
        }
        public static readonly DependencyProperty TextSecondaryBrushProperty =
            DependencyProperty.Register(nameof(TextSecondaryBrush), typeof(Brush), typeof(ThemePreviewControl),
                new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0xA0, 0xA0, 0xB0))));

        public Brush GradientBrush
        {
            get => (Brush)GetValue(GradientBrushProperty);
            private set => SetValue(GradientBrushProperty, value);
        }
        public static readonly DependencyProperty GradientBrushProperty =
            DependencyProperty.Register(nameof(GradientBrush), typeof(Brush), typeof(ThemePreviewControl),
                new PropertyMetadata(CreateDefaultGradient()));

        #endregion

        private static LinearGradientBrush CreateDefaultGradient()
        {
            return new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(Color.FromRgb(0xFF, 0x6B, 0x35), 0),
                    new GradientStop(Color.FromRgb(0x8B, 0x5C, 0xF6), 1)
                }
            };
        }

        private void UpdateBrushes(ThemeColors colors)
        {
            BackgroundBrush = ParseBrush(colors.Background, "#0A0A0C");
            SecondaryBrush = ParseBrush(colors.Secondary, "#0E0E10");
            TertiaryBrush = ParseBrush(colors.Tertiary, "#141416");
            AccentBrush = ParseBrush(colors.Accent, "#8B5CF6");
            PrimaryBrush = ParseBrush(colors.Primary, "#FF6B35");
            TextBrush = ParseBrush(colors.Text, "#FFFFFF");
            TextSecondaryBrush = ParseBrush(colors.TextSecondary, "#A0A0B0");

            // Create gradient from primary to accent
            var primaryColor = ParseColor(colors.Primary, "#FF6B35");
            var accentColor = ParseColor(colors.Accent, "#8B5CF6");

            GradientBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop(primaryColor, 0),
                    new GradientStop(accentColor, 1)
                }
            };
        }

        private static SolidColorBrush ParseBrush(string? hex, string fallback)
        {
            return new SolidColorBrush(ParseColor(hex, fallback));
        }

        private static Color ParseColor(string? hex, string fallback)
        {
            try
            {
                var colorStr = string.IsNullOrEmpty(hex) ? fallback : hex;
                return (Color)ColorConverter.ConvertFromString(colorStr);
            }
            catch
            {
                return (Color)ColorConverter.ConvertFromString(fallback);
            }
        }
    }
}
