using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Animation;

namespace HostelManagement
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            ShowSplashThenLogin();
        }

        private async void ShowSplashThenLogin()
        {
            await Task.Delay(1500); // 1.5 seconds splash image
            var storyboard = (Storyboard)this.Resources["SlideSplash"];
            storyboard.Completed += (s, e) =>
            {
                SplashGrid.Visibility = Visibility.Collapsed;
                MainLoginGrid.Visibility = Visibility.Visible;
            };
            storyboard.Begin(); // Slide it away
        }

        private void AdminLogin_Click(object sender, RoutedEventArgs e)
        {
            AdminLogin admin = new AdminLogin();
            admin.Show();
            this.Close();
        }

        private void StudentLogin_Click(object sender, RoutedEventArgs e)
        {
            StudentLogin student = new StudentLogin();
            student.Show();
            this.Close();
        }

        private void WardenLogin_Click(object sender, RoutedEventArgs e)
        {
            WardenLogin warden = new WardenLogin();
            warden.Show();
            this.Close();
        }
    }
}
