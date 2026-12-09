using Guna.UI2.WinForms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using System.Windows.Forms;
using static BudgetBuddy.ucAccount;

namespace BudgetBuddy
{
    public partial class frmCreateAccount : Form
    {
        private Conecction conecction = new Conecction();

        private bool RegisterNewAccount()
        {
            string email = txtBoxEmail_PhoneNumber.Text.Trim();
            string username = txtBoxUsername.Text.Trim();

            try
            {
                // 1. Stop here if the account already exists
                if (AccountExists(email, username, out string reason))
                {
                    MessageBox.Show(reason, "Account Already Exists",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                using (SqlConnection conn = conecction.GetSqlConnection())
                {
                    string query = @"INSERT INTO UserInfoTable
                    (UserID, Username, Email, Password,
                     FullName)
                 VALUES
                    ((SELECT ISNULL(MAX(UserID), 0) + 1 FROM UserInfoTable WITH (UPDLOCK, HOLDLOCK)),
                     @Username, @Email, @Password,
                     @FullName)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        //cmd.Parameters.Add("@BudgetName", SqlDbType.VarChar).Value =
                        //txtBudgetName.Text.Trim();

                        cmd.Parameters.Add("@Username", SqlDbType.VarChar).Value =
                            txtBoxUsername.Text;

                        cmd.Parameters.Add("@Email", SqlDbType.VarChar).Value =
                            txtBoxEmail_PhoneNumber.Text;

                        cmd.Parameters.Add("@Password", SqlDbType.VarChar).Value =
                            frmLogin.HashPassword(txtNewPassword.Text);

                        cmd.Parameters.Add("@FullName", SqlDbType.VarChar, 200).Value = txtBoxFullName.Text.Trim();



                        conn.Open();
                        cmd.ExecuteNonQuery();
                        frmLogin.Session.UserID = CurrentUser.UserID;
                    }
                }
                return true;
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                // Safety net: two people registering the same email at the same moment
                MessageBox.Show("That email/phone number is already registered.",
                    "Account Already Exists", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error in creating your account: " + ex.Message);
                return false;
            }
        }
        private bool AccountExists(string email, string username, out string reason)
        {
            reason = null;

            using (SqlConnection conn = conecction.GetSqlConnection())
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT
                    (SELECT COUNT(*) FROM UserInfoTable WHERE Email = @Email),
                    (SELECT COUNT(*) FROM UserInfoTable WHERE Username = @Username)", conn))
            {
                cmd.Parameters.Add("@Email", SqlDbType.VarChar, 255).Value = email;
                cmd.Parameters.Add("@Username", SqlDbType.VarChar, 100).Value = username;

                conn.Open();
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        if (r.GetInt32(0) > 0)
                        {
                            reason = "That email/phone number is already registered.";
                            return true;
                        }
                        if (r.GetInt32(1) > 0)
                        {
                            reason = "That username is already taken.";
                            return true;
                        }
                    }
                }
            }
            return false;
        }
        public frmCreateAccount()
        {
            InitializeComponent();
            lblLogIn.Cursor = Cursors.Hand;
            guna2HtmlLabel4.Cursor = Cursors.Hand;
            guna2HtmlLabel10.Cursor = Cursors.Hand;
            txtNewPassword.UseSystemPasswordChar = true;
            txtBoxConfirmPass.UseSystemPasswordChar = true;
        }

        private void btnLogIn_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtBoxFullName.Text) || string.IsNullOrEmpty(txtBoxEmail_PhoneNumber.Text) || string.IsNullOrEmpty(txtBoxUsername.Text) || string.IsNullOrEmpty(txtNewPassword.Text) || string.IsNullOrEmpty(txtBoxConfirmPass.Text))
            {
                MessageBox.Show("Please fill in all the required fields.", "Incomplete Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (txtNewPassword.Text != txtBoxConfirmPass.Text)
            {
                MessageBox.Show("Passwords do not match. Please try again.", "Password Mismatch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!checkBoxAgree.Checked)
            {
                MessageBox.Show("Please agree to the terms and conditions.", "Terms and Conditions", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // CHANGED: stop here if the account already exists or the insert failed
            if (!RegisterNewAccount()) return;

            DialogResult result = MessageBox.Show("Account created successfully! You can now proceed to the system.", "Account Created", MessageBoxButtons.OKCancel, MessageBoxIcon.Information);
            if (result == DialogResult.OK)
            {
                frmLogin.Session.UserID = CurrentUser.UserID;
                frmDashboard dashboard = new frmDashboard();
                dashboard.Show();
                this.Close();
            }
            if (result == DialogResult.Cancel)
            {
               this.Show();
            }
            
        }

        private void lblLogIn_Click(object sender, EventArgs e)
        {
            frmLogin login = new frmLogin();
            login.Show();
            this.Close();
        }
    }
}