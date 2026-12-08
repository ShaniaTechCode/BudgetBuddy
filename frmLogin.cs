using Microsoft.IdentityModel.Protocols;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

using System.Data.SqlClient;

namespace BudgetBuddy
{
    public partial class frmLogin : Form
    {
        private Conecction conecction = new Conecction();
        public frmLogin()
        {
            InitializeComponent();
            txtBoxPass.UseSystemPasswordChar = true;
        }

        private void frmLogin_Load(object sender, EventArgs e)
        {

        }

        private void lblLoginToContinue_Click(object sender, EventArgs e)
        {

        }

        // internal (was private) so frmCreateAccount can reuse it when saving a new password
        internal static string HashPassword(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(bytes);
            }
        }

        private bool ValidateLogin(string username, string password)
        {
            // Uses the same connection as frmCreateAccount (Conecction.cs)
            // The box accepts the email/phone number OR the username.
            // CAST is needed because the columns are TEXT, which can't be compared with "=".
            const string query =
                @"SELECT CAST(Password AS VARCHAR(255))
                  FROM UserInfoTable
                  WHERE CAST(Email AS VARCHAR(255)) = @username
                     OR CAST(Username AS VARCHAR(255)) = @username";

            using (Microsoft.Data.SqlClient.SqlConnection conn = conecction.GetSqlConnection())
            using (Microsoft.Data.SqlClient.SqlCommand cmd = new Microsoft.Data.SqlClient.SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@username", SqlDbType.VarChar, 255).Value = username;
                conn.Open();

                object result = cmd.ExecuteScalar();
                if (result == null) return false;

                string storedHash = result.ToString();
                return storedHash == HashPassword(password);
            }
        }

        private void btnLogIn_Click(object sender, EventArgs e)
        {
            string username = txtBoxEmail_PhoneNumber.Text.Trim();
            string password = txtBoxPass.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please enter your username and password.", "Login",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (ValidateLogin(username, password))
                {
                    MessageBox.Show("Login successful!", "Login",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    frmDashboard dashboard = new frmDashboard();
                    dashboard.Show();
                    this.Hide();
                }
                else
                {
                    MessageBox.Show("Invalid username or password.", "Login failed",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    txtBoxPass.Clear();
                    txtBoxPass.Focus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error logging in: " + ex.Message);
            }
        }
    }
}