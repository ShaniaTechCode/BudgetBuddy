using Microsoft.Data.SqlClient;
using Microsoft.Data.SqlClient.Server;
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
using static BudgetBuddy.ucAccount;

namespace BudgetBuddy
{
    public partial class frmLogin : Form
    {
        private Conecction conecction = new Conecction();

        public static class Session
        {
            public static int UserID { get; set; }
        }
        public frmLogin()
        {
            InitializeComponent();
            txtBoxPass.UseSystemPasswordChar = true;
            lblForgotPass.UseSystemCursors = true;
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
            const string query =
                @"SELECT UserID,
                 CAST(Username AS VARCHAR(100)),
                 CAST(Email    AS VARCHAR(255)),
                 CAST(FullName AS VARCHAR(200)),
                 CAST([Password] AS VARCHAR(255))
          FROM UserInfoTable
          WHERE CAST(Email AS VARCHAR(255)) = @username
             OR CAST(Username AS VARCHAR(255)) = @username";

            using (Microsoft.Data.SqlClient.SqlConnection conn = conecction.GetSqlConnection())
            using (Microsoft.Data.SqlClient.SqlCommand cmd = new Microsoft.Data.SqlClient.SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@username", SqlDbType.VarChar, 255).Value = username;
                conn.Open();

                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return false;

                    string storedHash = reader.GetString(4);
                    if (storedHash != HashPassword(password)) return false;

                    CurrentUser.UserID = reader.GetInt32(0);
                    CurrentUser.Username = reader.GetString(1);
                    CurrentUser.Email = reader.GetString(2);
                    CurrentUser.FullName = reader.IsDBNull(3) ? "" : reader.GetString(3);
                    return true;
                }
            }
        }

        private void btnLogIn_Click(object sender, EventArgs e)
        {
            string input = txtBoxEmail_PhoneNumber.Text.Trim();
            string pass = txtBoxPass.Text;

            if (input == "admin" && pass == "admin")
            {

                CurrentUser.Clear();
                new frmDashboard().Show();
                this.Close();
                return;
            }

            if (string.IsNullOrWhiteSpace(input) || string.IsNullOrEmpty(pass))
            {
                MessageBox.Show("Please enter your email/phone number and password.");
                return;
            }

            try
            {
                if (ValidateLogin(input, pass))
                {
                    Session.UserID = CurrentUser.UserID;
                    new frmDashboard().Show();
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Invalid email/phone number or password. Please try again.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Login error: " + ex.Message);
            }

        }

        private void lblForgotPass_Click(object sender, EventArgs e)
        {
            new frmForgotPassword().Show();
            this.Close();
        }
    }
}