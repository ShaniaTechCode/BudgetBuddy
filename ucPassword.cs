using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static BudgetBuddy.ucAccount;
using Microsoft.Data.SqlClient;

namespace BudgetBuddy
{
    public partial class ucPassword : UserControl
    {
        private CalculatorEngine calc = new CalculatorEngine();
        public ucPassword()
        {
            InitializeComponent();
        }

        private void btn_SaveChanges_Click(object sender, EventArgs e)
        {
            string current = txtBoxCurrentPass.Text;
            string newPass = txtBoxNewPass.Text;
            string confirm = txtBoxConfirmPass.Text;

            // --- validation ---
            if (!CurrentUser.IsLoggedIn)
            {
                MessageBox.Show("No user is signed in.");
                return;
            }
            if (current == "" || newPass == "" || confirm == "")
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
                return;
            }
            if (newPass == current)
            {
                MessageBox.Show("New password must be different from the current password.");
                return;
            }

            var conn = new Conecction().GetSqlConnection();
            try
            {
                conn.Open();

                // 1. check the current password against the stored hash
                string storedHash;
                using (var getCmd = new SqlCommand(
                    "SELECT CAST([Password] AS VARCHAR(255)) FROM UserInfoTable WHERE UserID = @id", conn))
                {
                    getCmd.Parameters.Add("@id", SqlDbType.Int).Value = CurrentUser.UserID;
                    object result = getCmd.ExecuteScalar();
                    if (result == null)
                    {
                        MessageBox.Show("Account not found.");
                        return;
                    }
                    storedHash = result.ToString();
                }

                if (storedHash != frmLogin.HashPassword(current))
                {
                    MessageBox.Show("Current password is incorrect.");
                    txtBoxCurrentPass.Focus();
                    return;
                }

                // 2. save the new hashed password
                using (var updCmd = new SqlCommand(
                    "UPDATE UserInfoTable SET [Password] = @pass WHERE UserID = @id", conn))
                {
                    updCmd.Parameters.Add("@pass", SqlDbType.VarChar, 255).Value = frmLogin.HashPassword(newPass);
                    updCmd.Parameters.Add("@id", SqlDbType.Int).Value = CurrentUser.UserID;

                    if (updCmd.ExecuteNonQuery() == 1)
                    {
                        MessageBox.Show("Password changed successfully.");
                        txtBoxCurrentPass.Clear();
                        txtBoxNewPass.Clear();
                        txtBoxConfirmPass.Clear();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not change password: " + ex.Message);
            }
            finally
            {
                if (conn.State == ConnectionState.Open) conn.Close();
            }
        }

        private void pnlChangePassword_Paint(object sender, PaintEventArgs e)
        {

        }

        private void ucPassword_Load(object sender, EventArgs e)
        {
            if (!CurrentUser.IsLoggedIn)
                btn_SaveChanges.Enabled = false;
        }
    }
}
