using System.Windows;

namespace HostelManagement
{
    public partial class WardenLogin : Window
    {
        public WardenLogin()
        {
            InitializeComponent();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text;
            string password = txtPassword.Password;

            if (AuthenticateWarden(username, password))
            {
                // Open WardenDashboard and close this window
                WardenDashboard wardenDashboard = new WardenDashboard();
                wardenDashboard.Show();
                this.Close();
            }
            else
            {
                MessageBox.Show("Invalid Warden credentials!", "Login Failed",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private bool AuthenticateWarden(string username, string password)
        {
            // Simple hardcoded authentication (replace with database check if needed)
            if (username == "warden" && password == "warden123")
            {
                return true;
            }

            // Optional: Database authentication
            /*
            try
            {
                using (var connection = new MySqlConnection(ConnectionString))
                {
                    connection.Open();
                    string query = "SELECT COUNT(*) FROM wardens WHERE username=@username AND password=@password";
                    var cmd = new MySqlCommand(query, connection);
                    cmd.Parameters.AddWithValue("@username", username);
                    cmd.Parameters.AddWithValue("@password", password);
                    int count = Convert.ToInt32(cmd.ExecuteScalar());
                    return count > 0;
                }
            }
            catch
            {
                return false;
            }
            */

            return false;
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            MainWindow mainWindow = new MainWindow();
            mainWindow.Show();
            this.Close();
        }
    }
}