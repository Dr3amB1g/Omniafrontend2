using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OMNIA.Models;
using OMNIA.ViewModels;

namespace OMNIA.Views
{
    public partial class DashboardView : Page
    {
        private readonly DashboardViewModel _viewModel;

        public DashboardView()
        {
            InitializeComponent();
            _viewModel = new DashboardViewModel();
            DataContext = _viewModel;

            Loaded += (s, e) => _viewModel.LoadRecentlyPlayedGames();
        }

        private void BrowseLibrary_Click(object sender, RoutedEventArgs e)
        {
            if (Application.Current.MainWindow is MainWindow mainWindow)
                mainWindow.NavigateToPage("library");
        }

        private void GameCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.Tag is GameInfo game)
                _viewModel.LaunchGame(game);
        }

        private void LaunchGame_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is GameInfo game)
                _viewModel.LaunchGame(game);
        }

        private void QuickOptimize_Click(object sender, RoutedEventArgs e)
        {
            if (Application.Current.MainWindow is MainWindow mainWindow)
                mainWindow.NavigateToPage("performance");
        }

        private void QuickClean_Click(object sender, RoutedEventArgs e)
        {
            if (Application.Current.MainWindow is MainWindow mainWindow)
                mainWindow.NavigateToPage("organizer");
        }

        private void CheckUpdates_Click(object sender, RoutedEventArgs e)
        {
            if (Application.Current.MainWindow is MainWindow mainWindow)
                mainWindow.NavigateToPage("updates");
        }

        private void ScanGames_Click(object sender, RoutedEventArgs e)
        {
            if (Application.Current.MainWindow is MainWindow mainWindow)
                mainWindow.NavigateToPage("library");
        }

        private void AddWidget_Click(object sender, RoutedEventArgs e)
        {
            var editor = new WidgetEditorWindow();
            editor.Owner = Application.Current.MainWindow;
            if (editor.ShowDialog() == true)
            {
                _viewModel.RefreshWidgets();
            }
        }
    }
}
