using System;
using System.Windows;
using MySql.Data.MySqlClient;

namespace HostelManagement
{
    public partial class RoomApplicationForm : Window
    {
        private int studentId;
        private string connectionString = "server=localhost;user=root;password=12345;database=hostel_management;";

        public RoomApplicationForm(int id)
        {
            InitializeComponent();
            studentId = id;
            LoadStudentDetails();
        }

        private void LoadStudentDetails()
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
                            txtName.Text = reader["name"].ToString();
                            txtEmail.Text = reader["email"].ToString();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading student details: {ex.Message}");
            }
        }
        private void Submit_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtFullName.Text) ||
                string.IsNullOrEmpty(txtUniversityId.Text) ||
                string.IsNullOrEmpty(txtPhoneNo.Text))
            {
                MessageBox.Show("Please fill all required fields");
                return;
            }

            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();

                    // Check if the student already has a pending application
                    string checkQuery = "SELECT COUNT(*) FROM room_applications WHERE student_id = @StudentId AND is_approved = 'Pending'\r\n";
                    MySqlCommand checkCmd = new MySqlCommand(checkQuery, conn);
                    checkCmd.Parameters.AddWithValue("@StudentId", studentId);
                    int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (count > 0)
                    {
                        MessageBox.Show("You already have a pending application");
                        return;
                    }

                    // Get an available room
                    object roomResult = null;
                    string roomQuery = @"SELECT id FROM rooms WHERE is_full = FALSE ORDER BY current_occupancy DESC LIMIT 1";
                    MySqlCommand roomCmd = new MySqlCommand(roomQuery, conn);
                    roomResult = roomCmd.ExecuteScalar();

                    // Insert the room application
                    string insertQuery = @"INSERT INTO room_applications 
                                    (student_id, room_id, room_type, is_approved,
                                    full_name, father_name, university_id, roll_no,
                                    department, semester, city, address,
                                    phone_no, cnic_no, emergency_contact_no, notes)
                                    VALUES (@StudentId, @RoomId, @RoomType, 'Pending',
                                    @FullName, @FatherName, @UniversityId, @RollNo,
                                    @Department, @Semester, @City, @Address,
                                    @PhoneNo, @CnicNo, @EmergencyContact, @Notes)";

                    MySqlCommand cmd = new MySqlCommand(insertQuery, conn);
                    cmd.Parameters.AddWithValue("@StudentId", studentId);
                    cmd.Parameters.AddWithValue("@RoomId", roomResult ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@RoomType", "triple");
                    cmd.Parameters.AddWithValue("@FullName", txtFullName.Text);
                    cmd.Parameters.AddWithValue("@FatherName", txtFatherName.Text);
                    cmd.Parameters.AddWithValue("@UniversityId", txtUniversityId.Text);
                    cmd.Parameters.AddWithValue("@RollNo", txtRollNo.Text);
                    cmd.Parameters.AddWithValue("@Department", txtDepartment.Text);
                    cmd.Parameters.AddWithValue("@Semester", txtSemester.Text);
                    cmd.Parameters.AddWithValue("@City", txtCity.Text);
                    cmd.Parameters.AddWithValue("@Address", txtAddress.Text);
                    cmd.Parameters.AddWithValue("@PhoneNo", txtPhoneNo.Text);
                    cmd.Parameters.AddWithValue("@CnicNo", txtCnicNo.Text);
                    cmd.Parameters.AddWithValue("@EmergencyContact", txtEmergencyContact.Text);
                    cmd.Parameters.AddWithValue("@Notes", txtNotes.Text);

                    cmd.ExecuteNonQuery();

                    // Update the room occupancy if a room was assigned
                    if (roomResult != null)
                    {
                        int roomId = Convert.ToInt32(roomResult);
                        string updateRoomQuery = @"UPDATE rooms 
                                           SET current_occupancy = current_occupancy + 1,
                                           is_full = (current_occupancy + 1) >= capacity
                                           WHERE id = @RoomId";
                        MySqlCommand updateCmd = new MySqlCommand(updateRoomQuery, conn);
                        updateCmd.Parameters.AddWithValue("@RoomId", roomId);
                        updateCmd.ExecuteNonQuery();
                    }

                    MessageBox.Show("Application submitted successfully!");
                    StudentDashboard studentDashboard = new StudentDashboard(studentId);
                    studentDashboard.Show();
                    this.Close();

                    
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error submitting application: {ex.Message}");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            // Navigate back to StudentDashboard
            StudentDashboard studentDashboard = new StudentDashboard(studentId);
            studentDashboard.Show();
            this.Close();
        }

    }
}