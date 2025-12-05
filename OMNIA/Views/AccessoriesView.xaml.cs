using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using OMNIA.ViewModels;

namespace OMNIA.Views
{
    public partial class AccessoriesView : Page
    {
        private AccessoriesViewModel? _viewModel;

        public AccessoriesView()
        {
            InitializeComponent();
            _viewModel = new AccessoriesViewModel();
            DataContext = _viewModel;
        }

        private void DownloadSoftware_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string url && !string.IsNullOrEmpty(url))
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = url,
                        UseShellExecute = true
                    });
                }
                catch
                {
                    // Silently fail if browser can't be opened
                }
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            _viewModel?.ManualRefresh();
        }

        private void ClearSearch_Click(object sender, RoutedEventArgs e)
        {
            _viewModel?.ClearSearch();
        }

        private void CategoryTab_Click(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton radioButton && radioButton.Content is string category)
            {
                _viewModel?.SelectCategory(category);
            }
        }
    }
}
