using System;
using System.Data;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace BudgetBuddy
{
    public partial class frmForgotPassword : Form
    {
        public frmForgotPassword()
        {
            InitializeComponent();
        }


        // UPDATE PASS button
        private void btnRetrievePass_Click(object sender, EventArgs e)
        {
            string username = txtBoxUsername.Text.Trim();
            string fullName = txtBoxFullName.Text.Trim();
            string newPass = txtBoxPass1.Text;
            string confirm = txtconfirmnewPassword1.Text;

            // --- 1. check the inputs first ---
            if (username == "" || fullName == "" || newPass == "" || confirm == "")
            {
                MessageBox.Show("Please fill in all fields.");
                return;
            }
            if (newPass.Length < 6)
            {
                MessageBox.Show("New password must be at least 6 characters.");
                return;
            }
            if (newPass != confirm)
            {
                MessageBox.Show("New password and confirm password do not match.");
                txtconfirmnewPassword1.Focus();
                return;
            }

            var conn = new Conecction().GetSqlConnection();
            try
            {
                conn.Open();

                // --- 2. do username AND full name match an account? ---
                int userId;
                using (var find = new SqlCommand(
                    @"SELECT UserID FROM UserInfoTable
                      WHERE CAST(Username AS VARCHAR(100)) = @username
                        AND CAST(FullName AS VARCHAR(200)) = @fullName", conn))
                {
                    find.Parameters.Add("@username", SqlDbType.VarChar, 100).Value = username;
                    find.Parameters.Add("@fullName", SqlDbType.VarChar, 200).Value = fullName;

                    object result = find.ExecuteScalar();
                    if (result == null)
                    {
                        MessageBox.Show("Username and full name do not match any account.");
                        return;
                    }
                    userId = (int)result;
                }

                // --- 3. replace the old password with the new one (hashed) ---
                using (var upd = new SqlCommand(
                    "UPDATE UserInfoTable SET [Password] = @pass WHERE UserID = @id", conn))
                {
                    upd.Parameters.Add("@pass", SqlDbType.VarChar, 255).Value = frmLogin.HashPassword(newPass);
                    upd.Parameters.Add("@id", SqlDbType.Int).Value = userId;

                    int rows = upd.ExecuteNonQuery();

                    if (rows == 1)
                    {
                        MessageBox.Show("Password is updated.", "Success",
                                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                        new frmLogin().Show();
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Password was not updated. Rows affected: " + rows);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not update password: " + ex.Message);
            }
            finally
            {
                if (conn.State == ConnectionState.Open) conn.Close();
            }
        }

        private void lblBackToLogin_Click_1(object sender, EventArgs e)
        {
            new frmLogin().Show();
            this.Close();
        }
    }
}