using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Guna.UI2.WinForms;
using Microsoft.Data.SqlClient;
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

        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            // Must contain exactly one @, not at the start or end
            int at = email.IndexOf('@');
            if (at <= 0 || at != email.LastIndexOf('@') || at == email.Length - 1)
                return false;

            try
            {
                var addr = new MailAddress(email);
                // MailAddress accepts things like "test@localhost" or "Name <a@b.com>",
                // so make sure it's exactly the address and that the domain has a dot.
                return addr.Address == email
                    && addr.Host.Contains(".");
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private bool IsValidPhone(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return false;

            // Ignore spaces, dashes and parentheses: "0917 123-4567" -> "09171234567"
            string cleaned = Regex.Replace(input, @"[\s\-\(\)]", "");

            // Optional leading +, then 7 to 15 digits only
            return Regex.IsMatch(cleaned, @"^\+?\d{7,15}$");
        }

        private bool IsValidEmailOrPhone(string input)
        {
            return IsValidEmail(input) || IsValidPhone(input);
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
            string email = txtBoxEmail_PhoneNumber.Text.Trim();
            
            if (!IsValidEmailOrPhone(email))
            {
                MessageBox.Show("Please enter a valid email address (e.g. name@gmail.com) or phone number.",
                    "Invalid Email / Phone Number", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtBoxEmail_PhoneNumber.Focus();
                return;
            }
            if (string.IsNullOrEmpty(txtBoxFullName.Text) || string.IsNullOrEmpty(txtBoxEmail_PhoneNumber.Text) || string.IsNullOrEmpty(txtBoxUsername.Text) || string.IsNullOrEmpty(txtNewPassword.Text) || string.IsNullOrEmpty(txtBoxConfirmPass.Text))
            {
                MessageBox.Show("Please fill in all the required fields.", "Incomplete Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            if (txtNewPassword.Text != txtBoxConfirmPass.Text || string.IsNullOrEmpty(txtBoxConfirmPass.Text))
            {
                MessageBox.Show("Passwords do not match. Please try again.", "Password Mismatch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (txtNewPassword.Text.Length < 8 || txtBoxConfirmPass.Text.Length < 8)
            {
                MessageBox.Show("Password must be at least 8 characters long.", "Weak Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!checkBoxAgree.Checked)
            {
                MessageBox.Show("Please agree to the terms and conditions.", "Terms and Conditions", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // CHANGED: stop here if the account already exists or the insert failed
            if (!RegisterNewAccount()) return;

            DialogResult result = MessageBox.Show("Account created successfully! You can now proceed to the Login.", "Account Created", MessageBoxButtons.OKCancel, MessageBoxIcon.Information);
            if (result == DialogResult.OK)
            {
               // frmLogin.Session.UserID = CurrentUser.UserID;
                frmLogin log = new frmLogin();
                log.Show();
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