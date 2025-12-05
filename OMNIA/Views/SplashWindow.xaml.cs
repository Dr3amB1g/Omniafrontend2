using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Animation;

namespace OMNIA.Views
{
    public partial class SplashWindow : Window
    {
        private readonly DateTime _showTime;
        private const int MinDisplayMs = 2000; // Minimum time to show splash for smooth UX
        private bool _isClosing;

        public SplashWindow()
        {
            InitializeComponent();
            _showTime = DateTime.Now;
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // Start visual animations (but NOT the loading bar width - we control that)
            var backgroundPulse = (Storyboard)FindResource("BackgroundPulse");
            var logoEntrance = (Storyboard)FindResource("LogoEntrance");
            var logoGlowPulse = (Storyboard)FindResource("LogoGlowPulse");
            var textReveal = (Storyboard)FindResource("TextReveal");
            var particleOrbit = (Storyboard)FindResource("ParticleOrbit");

            backgroundPulse.Begin();
            logoEntrance.Begin();
            logoGlowPulse.Begin();
            textReveal.Begin();
            particleOrbit.Begin();

            // Fade in loading bar after delay (without the width animation)
            var loadingFadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300))
            {
                BeginTime = TimeSpan.FromMilliseconds(800)
            };
            LoadingBar.BeginAnimation(OpacityProperty, loadingFadeIn);

            // Fade in status text
            var statusFadeIn = (Storyboard)FindResource("StatusFadeIn");
            statusFadeIn.Begin();
        }

        /// <summary>
        /// Updates the loading progress (0-100) with smooth animation
        /// </summary>
        public void ReportProgress(double percent, string? status = null)
        {
            if (_isClosing) return;

            Dispatcher.Invoke(() =>
            {
                var progress = Math.Clamp(percent, 0, 100);

                // Animate progress bar width (280 is max width)
                var targetWidth = (progress / 100.0) * 280;
                var animation = new DoubleAnimation(targetWidth, TimeSpan.FromMilliseconds(300))
                {
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                };
                LoadingProgress.BeginAnimation(WidthProperty, animation);

                // Update status text if provided
                if (status != null && StatusText != null)
                {
                    StatusText.Text = status;
                }
            });
        }

        /// <summary>
        /// Closes the splash with a smooth fade out, respecting minimum display time
        /// </summary>
        public async Task CloseAsync()
        {
            if (_isClosing) return;
            _isClosing = true;

            // Ensure minimum display time for smooth UX
            var elapsed = (DateTime.Now - _showTime).TotalMilliseconds;
            if (elapsed < MinDisplayMs)
            {
                ReportProgress(100, "Ready");
                await Task.Delay((int)(MinDisplayMs - elapsed));
            }

            await Dispatcher.InvokeAsync(() =>
            {
                var fadeOut = (Storyboard)FindResource("FadeOut");
                fadeOut.Completed += (s, e) => Close();
                fadeOut.Begin();
            });
        }

        /// <summary>
        /// Shows splash, runs initialization tasks with progress, then shows main window
        /// </summary>
        public static async Task ShowWithInitializationAsync(
            Func<Action<double, string>, Task> initializeAsync,
            Func<Window> createMainWindow)
        {
            var splash = new SplashWindow();
            splash.Show();

            try
            {
                // Run initialization with progress reporting
                await initializeAsync((percent, status) => splash.ReportProgress(percent, status));

                // Create main window before closing splash
                var mainWindow = createMainWindow();
                Application.Current.MainWindow = mainWindow;

                // Close splash smoothly
                await splash.CloseAsync();

                // Show main window
                mainWindow.Show();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Initialization error: {ex.Message}");
                splash.ReportProgress(100, "Error occurred");
                await splash.CloseAsync();

                // Still try to show main window
                var mainWindow = createMainWindow();
                Application.Current.MainWindow = mainWindow;
                mainWindow.Show();
            }
        }
    }
}
