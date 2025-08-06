using System.Windows;
using MySql.Data.MySqlClient;

namespace HostelManagement
{
    public partial class StudentRegister : Window
    {
        public StudentRegister()
        {
            InitializeComponent();
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            string name = txtName.Text;
            string email = txtEmail.Text;
            string password = txtPassword.Password;

            string connStr = "server=localhost;user=root;password=12345;database=hostel_management;";

            MySqlConnection conn = new MySqlConnection(connStr);

            try
            {
                conn.Open();
                string query = "INSERT INTO students (name, email, password) VALUES (@Name, @Email, @Password)";
                MySqlCommand cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Name", name);
                cmd.Parameters.AddWithValue("@Email", email);
                cmd.Parameters.AddWithValue("@Password", password);

                cmd.ExecuteNonQuery();
                MessageBox.Show("Registration successful!");

                conn.Close();

                // After registration, go back to login
                StudentLogin loginWindow = new StudentLogin();
                loginWindow.Show();
                this.Close();
            }
            catch (MySqlException ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            StudentLogin loginWindow = new StudentLogin();
            loginWindow.Show();
            this.Close();
        }
    }
}