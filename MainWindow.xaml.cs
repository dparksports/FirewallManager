using System.Windows;

namespace FirewallManager
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            // Trigger lazy load of Inbound rules once the window is shown
            Loaded += (s, e) => FirewallView.InitializeAndLoad();
        }
    }
}
