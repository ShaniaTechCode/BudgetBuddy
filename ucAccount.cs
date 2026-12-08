using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BudgetBuddy
{
    public partial class ucAccount : UserControl
    {
        private Conecction conecction = new Conecction();
        public ucAccount()
        {
            InitializeComponent();
        }

        private void ucAccount_Load(object sender, EventArgs e)
        {
            LoadAccount();
            SetEditMode(false);
        }

        private void LoadAccount()
        {
            if (!CurrentUser.IsLoggedIn)
            {
                txtBoxFullName.Text = txtBoxEmail_PhoneNumber.Text = txtBoxUsername.Text = "";
                btnEdit.Enabled = btnSaveChanges.Enabled = false;
                return;
            }

            txtBoxFullName.Text = CurrentUser.FullName;
            txtBoxEmail_PhoneNumber.Text = CurrentUser.Email;
            txtBoxUsername.Text = CurrentUser.Username;
        }

        private void SetEditMode(bool editing)
        {
            txtBoxFullName.ReadOnly = !editing;
            txtBoxEmail_PhoneNumber.ReadOnly = !editing;
            txtBoxUsername.ReadOnly = !editing;
            btnSaveChanges.Enabled = editing && CurrentUser.IsLoggedIn;
        }

        private void btnSaveChanges_Click(object sender, EventArgs e)
        {
            string fullName = txtBoxFullName.Text.Trim();
            string email = txtBoxEmail_PhoneNumber.Text.Trim();
            string username = txtBoxUsername.Text.Trim();

            // --- validation ---
            if (fullName == "" || email == "" || username == "")
            {
                MessageBox.Show("Please fill in all fields.");
                return;
            }
            if (!IsValidEmail(email))
            {
                MessageBox.Show("Please enter a valid email address.");
                return;
            }

            var conn = new Conecction().GetSqlConnection();
            try
            {
                conn.Open();

                // email/username already used by someone else?
                using (var check = new SqlCommand(
                    @"SELECT COUNT(*) FROM dbo.UserInfoTable
                      WHERE UserID <> @id AND (Email = @email OR Username = @username)", conn))
                {
                    check.Parameters.AddWithValue("@id", CurrentUser.UserID);
                    check.Parameters.AddWithValue("@email", email);
                    check.Parameters.AddWithValue("@username", username);

                    if ((int)check.ExecuteScalar() > 0)
                    {
                        MessageBox.Show("That email or username is already taken.");
                        return;
                    }
                }

                // update
                using (var cmd = new SqlCommand(
                    @"UPDATE dbo.UserInfoTable
                      SET FullName = @fullName, Email = @email, Username = @username
                      WHERE UserID = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@fullName", fullName);
                    cmd.Parameters.AddWithValue("@email", email);
                    cmd.Parameters.AddWithValue("@username", username);
                    cmd.Parameters.AddWithValue("@id", CurrentUser.UserID);

                    if (cmd.ExecuteNonQuery() == 1)
                    {
                        // keep the session in sync
                        CurrentUser.FullName = fullName;
                        CurrentUser.Email = email;
                        CurrentUser.Username = username;

                        MessageBox.Show("Account updated successfully.");
                        SetEditMode(false);
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                MessageBox.Show("That email is already registered.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save changes: " + ex.Message);
            }
            finally
            {
                if (conn.State == ConnectionState.Open) conn.Close();
            }
        }

        private bool IsValidEmail(string email)
        {
            try { return new MailAddress(email).Address == email; }
            catch { return false; }
        }
        public static class CurrentUser
        {
            public static int UserID { get; set; }
            public static string Username { get; set; }
            public static string Email { get; set; }
            public static string FullName { get; set; }

            public static bool IsLoggedIn => UserID > 0;

            public static void Clear()
            {
                UserID = 0; Username = null; Email = null; FullName = null;
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            SetEditMode(true);
            txtBoxFullName.Focus();
        }

    }
}
