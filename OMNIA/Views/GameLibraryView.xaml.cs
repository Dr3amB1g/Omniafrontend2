using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OMNIA.Models;
using OMNIA.ViewModels;

namespace OMNIA.Views
{
    public partial class GameLibraryView : Page
    {
        private readonly GameLibraryViewModel _viewModel;

        public GameLibraryView()
        {
            InitializeComponent();
            _viewModel = new GameLibraryViewModel();
            DataContext = _viewModel;
        }

        private void ClearSearch_Click(object sender, RoutedEventArgs e)
        {
            _viewModel.SearchText = string.Empty;
        }

        private void GridView_Checked(object sender, RoutedEventArgs e)
        {
            if (GameGridView != null && GameListView != null)
            {
                GameGridView.Visibility = Visibility.Visible;
                GameListView.Visibility = Visibility.Collapsed;
            }
        }

        private void ListView_Checked(object sender, RoutedEventArgs e)
        {
            if (GameGridView != null && GameListView != null)
            {
                GameGridView.Visibility = Visibility.Collapsed;
                GameListView.Visibility = Visibility.Visible;
            }
        }

        private void GameCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.Tag is GameInfo game)
            {
                _viewModel.LaunchGameCommand?.Execute(game);
            }
        }

        private void PlayGame_Click(object sender, RoutedEventArgs e)
        {
            GameInfo? game = null;

            if (sender is MenuItem menuItem)
            {
                if (menuItem.Parent is ContextMenu contextMenu &&
                    contextMenu.PlacementTarget is FrameworkElement target)
                {
                    game = target.Tag as GameInfo;
                }
            }
            else if (sender is Button button)
            {
                game = button.Tag as GameInfo;
            }

            if (game != null)
            {
                _viewModel.LaunchGameCommand?.Execute(game);
            }
        }

        private void ToggleFavorite_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem &&
                menuItem.Parent is ContextMenu contextMenu &&
                contextMenu.PlacementTarget is FrameworkElement target &&
                target.Tag is GameInfo game)
            {
                _viewModel.ToggleFavoriteCommand?.Execute(game);
            }
        }

        private void ViewDetails_Click(object sender, RoutedEventArgs e)
        {
            // Future: Open game details panel/modal
        }

        private void OpenLocation_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem &&
                menuItem.Parent is ContextMenu contextMenu &&
                contextMenu.PlacementTarget is FrameworkElement target &&
                target.Tag is GameInfo game)
            {
                _viewModel.OpenInstallFolderCommand?.Execute(game);
            }
        }

        private void HideGame_Click(object sender, RoutedEventArgs e)
        {
            // Future: Implement hide game functionality
        }

        private void ScanForGames_Click(object sender, RoutedEventArgs e)
        {
            // Refresh command or trigger a reload
            _viewModel.RefreshCategories();
        }

        private void ManageCategories_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new CategoryManagementDialog
            {
                Owner = Window.GetWindow(this)
            };

            dialog.ShowDialog();

            if (dialog.CategoriesChanged)
            {
                _viewModel.RefreshCategories();
            }
        }
    }
}
