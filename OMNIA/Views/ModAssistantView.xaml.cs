using System.Diagnostics;
using System.Windows.Controls;
using System.Windows.Input;
using OMNIA.ViewModels;

namespace OMNIA.Views
{
    public partial class ModAssistantView : Page
    {
        public ModAssistantView()
        {
            InitializeComponent();
            DataContext = new ModAssistantViewModel();
        }

        private void OpenNexusMods(object sender, MouseButtonEventArgs e)
        {
            OpenUrl("https://www.nexusmods.com/");
        }

        private void OpenThunderstore(object sender, MouseButtonEventArgs e)
        {
            OpenUrl("https://thunderstore.io/");
        }

        private void OpenCurseForge(object sender, MouseButtonEventArgs e)
        {
            OpenUrl("https://www.curseforge.com/");
        }

        private void OpenModDB(object sender, MouseButtonEventArgs e)
        {
            OpenUrl("https://www.moddb.com/");
        }

        private void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch { }
        }
    }
}
