using System;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;
using Org.BouncyCastle.Asn1.Cmp;

namespace HostelManagement
{
    public partial class WardenDashboard : Window
    {
        private const string ConnectionString = "server=localhost;user=root;password=12345;database=hostel_management;";

        public WardenDashboard()
        {
            InitializeComponent();
            InitializeStatusComboBox();
            LoadComplaints();
        }

        private void InitializeStatusComboBox()
        {
            cmbStatus.Items.Clear();
            cmbStatus.Items.Add(new ComboBoxItem() { Content = "Pending" });
            cmbStatus.Items.Add(new ComboBoxItem() { Content = "In Progress" });
            cmbStatus.Items.Add(new ComboBoxItem() { Content = "Resolved" });
            cmbStatus.Items.Add(new ComboBoxItem() { Content = "Rejected" });
            cmbStatus.SelectedIndex = 0;
        }

        private DataTable GetComplaintsData()
        {
            DataTable dt = new DataTable();
            try
            {
                using (MySqlConnection conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    string query = @"SELECT 
                        c.id, 
                        s.name AS student_name,
                        c.title, 
                        c.description, 
                        c.category,
                        c.status,
                        DATE_FORMAT(c.created_at, '%Y-%m-%d %H:%i') as created_at,
                        IFNULL(DATE_FORMAT(c.resolved_at, '%Y-%m-%d %H:%i'), '') as resolved_at,
                        c.resolution_notes
                    FROM complaints c
                    JOIN students s ON c.student_id = s.id
                    ORDER BY 
                        CASE c.status
                            WHEN 'Pending' THEN 1
                            WHEN 'In Progress' THEN 2
                            WHEN 'Resolved' THEN 3
                            WHEN 'Rejected' THEN 4
                            ELSE 5
                        END,
                        c.created_at DESC";

                    MySqlDataAdapter adapter = new MySqlDataAdapter(query, conn);
                    adapter.Fill(dt);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Database error: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return dt;
        }

        private void LoadComplaints()
        {
            DataTable complaintsData = GetComplaintsData();
            if (complaintsData.Rows.Count > 0)
            {
                dataGridComplaints.ItemsSource = complaintsData.DefaultView;
            }
            else
            {
                MessageBox.Show("No complaints found in the database.", "Information",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void UpdateComplaintStatus()
        {
            if (dataGridComplaints.SelectedItem == null)
            {
                MessageBox.Show("Please select a complaint first.", "Warning",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DataRowView row = (DataRowView)dataGridComplaints.SelectedItem;
            int complaintId = Convert.ToInt32(row["id"]);

            if (cmbStatus.SelectedItem == null)
            {
                MessageBox.Show("Please select a status.", "Warning",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string newStatus = ((ComboBoxItem)cmbStatus.SelectedItem).Content.ToString();
            string notes = txtResolutionNotes.Text;

            try
            {
                using (MySqlConnection conn = new MySqlConnection(ConnectionString))
                {
                    conn.Open();
                    string query = @"UPDATE complaints 
                                  SET status = @Status,
                                      resolution_notes = @Notes,
                                      resolved_at = IF(@Status = 'Resolved', NOW(), NULL)
                                  WHERE id = @ComplaintId";

                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Status", newStatus);
                    cmd.Parameters.AddWithValue("@Notes", notes);
                    cmd.Parameters.AddWithValue("@ComplaintId", complaintId);

                    int affectedRows = cmd.ExecuteNonQuery();

                    if (affectedRows > 0)
                    {
                        MessageBox.Show("Complaint status updated successfully!", "Success",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadComplaints();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating complaint: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void dataGridComplaints_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dataGridComplaints.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dataGridComplaints.SelectedItem;
                string status = row["status"].ToString();

                // Find matching status in ComboBox
                foreach (ComboBoxItem item in cmbStatus.Items)
                {
                    if (item.Content.ToString() == status)
                    {
                        cmbStatus.SelectedItem = item;
                        break;
                    }
                }

                txtResolutionNotes.Text = row["resolution_notes"]?.ToString() ?? "";
            }
        }

        private void btnUpdateStatus_Click(object sender, RoutedEventArgs e)
        {
            UpdateComplaintStatus();
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            MainWindow loginWindow = new MainWindow();
            loginWindow.Show();
            this.Close();
        }
    }
}