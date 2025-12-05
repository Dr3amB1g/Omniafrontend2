using System.Windows;
using System.Windows.Controls;
using OMNIA.Models;
using OMNIA.ViewModels;

namespace OMNIA.Views
{
    public partial class UpdatesView : Page
    {
        private UpdatesViewModel? _viewModel;

        public UpdatesView()
        {
            InitializeComponent();
            _viewModel = new UpdatesViewModel();
            DataContext = _viewModel;
        }

        private void CheckForUpdates_Click(object sender, RoutedEventArgs e)
        {
            _viewModel?.RefreshAll();
        }

        private void Download_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is UpdateItem item)
            {
                _viewModel?.OpenDownloadUrl(item);
            }
        }

        private void UpdateAll_Click(object sender, RoutedEventArgs e)
        {
            _viewModel?.DownloadAll();
        }
    }
}
