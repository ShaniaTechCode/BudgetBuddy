using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using BudgetBuddy;
using Microsoft.Data.SqlClient;
using Microsoft.VisualBasic;
using static BudgetBuddy.frmLogin;


namespace BudgetBuddy
{
    public partial class ucBudget : UserControl
    {
        private Conecction conecction;


        private int? editingBudgetId = null;
        private string defaultSaveText = "";
        private CalculatorEngine calc = new CalculatorEngine();
        public ucBudget()
        {
            InitializeComponent();
            conecction = new Conecction();
            pnlCalcu.Visible = false;
            Calculator();
            Datagridcon();
        }
        public void Calculator()
        {
            Control[] dBtn = { btn1, btn2, btn3, btn4, btn5, btn6, btn7, btn8, btn9, btn0 };
            foreach (Control btn in dBtn)
            {
                btn.Click += Nbtn_click;
            }

            btnDecimal.Click += btnDecimal_Click;

            btnAdd.Click += (s, e) => OpBtn_click('+');
            btnMinus.Click += (s, e) => OpBtn_click('-');
            btnMultiply.Click += (s, e) => OpBtn_click('*');
            btnDivide.Click += (s, e) => OpBtn_click('/');
            btnPercent.Click += (s, e) => OpBtn_click('%');
        }
        private void ClearForm()
        {
            editingBudgetId = null;
            txtBudgetName.Clear();
            txtBudgetAmount.Clear();
            cbBudgetPeriod.SelectedIndex = -1;
            rbExpected.Checked = false;
            guna2RadioButton1.Checked = false;
            btnSaveBudget.Text = defaultSaveText;
        }

        private void Datagridcon()
        {
            dgvBudgetList.Columns[0].DataPropertyName = "BudgetName";
            dgvBudgetList.Columns[1].DataPropertyName = "BudgetAmount";
            dgvBudgetList.Columns[2].DataPropertyName = "BudgetPeriod";
            dgvBudgetList.Columns[3].DataPropertyName = "BudgetType";
            dgvBudgetList.Columns[4].DataPropertyName = "BudgetDateCreated";

            dgvBudgetList.Columns[1].DefaultCellStyle.Format = "₱#,##0.00";
            dgvBudgetList.Columns[4].DefaultCellStyle.Format = "MM/dd/yyyy";

            dgvBudgetList.AllowUserToAddRows = false;
            dgvBudgetList.ReadOnly = true;
            dgvBudgetList.RowHeadersVisible = false;
            dgvBudgetList.AutoGenerateColumns = false;
            dgvBudgetList.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            // budget has no category filter, so we don't need to populate the filter combobox with categories. Instead, we can just set it to "All" and disable it.
            /*cbFilterCategory.Items.Clear();
            cbFilterCategory.Items.Add("All");
            cbFilterCategory.Items.AddRange(cbCategory.Items.Cast<string>().ToArray());
            cbFilterCategory.SelectedIndex = 0;*/

            txtSearchBudget.TextChanged += (s, e) => RefreshGrid();
            //cbFilterCategory.SelectedIndexChanged += (s, e) => RefreshGrid();
        }
        private void SaveBudget()
        {
            try
            {
                using (SqlConnection conn = conecction.GetSqlConnection())
                {
                    /*string query = @"INSERT INTO BudgetTable
                    (BudgetID, BudgetName, BudgetAmount, BudgetPeriod,
                     BudgetType, BudgetDateCreated, UserID)
                 VALUES
                    ((SELECT ISNULL(MAX(BudgetID), 0) + 1 FROM BudgetTable WITH (UPDLOCK, HOLDLOCK)),
                     @BudgetName, @BudgetAmount, @BudgetPeriod,
                     @BudgetType, @BudgetDateCreated, @UserID)";*/
                    string query = @"INSERT INTO BudgetTable
                    (BudgetID, BudgetName, BudgetAmount, BudgetPeriod, BudgetType, BudgetDateCreated, UserID)
                    VALUES
                    ((SELECT ISNULL(MAX(BudgetID), 0) + 1 FROM BudgetTable WITH (UPDLOCK, HOLDLOCK)), @BudgetName, @BudgetAmount, @BudgetPeriod, @BudgetType, @BudgetDateCreated, @UserID)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@BudgetName", SqlDbType.VarChar).Value =
                            txtBudgetName.Text.Trim();

                        cmd.Parameters.Add("@BudgetAmount", SqlDbType.Decimal).Value =
                            decimal.Parse(txtBudgetAmount.Text);

                        cmd.Parameters.Add("@BudgetPeriod", SqlDbType.VarChar).Value =
                            cbBudgetPeriod.Text;

                        cmd.Parameters.Add("@BudgetType", SqlDbType.VarChar).Value =
                            rbExpected.Checked ? rbExpected.Text : guna2RadioButton1.Checked ? guna2RadioButton1.Text : string.Empty;

                        cmd.Parameters.Add("@BudgetDateCreated", SqlDbType.Date).Value =
                            DateTime.Now.Date;

                        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = Session.UserID;

                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Budget successfully saved!");
               
                ClearForm();
                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving budget: " + ex.Message);
            }
        }

        private void btnSaveBudget_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBudgetName.Text) ||
                string.IsNullOrWhiteSpace(txtBudgetAmount.Text) ||
                string.IsNullOrWhiteSpace(cbBudgetPeriod.Text) ||
                string.IsNullOrWhiteSpace(rbExpected.Checked ? rbExpected.Text : guna2RadioButton1.Checked ? guna2RadioButton1.Text : string.Empty))
            {
                MessageBox.Show("Please complete all budget fields.");
                return;
            }

            decimal amount;

            if (!decimal.TryParse(txtBudgetAmount.Text, out amount) || amount <= 0)
            {
                MessageBox.Show("Please enter a valid budget amount.");
                return;
            }
            if (editingBudgetId.HasValue)
                UpdateBudget(editingBudgetId.Value);
            else
                SaveBudget();
        }

        // Formats the value as thousands (K) or millions (M) with the peso sign (₱). if the value exceeds 1 million, it will be formatted as millions (M), if it exceeds 1 thousand, it will be formatted as thousands (K), otherwise, it will be formatted as a regular peso amount.
        private static string FormatPeso(decimal value)
        {
            string sign = value < 0 ? "-" : "";
            decimal abs = Math.Abs(value);

            if (abs >= 1000000)
                return sign + "₱" + (abs / 1000000).ToString("N2") + "M";
            if (abs >= 1000)
                return sign + "₱" + (abs / 1000).ToString("N2") + "K";
            return sign + "₱" + abs.ToString("N2");
        }

        // Total budget = sums the total budget without deduction of spent entry
        // Total spent  = entries with  spent type can be use to deduct from total budget producig total remaing budget
        // Remaining    = total budget - total spent
        private void UpdateTotals()
        {
            string spentType = guna2RadioButton1.Text;

            string query = @"SELECT
                    ISNULL(SUM(CASE WHEN CAST(BudgetType AS VARCHAR(50)) = @spent THEN 0 ELSE BudgetAmount END), 0) AS TotalBudget,
                    ISNULL(SUM(CASE WHEN CAST(BudgetType AS VARCHAR(50)) = @spent THEN BudgetAmount ELSE 0 END), 0) AS TotalSpent
                 FROM BudgetTable
                 WHERE UserID = @uid";

            using (SqlConnection conn = conecction.GetSqlConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@spent", SqlDbType.VarChar).Value = spentType;
                cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        decimal totalBudget = Convert.ToDecimal(reader["TotalBudget"]);
                        decimal totalSpent = Convert.ToDecimal(reader["TotalSpent"]);
                        decimal remaining = totalBudget - totalSpent;

                        lblTotalBudget_Amount.Text = FormatPeso(totalBudget);
                        lblTotalSpent_Amount.Text = FormatPeso(totalSpent);
                        lblRemainingBudget_Amount.Text = FormatPeso(remaining);
                    }
                }
            }
        }

        private void DeleteBudget(int budgetId)
        {
            try
            {
                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlCommand cmd = new SqlCommand(
                    "DELETE FROM BudgetTable WHERE BudgetID = @BudgetID AND UserID = @uid", conn))
                {
                    cmd.Parameters.Add("@BudgetID", SqlDbType.Int).Value = budgetId;
                    cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                // If the deleted row was being edited, reset the form
                if (editingBudgetId == budgetId)
                    ClearForm();

                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting budget: " + ex.Message);
            }
        }
        private void RefreshGrid()
        {
            try
            {
                /*string query = @"SELECT BudgetID, BudgetName, BudgetAmount, BudgetPeriod, BudgetType, BudgetDateCreated
                 FROM BudgetTable
                 WHERE BudgetName LIKE @search
                 ORDER BY BudgetDateCreated DESC, BudgetID DESC";*/
                string query = @"SELECT BudgetID, BudgetName, BudgetAmount, BudgetPeriod, BudgetType, BudgetDateCreated
                FROM BudgetTable
                WHERE UserID = @uid AND BudgetName LIKE @search
                ORDER BY BudgetDateCreated DESC, BudgetID DESC";

                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
                {
                    da.SelectCommand.Parameters.Add("@search", SqlDbType.VarChar).Value =
                        "%" + txtSearchBudget.Text.Trim() + "%";
                    da.SelectCommand.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;

                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    dgvBudgetList.AutoGenerateColumns = false;
                    dgvBudgetList.DataSource = dt;
                }

                UpdateTotals();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading budgets: " + ex.Message);
            }
        }

        private void ucBudget_Load(object sender, EventArgs e)
        {
            // Don't query the database while Visual Studio's designer is displaying this control
            if (DesignMode) return;

            dgvBudgetList.AllowUserToAddRows = false;
            dgvBudgetList.ReadOnly = true;
            dgvBudgetList.RowHeadersVisible = false;
            defaultSaveText = btnSaveBudget.Text;
            txtSearchBudget.TextChanged += (s, ev) => RefreshGrid();
            RefreshGrid();
        }

        //enables delete and edit button on the datagridview when a row is selected
        private void dgvBudgetList_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataRowView row = dgvBudgetList.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (row == null) return;

            DataGridViewColumn col = dgvBudgetList.Columns[e.ColumnIndex];
            bool isDelete = col.Name == "Delete" || col.HeaderText == "Delete";
            bool isEdit = col.Name == "Edit" || col.HeaderText == "Edit";

            int budgetId = Convert.ToInt32(row["BudgetID"]);

            if (isDelete)
            {
                var result = MessageBox.Show(
                    "Are you sure you want to delete this budget entry?",
                    "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                    DeleteBudget(budgetId);
            }
            else if (isEdit)
            {
                var result = MessageBox.Show(
                    "Are you sure you want to edit this budget entry?",
                    "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result != DialogResult.Yes) 
                    
                    return;

                editingBudgetId = budgetId;

                txtBudgetName.Text = Convert.ToString(row["BudgetName"]).Trim();
                txtBudgetAmount.Text = Convert.ToDecimal(row["BudgetAmount"]).ToString("0.##");
                cbBudgetPeriod.Text = Convert.ToString(row["BudgetPeriod"]).Trim();

                string type = Convert.ToString(row["BudgetType"]).Trim();
                rbExpected.Checked = type == rbExpected.Text;
                guna2RadioButton1.Checked = type == guna2RadioButton1.Text;

                btnSaveBudget.Text = "Update Budget";
                
            }
            btnSaveBudget.Text = "Add budget";
        }
        private void UpdateBudget(int budgetId)
        {
            try
            {
                using (SqlConnection conn = conecction.GetSqlConnection())
                {
                    string query = @"UPDATE BudgetTable
                             SET BudgetName = @BudgetName,
                                 BudgetAmount = @BudgetAmount,
                                 BudgetPeriod = @BudgetPeriod,
                                 BudgetType = @BudgetType
                             WHERE BudgetID = @BudgetID AND UserID = @uid";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@BudgetName", SqlDbType.VarChar).Value = txtBudgetName.Text.Trim();
                        cmd.Parameters.Add("@BudgetAmount", SqlDbType.Decimal).Value = decimal.Parse(txtBudgetAmount.Text);
                        cmd.Parameters.Add("@BudgetPeriod", SqlDbType.VarChar).Value = cbBudgetPeriod.Text;
                        cmd.Parameters.Add("@BudgetType", SqlDbType.VarChar).Value =
                            rbExpected.Checked ? rbExpected.Text : guna2RadioButton1.Checked ? guna2RadioButton1.Text : string.Empty;
                        cmd.Parameters.Add("@BudgetID", SqlDbType.Int).Value = budgetId;
                        cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;

                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Budget successfully updated!");
                ClearForm();
                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating budget: " + ex.Message);
            }
        }

        private void btnCalculator_Click(object sender, EventArgs e)
        {
            pnlCalcu.Visible = !pnlCalcu.Visible;
        }

        private void btnEqual_Click(object sender, EventArgs e)
        {
            try
            {
                txtboxDisplay.Text = calc.Calculate();
            }
            catch (CalculatorException ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            txtboxDisplay.Text = calc.Clear();
        }

        private void btnDecimal_Click(object sender, EventArgs e)
        {
            txtboxDisplay.Text = calc.InputDecimal();
        }
        private void OpBtn_click(char op)
        {
            try
            {
                txtboxDisplay.Text = calc.InputOperator(op);
            }
            catch (CalculatorException ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void Nbtn_click(object sender, EventArgs e)
        {
            txtboxDisplay.Text = calc.InputDigit(((Control)sender).Text);
        }

        private void btnClearEntry_Click(object sender, EventArgs e)
        {
            txtboxDisplay.Text = calc.ClearEntry();
        }
    }
}
