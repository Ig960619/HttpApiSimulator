using System.Windows;
using HttpApiSimulator.ViewModels;

namespace HttpApiSimulator.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Closing += MainWindow_Closing;
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Stop server and cleanup resources when window is closing
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.Cleanup();
            }
        }
    }
}
