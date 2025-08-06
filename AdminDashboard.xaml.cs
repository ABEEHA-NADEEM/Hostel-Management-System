using System.Windows;
using System.Windows.Controls;
using System.Data;
using MySql.Data.MySqlClient;

namespace HostelManagement
{
    public partial class AdminDashboard : Window
    {
        private string connectionString = "server=localhost;user=root;password=12345;database=hostel_management;";

        public AdminDashboard()
        {
            InitializeComponent();
            LoadRoomApplications();
            RecalculateAllRoomOccupancies(false); // Initialize with correct occupancy data
            LoadComplaints();
        }

        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            MainWindow mainWindow = new MainWindow();
            mainWindow.Show();
            this.Close();
        }

        private void dataGridHostel_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Selection change handling
        }

        private void btnStudentDetail_Click(object sender, RoutedEventArgs e)
        {
            string query = @"SELECT id, name, email, created_at AS 'Registration Date'
                          FROM students ORDER BY created_at DESC";

            DataTable dt = GetData(query);
            dataGridHostel.ItemsSource = dt.DefaultView;
        }

        private void btnViewApplication_Click(object sender, RoutedEventArgs e)
        {
            LoadRoomApplications();
        }

        private void LoadRoomApplications()
        {
            string query = @"SELECT 
                    ra.id AS 'App ID',
                    s.name AS 'Student Name',
                    s.id AS 'student_id',
                    ra.full_name AS 'Full Name',
                    ra.is_approved AS 'Status',
                    f.id AS 'Voucher ID',
                    f.amount AS 'Fee Amount',
                    f.payment_verified AS 'Payment Verified',
                    pc.payment_token AS 'Payment Token',
                    pc.payment_status AS 'Payment Status',
                    r.room_number AS 'Room Number',
                    ra.applied_on AS 'Applied On'
                FROM room_applications ra
                JOIN students s ON ra.student_id = s.id
                LEFT JOIN rooms r ON ra.room_id = r.id
                LEFT JOIN fee_vouchers f ON f.application_id = ra.id
                LEFT JOIN payment_confirmations pc ON pc.voucher_id = f.id
                ORDER BY ra.applied_on DESC";

            DataTable dt = GetData(query);
            dataGridHostel.ItemsSource = dt.DefaultView;
        }

        private DataTable GetData(string query)
        {
            DataTable dt = new DataTable();
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                try
                {
                    conn.Open();
                    MySqlDataAdapter adapter = new MySqlDataAdapter(query, conn);
                    adapter.Fill(dt);
                }
                catch (MySqlException ex)
                {
                    MessageBox.Show("Database error: " + ex.Message, "Error",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return dt;
        }

        private void btnApproveApplication_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridHostel.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dataGridHostel.SelectedItem;
                int applicationId = Convert.ToInt32(row["App ID"]);
                int studentId = Convert.ToInt32(row["student_id"]);

                try
                {
                    using (MySqlConnection conn = new MySqlConnection(connectionString))
                    {
                        conn.Open();

                        // 1. Approve the application
                        string updateAppQuery = @"UPDATE room_applications 
                                       SET is_approved = 'Approved' 
                                       WHERE id = @ApplicationId";
                        MySqlCommand updateAppCmd = new MySqlCommand(updateAppQuery, conn);
                        updateAppCmd.Parameters.AddWithValue("@ApplicationId", applicationId);
                        updateAppCmd.ExecuteNonQuery();

                        // 2. Generate fee voucher
                        string voucherQuery = @"INSERT INTO fee_vouchers 
                                    (application_id, student_id, amount, due_date)
                                    VALUES (@ApplicationId, @StudentId, 5000, DATE_ADD(NOW(), INTERVAL 7 DAY))";

                        MySqlCommand voucherCmd = new MySqlCommand(voucherQuery, conn);
                        voucherCmd.Parameters.AddWithValue("@ApplicationId", applicationId);
                        voucherCmd.Parameters.AddWithValue("@StudentId", studentId);
                        voucherCmd.ExecuteNonQuery();

                        MessageBox.Show($"Application {applicationId} approved. Fee voucher generated!");
                        LoadRoomApplications();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error approving application: {ex.Message}");
                }
            }
        }

        private void btnVerifyPayment_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridHostel.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dataGridHostel.SelectedItem;
                int applicationId = Convert.ToInt32(row["App ID"]);
                int voucherId = Convert.ToInt32(row["Voucher ID"]);
                string paymentToken = row["Payment Token"].ToString();

                try
                {
                    using (MySqlConnection conn = new MySqlConnection(connectionString))
                    {
                        conn.Open();

                        // 1. Verify payment token exists
                        string verifyQuery = @"SELECT COUNT(*) FROM payment_confirmations 
                                    WHERE voucher_id = @VoucherId 
                                    AND payment_token = @PaymentToken";

                        MySqlCommand verifyCmd = new MySqlCommand(verifyQuery, conn);
                        verifyCmd.Parameters.AddWithValue("@VoucherId", voucherId);
                        verifyCmd.Parameters.AddWithValue("@PaymentToken", paymentToken);
                        int tokenExists = Convert.ToInt32(verifyCmd.ExecuteScalar());

                        if (tokenExists > 0)
                        {
                            // 2. Update payment confirmation
                            string updatePaymentQuery = @"UPDATE payment_confirmations 
                                              SET payment_status = 'Confirmed',
                                                  confirmed_by = @AdminId,
                                                  confirmed_at = NOW()
                                              WHERE voucher_id = @VoucherId";

                            MySqlCommand updatePaymentCmd = new MySqlCommand(updatePaymentQuery, conn);
                            updatePaymentCmd.Parameters.AddWithValue("@VoucherId", voucherId);
                            updatePaymentCmd.Parameters.AddWithValue("@AdminId", 1); // Admin ID
                            updatePaymentCmd.ExecuteNonQuery();

                            // 3. Mark voucher as payment verified
                            string updateVoucherQuery = @"UPDATE fee_vouchers 
                                              SET payment_verified = TRUE
                                              WHERE id = @VoucherId";
                            MySqlCommand updateVoucherCmd = new MySqlCommand(updateVoucherQuery, conn);
                            updateVoucherCmd.Parameters.AddWithValue("@VoucherId", voucherId);
                            updateVoucherCmd.ExecuteNonQuery();

                            // 4. Assign room to student
                            string assignRoomQuery = @"UPDATE room_applications 
                                           SET is_approved = 'PaymentVerified'
                                           WHERE id = @ApplicationId";
                            MySqlCommand assignRoomCmd = new MySqlCommand(assignRoomQuery, conn);
                            assignRoomCmd.Parameters.AddWithValue("@ApplicationId", applicationId);
                            assignRoomCmd.ExecuteNonQuery();

                            // 5. Update room occupancy
                            string updateOccupancyQuery = @"UPDATE rooms r
                                                JOIN room_applications ra ON r.id = ra.room_id
                                                SET r.current_occupancy = r.current_occupancy + 1,
                                                    r.is_full = (r.current_occupancy + 1) >= r.capacity
                                                WHERE ra.id = @ApplicationId";
                            MySqlCommand updateOccupancyCmd = new MySqlCommand(updateOccupancyQuery, conn);
                            updateOccupancyCmd.Parameters.AddWithValue("@ApplicationId", applicationId);
                            updateOccupancyCmd.ExecuteNonQuery();

                            MessageBox.Show("Payment verified and room assigned successfully!");
                            LoadRoomApplications();
                        }
                        else
                        {
                            MessageBox.Show("Invalid payment token");
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error verifying payment: {ex.Message}");
                }
            }
        }

        private void btnDeleteApplication_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridHostel.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dataGridHostel.SelectedItem;
                int applicationId = Convert.ToInt32(row["App ID"]);

                MessageBoxResult result = MessageBox.Show(
                    "Are you sure you want to delete this application and all related records?",
                    "Confirm Delete",
                    MessageBoxButton.YesNo);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (MySqlConnection conn = new MySqlConnection(connectionString))
                        {
                            conn.Open();

                            using (MySqlTransaction transaction = conn.BeginTransaction())
                            {
                                try
                                {
                                    // Get room_id first
                                    string getRoomQuery = "SELECT room_id FROM room_applications WHERE id = @ApplicationId";
                                    MySqlCommand getRoomCmd = new MySqlCommand(getRoomQuery, conn, transaction);
                                    getRoomCmd.Parameters.AddWithValue("@ApplicationId", applicationId);
                                    object roomIdObj = getRoomCmd.ExecuteScalar();

                                    // 1. Delete payment confirmations
                                    string deletePaymentsQuery = @"DELETE pc FROM payment_confirmations pc
                                                                JOIN fee_vouchers f ON pc.voucher_id = f.id
                                                                WHERE f.application_id = @ApplicationId";
                                    MySqlCommand deletePaymentsCmd = new MySqlCommand(deletePaymentsQuery, conn, transaction);
                                    deletePaymentsCmd.Parameters.AddWithValue("@ApplicationId", applicationId);
                                    deletePaymentsCmd.ExecuteNonQuery();

                                    // 2. Delete fee vouchers
                                    string deleteVouchersQuery = "DELETE FROM fee_vouchers WHERE application_id = @ApplicationId";
                                    MySqlCommand deleteVouchersCmd = new MySqlCommand(deleteVouchersQuery, conn, transaction);
                                    deleteVouchersCmd.Parameters.AddWithValue("@ApplicationId", applicationId);
                                    deleteVouchersCmd.ExecuteNonQuery();

                                    // 3. Delete application
                                    string deleteAppQuery = "DELETE FROM room_applications WHERE id = @ApplicationId";
                                    MySqlCommand deleteAppCmd = new MySqlCommand(deleteAppQuery, conn, transaction);
                                    deleteAppCmd.Parameters.AddWithValue("@ApplicationId", applicationId);
                                    deleteAppCmd.ExecuteNonQuery();

                                    // 4. Update room occupancy if this application had a room
                                    if (roomIdObj != null && roomIdObj != DBNull.Value)
                                    {
                                        int roomId = Convert.ToInt32(roomIdObj);
                                        string updateRoomQuery = @"UPDATE rooms 
                                                                SET current_occupancy = GREATEST(0, current_occupancy - 1),
                                                                is_full = (current_occupancy - 1) >= capacity
                                                                WHERE id = @RoomId";
                                        MySqlCommand updateCmd = new MySqlCommand(updateRoomQuery, conn, transaction);
                                        updateCmd.Parameters.AddWithValue("@RoomId", roomId);
                                        updateCmd.ExecuteNonQuery();
                                    }

                                    transaction.Commit();
                                    MessageBox.Show("Application deleted and room occupancy updated!");
                                    LoadRoomApplications();
                                }
                                catch (Exception ex)
                                {
                                    transaction.Rollback();
                                    MessageBox.Show($"Error deleting application: {ex.Message}");
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Database connection error: {ex.Message}");
                    }
                }
            }
        }

        private void RecalculateAllRoomOccupancies(bool showMessage = true)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"UPDATE rooms r
                                  SET current_occupancy = (
                                      SELECT COUNT(*) 
                                      FROM room_applications ra 
                                      WHERE ra.room_id = r.id 
                                      AND ra.is_approved = 'PaymentVerified'
                                  ),
                                  is_full = (current_occupancy >= capacity)";

                    MySqlCommand cmd = new MySqlCommand(query, conn);
                    cmd.ExecuteNonQuery();

                    if (showMessage)
                    {
                        MessageBox.Show("Room occupancies recalculated successfully!");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error recalculating occupancies: {ex.Message}");
            }
        }

        private void btnRecalculateOccupancy_Click(object sender, RoutedEventArgs e)
        {
            RecalculateAllRoomOccupancies();
            LoadRoomsData(); // Load and display rooms data after recalculation
        }

        private void LoadRoomsData()
        {
            string query = @"SELECT 
                        id AS 'Room ID',
                        room_number AS 'Room Number',
                        capacity AS 'Capacity',
                        current_occupancy AS 'Current Occupancy',
                        is_full AS 'Is Full',
                        created_at AS 'Created On'
                    FROM rooms
                    ORDER BY room_number";

            DataTable dt = GetData(query);
            dataGridHostel.ItemsSource = dt.DefaultView;
        }

        private void btnViewRooms_Click(object sender, RoutedEventArgs e)
        {
            LoadRoomsData();
        }

        // Add these methods to the AdminDashboard class
        private void LoadMessSubscriptions()
        {
            string query = @"SELECT 
        ms.id AS 'Subscription ID',
        s.name AS 'Student Name',
        s.id AS 'student_id',
        mp.name AS 'Plan Name',
        mp.price AS 'Plan Price',
        ms.start_date AS 'Start Date',
        ms.end_date AS 'End Date',
        ms.total_amount AS 'Total Amount',
        ms.is_approved AS 'Is Approved',
        ms.payment_verified AS 'Payment Verified',
        mpay.payment_token AS 'Payment Token',
        mpay.payment_status AS 'Payment Status',
        ms.applied_at AS 'Applied On'
    FROM mess_subscriptions ms
    JOIN students s ON ms.student_id = s.id
    JOIN mess_plans mp ON ms.plan_id = mp.id
    LEFT JOIN mess_payments mpay ON ms.id = mpay.subscription_id
    ORDER BY ms.applied_at DESC";

            DataTable dt = GetData(query);
            dataGridHostel.ItemsSource = dt.DefaultView;
        }
        private void btnViewMessSubscriptions_Click(object sender, RoutedEventArgs e)
        {
            LoadMessSubscriptions();
        }

        private void btnApproveMessSubscription_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridHostel.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dataGridHostel.SelectedItem;
                int subscriptionId = Convert.ToInt32(row["Subscription ID"]);
                int studentId = Convert.ToInt32(row["student_id"]);

                try
                {
                    using (MySqlConnection conn = new MySqlConnection(connectionString))
                    {
                        conn.Open();

                        string updateQuery = @"UPDATE mess_subscriptions 
                            SET is_approved = TRUE 
                            WHERE id = @SubscriptionId";

                        MySqlCommand cmd = new MySqlCommand(updateQuery, conn);
                        cmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
                        cmd.ExecuteNonQuery();

                        MessageBox.Show($"Mess subscription {subscriptionId} approved!");
                        LoadMessSubscriptions();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error approving mess subscription: {ex.Message}");
                }
            }
        }
        // Add this method to AdminDashboard class
        private void LoadComplaints()
        {
            string query = @"SELECT 
        c.id, 
        s.name AS student_name,
        s.id AS student_id,
        c.title, 
        c.description, 
        c.category,
        c.status,
        c.created_at,
        c.resolved_at,
        c.resolution_notes
    FROM complaints c
    JOIN students s ON c.student_id = s.id
    ORDER BY c.status, c.created_at DESC";

            DataTable dt = GetData(query);
            dataGridHostel.ItemsSource = dt.DefaultView;
        }

        // Add this button handler
        private void btnViewComplaints_Click(object sender, RoutedEventArgs e)
        {
            LoadComplaints();
        }

        private void btnVerifyMessPayment_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridHostel.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dataGridHostel.SelectedItem;
                int subscriptionId = Convert.ToInt32(row["Subscription ID"]);
                string paymentToken = row["Payment Token"].ToString();

                try
                {
                    using (MySqlConnection conn = new MySqlConnection(connectionString))
                    {
                        conn.Open();

                        // Verify payment token
                        string verifyQuery = @"SELECT COUNT(*) FROM mess_payments 
                            WHERE subscription_id = @SubscriptionId 
                            AND payment_token = @PaymentToken";

                        MySqlCommand verifyCmd = new MySqlCommand(verifyQuery, conn);
                        verifyCmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
                        verifyCmd.Parameters.AddWithValue("@PaymentToken", paymentToken);
                        int tokenExists = Convert.ToInt32(verifyCmd.ExecuteScalar());

                        if (tokenExists > 0)
                        {
                            // Update payment status
                            string updatePaymentQuery = @"UPDATE mess_payments 
                                SET payment_status = 'Confirmed',
                                    confirmed_by = @AdminId,
                                    confirmed_at = NOW()
                                WHERE subscription_id = @SubscriptionId
                                AND payment_token = @PaymentToken";

                            MySqlCommand updatePaymentCmd = new MySqlCommand(updatePaymentQuery, conn);
                            updatePaymentCmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
                            updatePaymentCmd.Parameters.AddWithValue("@PaymentToken", paymentToken);
                            updatePaymentCmd.Parameters.AddWithValue("@AdminId", 1); // Admin ID
                            updatePaymentCmd.ExecuteNonQuery();

                            // Mark subscription as payment verified
                            string updateSubQuery = @"UPDATE mess_subscriptions 
                                SET payment_verified = TRUE
                                WHERE id = @SubscriptionId";

                            MySqlCommand updateSubCmd = new MySqlCommand(updateSubQuery, conn);
                            updateSubCmd.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
                            updateSubCmd.ExecuteNonQuery();

                            MessageBox.Show("Mess payment verified successfully!");
                            LoadMessSubscriptions();
                        }
                        else
                        {
                            MessageBox.Show("Invalid payment token");
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error verifying mess payment: {ex.Message}");
                }
            }
        }

    }
}