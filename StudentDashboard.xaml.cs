using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;

namespace HostelManagement
{
    public partial class StudentDashboard : Window
    {
        private int studentId;
        private string connectionString = "server=localhost;user=root;password=12345;database=hostel_management;";

        public StudentDashboard(int id)
        {
            InitializeComponent();
            studentId = id;
            LoadStudentInfo();
            CheckRoomApplicationStatus();
            LoadVoucherInfo();
            LoadMessPlans();
            CheckMessSubscriptionStatus();
            InitializeComplaintCategories();
            LoadComplaints(); // Load complaints when window opens
        }

        private void LoadStudentInfo()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT name, email FROM students WHERE id = @StudentId";
                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@StudentId", studentId);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtWelcome.Text = $"Welcome, {reader["name"]}";
                            txtEmail.Text = reader["email"].ToString();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading student info: {ex.Message}");
            }
        }

        private void CheckRoomApplicationStatus()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"SELECT r.room_number, ra.is_approved 
                           FROM room_applications ra
                           LEFT JOIN rooms r ON ra.room_id = r.id
                           WHERE ra.student_id = @StudentId
                           ORDER BY ra.applied_on DESC
                           LIMIT 1";

                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@StudentId", studentId);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            btnApplyRoom.IsEnabled = false;
                            string status = reader["is_approved"].ToString();

                            if (status == "PaymentVerified")
                            {
                                txtApplicationStatus.Text = $"Room assigned: {reader["room_number"]}";
                            }
                            else if (status == "Approved")
                            {
                                txtApplicationStatus.Text = "Application approved - please pay fee";
                            }
                            else
                            {
                                txtApplicationStatus.Text = "Application pending approval";
                            }
                        }
                        else
                        {
                            btnApplyRoom.IsEnabled = true;
                            txtApplicationStatus.Text = "You haven't applied for a room yet.";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error checking application status: {ex.Message}");
            }
        }

        private void LoadVoucherInfo()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"SELECT f.id, f.amount, f.due_date, 
                            IFNULL(r.room_number, 'Not assigned') AS room_number,
                            IFNULL(a.room_type, 'Not assigned') AS room_type,
                            f.payment_verified AS voucher_status
                            FROM fee_vouchers f
                            JOIN room_applications a ON f.application_id = a.id
                            LEFT JOIN rooms r ON a.room_id = r.id
                            WHERE a.student_id = @StudentId
                            AND (a.is_approved = 'Approved' OR a.is_approved = 'PaymentVerified')
                            ORDER BY f.created_at DESC LIMIT 1";

                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@StudentId", studentId);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtVoucherId.Text = reader["id"].ToString();
                            txtAmount.Text = reader["amount"].ToString();
                            txtDueDate.Text = Convert.ToDateTime(reader["due_date"]).ToString("yyyy-MM-dd");
                            txtRoomNumber.Text = reader["room_number"].ToString();
                            txtRoomType.Text = reader["room_type"].ToString();
                            txtVoucherStatus.Text = reader["voucher_status"].ToString();

                            btnPayFee.IsEnabled = !Convert.ToBoolean(reader["voucher_status"]);
                        }
                        else
                        {
                            ClearVoucherInfo();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading voucher info: {ex.Message}");
            }
        }

        private void btnPayFee_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtVoucherId.Text))
            {
                MessageBox.Show("No voucher available for payment");
                return;
            }

            string paymentToken = Guid.NewGuid().ToString().Substring(0, 8).ToUpper();

            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string insertQuery = @"INSERT INTO payment_confirmations 
                                        (voucher_id, payment_token, payment_status)
                                        VALUES (@VoucherId, @PaymentToken, 'Pending')";

                    MySqlCommand cmd = new MySqlCommand(insertQuery, conn);
                    cmd.Parameters.AddWithValue("@VoucherId", Convert.ToInt32(txtVoucherId.Text));
                    cmd.Parameters.AddWithValue("@PaymentToken", paymentToken);
                    cmd.ExecuteNonQuery();

                    MessageBox.Show($"Payment submitted! Your token: {paymentToken}\nPlease wait for admin verification.");
                    LoadVoucherInfo();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error submitting payment: {ex.Message}");
            }
        }

        private void ClearVoucherInfo()
        {
            txtVoucherId.Text = "";
            txtAmount.Text = "";
            txtDueDate.Text = "";
            txtRoomNumber.Text = "";
            txtRoomType.Text = "";
            txtVoucherStatus.Text = "";
            btnPayFee.IsEnabled = false;
        }

        private void ApplyRoom_Click(object sender, RoutedEventArgs e)
        {
            RoomApplicationForm form = new RoomApplicationForm(studentId);
            form.Show();
            this.Close();
        }

        private void LoadMessPlans()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT id, name, description, price FROM mess_plans WHERE is_active = TRUE";
                    MySqlCommand cmd = new MySqlCommand(query, conn);

                    DataTable dt = new DataTable();
                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    adapter.Fill(dt);

                    cmbMessPlans.ItemsSource = dt.DefaultView;
                    cmbMessPlans.DisplayMemberPath = "name";
                    cmbMessPlans.SelectedValuePath = "id";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading mess plans: {ex.Message}");
            }
        }

        private void CheckMessSubscriptionStatus()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"SELECT 
                    ms.id, mp.name AS plan_name, ms.start_date, ms.end_date, 
                    ms.total_amount, ms.is_approved, ms.payment_verified,
                    mp.description AS plan_description
                FROM mess_subscriptions ms
                JOIN mess_plans mp ON ms.plan_id = mp.id
                WHERE ms.student_id = @StudentId
                ORDER BY ms.applied_at DESC
                LIMIT 1";

                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@StudentId", studentId);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            txtMessPlan.Text = reader["plan_name"] != DBNull.Value ? reader["plan_name"].ToString() : "";

                            txtMessStartDate.Text = reader["start_date"] != DBNull.Value
                                ? Convert.ToDateTime(reader["start_date"]).ToString("dd-MM-yyyy")
                                : "N/A";

                            txtMessEndDate.Text = reader["end_date"] != DBNull.Value
                                ? Convert.ToDateTime(reader["end_date"]).ToString("dd-MM-yyyy")
                                : "N/A";

                            txtMessAmount.Text = reader["total_amount"] != DBNull.Value
                                ? "Rs. " + Convert.ToDecimal(reader["total_amount"]).ToString("N0")
                                : "Rs. 0";

                            txtMessDescription.Text = reader["plan_description"] != DBNull.Value
                                ? reader["plan_description"].ToString()
                                : "";

                            bool isApproved = reader["is_approved"] != DBNull.Value && Convert.ToBoolean(reader["is_approved"]);
                            bool paymentVerified = reader["payment_verified"] != DBNull.Value && Convert.ToBoolean(reader["payment_verified"]);

                            if (paymentVerified)
                            {
                                txtMessStatus.Text = "Active Subscription (Payment Verified)";
                                btnSubscribeMess.IsEnabled = false;
                                btnPayMess.IsEnabled = false;
                            }
                            else if (isApproved)
                            {
                                txtMessStatus.Text = "Approved - Please Pay Fee";
                                btnSubscribeMess.IsEnabled = false;
                                btnPayMess.IsEnabled = true;
                            }
                            else
                            {
                                txtMessStatus.Text = "Pending Approval";
                                btnSubscribeMess.IsEnabled = false;
                                btnPayMess.IsEnabled = false;
                            }
                        }
                        else
                        {
                            txtMessPlan.Text = "No active subscription";
                            txtMessStatus.Text = "Not subscribed";
                            btnSubscribeMess.IsEnabled = true;
                            btnPayMess.IsEnabled = false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error checking mess subscription status: {ex.Message}");
            }
        }

        private void InitializeComplaintCategories()
        {
            cmbComplaintCategory.Items.Clear();
            cmbComplaintCategory.Items.Add("Maintenance");
            cmbComplaintCategory.Items.Add("Hygiene");
            cmbComplaintCategory.Items.Add("Security");
            cmbComplaintCategory.Items.Add("Noise");
            cmbComplaintCategory.Items.Add("Other");

            if (cmbComplaintCategory.Items.Count > 0)
            {
                cmbComplaintCategory.SelectedIndex = 0;
            }
        }

        private void LoadComplaints()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"SELECT 
                        DATE_FORMAT(created_at, '%Y-%m-%d') as date,
                        category,
                        title,
                        status,
                        resolution_notes
                    FROM complaints 
                    WHERE student_id = @StudentId
                    ORDER BY created_at DESC";

                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@StudentId", studentId);

                    DataTable dt = new DataTable();
                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    adapter.Fill(dt);

                    dataGridComplaints.ItemsSource = dt.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading complaints: {ex.Message}");
            }
        }

        private void btnSubmitComplaint_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtComplaintTitle.Text) ||
                string.IsNullOrWhiteSpace(txtComplaintDescription.Text))
            {
                MessageBox.Show("Please enter both title and description for your complaint");
                return;
            }

            if (cmbComplaintCategory.SelectedItem == null)
            {
                MessageBox.Show("Please select a complaint category");
                return;
            }

            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"INSERT INTO complaints 
                  (student_id, title, description, category, status)
                  VALUES (@StudentId, @Title, @Description, @Category, 'Pending')";

                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@StudentId", studentId);
                    cmd.Parameters.AddWithValue("@Title", txtComplaintTitle.Text);
                    cmd.Parameters.AddWithValue("@Description", txtComplaintDescription.Text);
                    cmd.Parameters.AddWithValue("@Category", cmbComplaintCategory.SelectedItem.ToString());

                    cmd.ExecuteNonQuery();

                    MessageBox.Show("Complaint submitted successfully!");
                    txtComplaintTitle.Clear();
                    txtComplaintDescription.Clear();
                    LoadComplaints(); // Refresh the complaints list
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error submitting complaint: {ex.Message}");
            }
        }

        private void btnSubscribeMess_Click(object sender, RoutedEventArgs e)
        {
            if (cmbMessPlans.SelectedItem == null)
            {
                MessageBox.Show("Please select a mess plan first");
                return;
            }

            if (txtVoucherStatus.Text != "True")
            {
                MessageBox.Show("You must have a verified room assignment before subscribing to mess");
                return;
            }

            int planId = (int)cmbMessPlans.SelectedValue;
            DateTime startDate = DateTime.Now;
            DateTime endDate = startDate.AddMonths(1);

            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string priceQuery = "SELECT price FROM mess_plans WHERE id = @PlanId";
                    MySqlCommand priceCmd = new MySqlCommand(priceQuery, conn);
                    priceCmd.Parameters.AddWithValue("@PlanId", planId);
                    decimal price = Convert.ToDecimal(priceCmd.ExecuteScalar());

                    string insertQuery = @"INSERT INTO mess_subscriptions 
                        (student_id, plan_id, start_date, end_date, total_amount)
                        VALUES (@StudentId, @PlanId, @StartDate, @EndDate, @TotalAmount)";

                    MySqlCommand cmd = new MySqlCommand(insertQuery, conn);
                    cmd.Parameters.AddWithValue("@StudentId", studentId);
                    cmd.Parameters.AddWithValue("@PlanId", planId);
                    cmd.Parameters.AddWithValue("@StartDate", startDate.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@EndDate", endDate.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@TotalAmount", price);
                    cmd.ExecuteNonQuery();

                    MessageBox.Show("Mess subscription applied successfully! Please wait for admin approval.");
                    CheckMessSubscriptionStatus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error applying for mess subscription: {ex.Message}");
            }
        }

        private void btnPayMess_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string subQuery = @"SELECT id, total_amount FROM mess_subscriptions 
                                WHERE student_id = @StudentId AND is_approved = TRUE 
                                AND payment_verified = FALSE ORDER BY applied_at DESC LIMIT 1";

                    MySqlCommand subCmd = new MySqlCommand(subQuery, conn);
                    subCmd.Parameters.AddWithValue("@StudentId", studentId);

                    int subscriptionId = 0;
                    decimal amount = 0;
                    using (MySqlDataReader reader = subCmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            subscriptionId = Convert.ToInt32(reader["id"]);
                            amount = Convert.ToDecimal(reader["total_amount"]);
                        }
                        else
                        {
                            MessageBox.Show("No approved subscription found for payment");
                            return;
                        }
                    }

                    string paymentToken = Guid.NewGuid().ToString().Substring(0, 8).ToUpper();

                    string insertQuery = @"INSERT INTO mess_payments 
                                   (subscription_id, payment_token, amount)
                                   VALUES (@SubscriptionId, @PaymentToken, @Amount)";

                    MySqlCommand cmd = new MySqlCommand(insertQuery, conn);
                    cmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
                    cmd.Parameters.AddWithValue("@PaymentToken", paymentToken);
                    cmd.Parameters.AddWithValue("@Amount", amount);
                    cmd.ExecuteNonQuery();

                    MessageBox.Show($"Payment submitted! Your token: {paymentToken}\nPlease wait for admin verification.");
                    CheckMessSubscriptionStatus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error processing mess payment: {ex.Message}");
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            MainWindow loginWindow = new MainWindow();
            loginWindow.Show();
            this.Close();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            CheckRoomApplicationStatus();
            LoadVoucherInfo();
            LoadMessPlans();
            CheckMessSubscriptionStatus();
            LoadComplaints(); // Refresh complaints when clicking refresh button
        }
    }
}