using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using OMNIA.Models;
using OMNIA.Services;
using OMNIA.Views;

namespace OMNIA
{
    public partial class App : Application
    {
        // Global services accessible throughout the app
        public static SupabaseService SupabaseService { get; private set; } = null!;
        public static UpdateService UpdateService { get; private set; } = null!;
        public static BrandAssetService BrandAssetService { get; private set; } = null!;
        public static StoreService StoreService { get; private set; } = null!;

        // Log file path for crash reports
        private static readonly string LogPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OMNIA", "crash_logs");

        protected override async void OnStartup(StartupEventArgs e)
        {
            // Set up global exception handlers FIRST
            SetupExceptionHandling();

            base.OnStartup(e);

            // Show splash and run initialization with progress tracking
            await SplashWindow.ShowWithInitializationAsync(
                InitializeServicesAsync,
                () => new MainWindow()
            );
        }

        /// <summary>
        /// Initializes all services with progress reporting
        /// </summary>
        private async Task InitializeServicesAsync(Action<double, string> reportProgress)
        {
            try
            {
                // Stage 1: Core services (0-25%)
                reportProgress(5, "Connecting to services...");
                SupabaseService = new SupabaseService();
                await Task.Delay(100); // Small delay for visual smoothness

                // Stage 2: Brand assets (25-50%)
                reportProgress(25, "Loading brand assets...");
                BrandAssetService = new BrandAssetService();
                await Task.Delay(100);

                // Stage 3: Store service (50-70%)
                reportProgress(50, "Initializing store...");
                StoreService = new StoreService(SupabaseService);
                await Task.Delay(100);

                // Stage 4: Update service (70-85%)
                reportProgress(70, "Checking for updates...");
                UpdateService = new UpdateService(SupabaseService);
                UpdateService.CheckForUpdateOnStartup();
                await Task.Delay(100);

                // Stage 5: User session (85-95%)
                reportProgress(85, "Loading user session...");
                if (SupabaseService.IsAuthenticated)
                {
                    await SupabaseService.StartSessionAsync();
                }
                await Task.Delay(100);

                // Stage 6: Final preparation (95-100%)
                reportProgress(95, "Preparing dashboard...");
                await Task.Delay(200);

                reportProgress(100, "Ready");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Initialization error: {ex.Message}");
                reportProgress(100, "Ready");
            }
        }

        /// <summary>
        /// Loads the user's active theme from the backend and applies it to the app
        /// </summary>
        public static async Task LoadAndApplyActiveThemeAsync()
        {
            try
            {
                var theme = await SupabaseService.GetActiveThemeAsync();
                if (theme?.ThemeData != null)
                {
                    ApplyTheme(theme.ThemeData);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading theme: {ex.Message}");
            }
        }

        /// <summary>
        /// Applies theme colors to the application resources
        /// </summary>
        public static void ApplyTheme(ThemeColors colors)
        {
            if (colors == null) return;

            var resources = Current.Resources;

            // Update base colors
            if (!string.IsNullOrEmpty(colors.Background))
                UpdateBrush(resources, "BackgroundBrush", colors.Background);

            if (!string.IsNullOrEmpty(colors.Secondary))
                UpdateBrush(resources, "SecondaryBrush", colors.Secondary);

            if (!string.IsNullOrEmpty(colors.Tertiary))
                UpdateBrush(resources, "TertiaryBrush", colors.Tertiary);

            if (!string.IsNullOrEmpty(colors.Primary))
            {
                UpdateBrush(resources, "AccentBrush", colors.Primary);
                UpdateBrush(resources, "AccentSecondaryBrush", colors.Primary);
            }

            if (!string.IsNullOrEmpty(colors.Accent))
                UpdateBrush(resources, "AccentHoverBrush", colors.Accent);

            if (!string.IsNullOrEmpty(colors.Text))
                UpdateBrush(resources, "TextBrush", colors.Text);

            if (!string.IsNullOrEmpty(colors.TextSecondary))
                UpdateBrush(resources, "TextSecondaryBrush", colors.TextSecondary);
        }

        private static void UpdateBrush(ResourceDictionary resources, string key, string hexColor)
        {
            try
            {
                var color = (Color)ColorConverter.ConvertFromString(hexColor);
                resources[key] = new SolidColorBrush(color);
            }
            catch
            {
                // Invalid color format, skip
            }
        }

        /// <summary>
        /// Sets up global exception handlers to prevent crashes and log errors
        /// </summary>
        private void SetupExceptionHandling()
        {
            // Handle UI thread exceptions
            DispatcherUnhandledException += OnDispatcherUnhandledException;

            // Handle non-UI thread exceptions
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

            // Handle async task exceptions
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

            // Ensure log directory exists
            try
            {
                Directory.CreateDirectory(LogPath);
            }
            catch { /* Ignore if can't create */ }
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            LogException("UI Thread Exception", e.Exception);

            // Prevent crash for recoverable errors
            e.Handled = true;

            // Show user-friendly message for critical errors
            if (e.Exception is OutOfMemoryException || e.Exception is StackOverflowException)
            {
                MessageBox.Show(
                    "OMNIA encountered a critical error and needs to restart.\n\nThe error has been logged.",
                    "OMNIA Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown(1);
            }
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                LogException("Background Thread Exception", ex);
            }
        }

        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            LogException("Async Task Exception", e.Exception);
            e.SetObserved(); // Prevent process termination
        }

        private static void LogException(string source, Exception ex)
        {
            try
            {
                var logFile = Path.Combine(LogPath, $"crash_{DateTime.Now:yyyy-MM-dd}.log");
                var logEntry = $"\n[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source}\n" +
                              $"Message: {ex.Message}\n" +
                              $"Stack: {ex.StackTrace}\n" +
                              $"Inner: {ex.InnerException?.Message}\n" +
                              new string('-', 80);

                File.AppendAllText(logFile, logEntry);
                System.Diagnostics.Debug.WriteLine($"[OMNIA ERROR] {source}: {ex.Message}");
            }
            catch
            {
                // Can't log, just debug output
                System.Diagnostics.Debug.WriteLine($"[OMNIA ERROR - UNLOGGED] {ex.Message}");
            }
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            // End session tracking before cleanup
            if (SupabaseService?.IsAuthenticated == true)
            {
                await SupabaseService.EndSessionAsync();
            }

            // Cleanup services
            UpdateService?.Dispose();
            BrandAssetService?.Dispose();
            SupabaseService?.Dispose();

            base.OnExit(e);
        }
    }
}
