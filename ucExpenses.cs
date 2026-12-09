using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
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
    public partial class ucExpenses : UserControl
    {
        private CalculatorEngine calc = new CalculatorEngine();
        private Conecction conecction = new Conecction();

        private int? editingExpenseId = null;
        
        public ucExpenses()
        {
            InitializeComponent();
            pnlCalcu.Visible = false;
            Calculator();
            Datagridcon();

            this.Load += (s, e) =>
            {
                if (DesignMode) return;
                RefreshGrid();
            };
            dtpExpensesDate.Value = DateTime.Now;
        }
        private void btnEqual_Click_1(object sender, EventArgs e)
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

        // responsible for the calculator button click event btn# represents the number buttons on the calculator and btnDecimal represents the decimal button on the calculator aswell as the operation buttons for addition, subtraction, multiplication, and division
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
        //responsible for checking the numbers entered into the calculator and parsing/formatting them to display correctly


        //responsible for the clear button click event
        private void btnClear_Click_1(object sender, EventArgs e)
        {
            txtboxDisplay.Text = calc.Clear();
        }

        //for hiding or showing the calculator panel when the calculator button is clicked
        private void btnCalculator_Click_1(object sender, EventArgs e)
        {
            pnlCalcu.Visible = !pnlCalcu.Visible;
        }

        //responsible for the decimal button click event
        private void btnDecimal_Click(object sender, EventArgs e)
        {
            txtboxDisplay.Text = calc.InputDecimal();
        }

        private void pnlDashboardHeader_Paint(object sender, PaintEventArgs e)
        {

        }

        private void ucDashboard_Load(object sender, EventArgs e)
        {

        }

        //responsible for the operation button click events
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

        class expense
        {
            public string expName { get; set; }
            public string expcategory { get; set; }
            public decimal expAmount { get; set; }
            public DateTime expDate { get; set; }
            public string expstatus { get; set; }
        }


        private void Datagridcon()
        {
            dgvExpenseList.Columns[0].DataPropertyName = "ExpenseName";
            dgvExpenseList.Columns[1].DataPropertyName = "ExpenseCategory";
            dgvExpenseList.Columns[2].DataPropertyName = "ExpenseAmount";
            dgvExpenseList.Columns[3].DataPropertyName = "ExpenseDateCreated";
            dgvExpenseList.Columns[4].DataPropertyName = "ExpenseStatus";

            dgvExpenseList.Columns[2].DefaultCellStyle.Format = "₱#,##0.00";
            dgvExpenseList.Columns[3].DefaultCellStyle.Format = "MM/dd/yyyy";

            dgvExpenseList.AllowUserToAddRows = false;
            dgvExpenseList.ReadOnly = true;
            dgvExpenseList.RowHeadersVisible = false;
            dgvExpenseList.AutoGenerateColumns = false;
            dgvExpenseList.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            cbFilterCategory.Items.Clear();
            cbFilterCategory.Items.Add("All");
            cbFilterCategory.Items.AddRange(cbCategory.Items.Cast<string>().ToArray());
            cbFilterCategory.SelectedIndex = 0;

            txtSearchExpense.TextChanged += (s, e) => RefreshGrid();
            cbFilterCategory.SelectedIndexChanged += (s, e) => RefreshGrid();
        }

        private string GetSelectedStatus()
        {
            return rbPlanned.Checked ? "Planned" : rbCompleted.Checked ? "Completed" : string.Empty;
        }

        private void btnAddExpense_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtExpenseName.Text) || txtExpenseName.Text.Trim() == "")
            {
                MessageBox.Show("Please enter an expense name.");
                return;
            }
            if (cbCategory.SelectedItem == null)
            {
                MessageBox.Show("Please select a category.");
                return;
            }
            if (!decimal.TryParse(txtExpensesAmount.Text, out decimal amount) || amount <= 0)
            {
                MessageBox.Show("Please enter a valid amount.");
                return;
            }
            if (rbPlanned.Checked == false && rbCompleted.Checked == false)
            {
                MessageBox.Show("Please select a status.");
                return;
            }

            if (editingExpenseId.HasValue)
                UpdateExpense(editingExpenseId.Value, amount);
            else
                SaveExpense(amount);
        }

        private void SaveExpense(decimal amount)
        {
            try
            {
                /*string query = @"INSERT INTO ExpenseTable
                                    (ExpenseID, ExpenseName, ExpenseCategory, ExpenseDateCreated,
                                     UserID, ExpenseAmount, ExpenseStatus)
                                 VALUES
                                    ((SELECT ISNULL(MAX(ExpenseID), 0) + 1 FROM ExpenseTable WITH (UPDLOCK, HOLDLOCK)),
                                     @ExpenseName, @ExpenseCategory, @ExpenseDate,
                                     @UserID, @ExpenseAmount, @ExpenseStatus)";*/
                string query = @"INSERT INTO ExpenseTable
                    (ExpenseID, ExpenseName, ExpenseCategory, ExpenseDateCreated,
                     UserID, ExpenseAmount, ExpenseStatus)
                 VALUES
                    ((SELECT ISNULL(MAX(ExpenseID), 0) + 1 FROM ExpenseTable WITH (UPDLOCK, HOLDLOCK)),
                     @ExpenseName, @ExpenseCategory, @ExpenseDate,
                     @UserID, @ExpenseAmount, @ExpenseStatus)";

                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@ExpenseName", SqlDbType.VarChar).Value = txtExpenseName.Text.Trim();
                    cmd.Parameters.Add("@ExpenseCategory", SqlDbType.VarChar).Value = cbCategory.SelectedItem.ToString();
                    cmd.Parameters.Add("@ExpenseDate", SqlDbType.Date).Value = dtpExpensesDate.Value.Date;
                    cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = frmLogin.Session.UserID;
                    cmd.Parameters.Add("@ExpenseAmount", SqlDbType.Decimal).Value = amount;
                    cmd.Parameters.Add("@ExpenseStatus", SqlDbType.VarChar).Value = GetSelectedStatus();

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                ClearForm();
                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving expense: " + ex.Message);
            }
        }
        private void UpdateExpense(int expenseId, decimal amount)
        {
            try
            {
                string query = @"UPDATE ExpenseTable
                                 SET ExpenseName = @ExpenseName,
                                     ExpenseCategory = @ExpenseCategory,
                                     ExpenseDateCreated = @ExpenseDate,
                                     ExpenseAmount = @ExpenseAmount,
                                     ExpenseStatus = @ExpenseStatus
                                 WHERE ExpenseID = @ExpenseID AND UserID = @uid";

                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@ExpenseName", SqlDbType.VarChar).Value = txtExpenseName.Text.Trim();
                    cmd.Parameters.Add("@ExpenseCategory", SqlDbType.VarChar).Value = cbCategory.SelectedItem.ToString();
                    cmd.Parameters.Add("@ExpenseDate", SqlDbType.Date).Value = dtpExpensesDate.Value.Date;
                    cmd.Parameters.Add("@ExpenseAmount", SqlDbType.Decimal).Value = amount;
                    cmd.Parameters.Add("@ExpenseStatus", SqlDbType.VarChar).Value = GetSelectedStatus();
                    cmd.Parameters.Add("@ExpenseID", SqlDbType.Int).Value = expenseId;
                    cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                ClearForm();
                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating expense: " + ex.Message);
            }
        }

        private void DeleteExpense(int expenseId)
        {
            try
            {
                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlCommand cmd = new SqlCommand(
                    "DELETE FROM ExpenseTable WHERE ExpenseID = @ExpenseID AND UserID = @uid", conn))
                {
                    cmd.Parameters.Add("@ExpenseID", SqlDbType.Int).Value = expenseId;
                    cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                // If the deleted row was being edited, reset the form
                if (editingExpenseId == expenseId)
                    ClearForm();

                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting expense: " + ex.Message);
            }
        }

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

        private void sumtotal()
        {
            string query = @"SELECT
                    ISNULL(SUM(ExpenseAmount), 0) AS TotalExpenses,
                    ISNULL(SUM(CASE WHEN CAST(ExpenseStatus AS VARCHAR(50)) = 'Completed' THEN ExpenseAmount ELSE 0 END), 0) AS CompletedExpenses,
                    ISNULL(SUM(CASE WHEN CAST(ExpenseStatus AS VARCHAR(50)) = 'Planned' THEN ExpenseAmount ELSE 0 END), 0) AS PlannedExpenses
                FROM ExpenseTable
                WHERE UserID = @uid";

            using (SqlConnection conn = conecction.GetSqlConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        lblTotalExpenses_Amount.Text = FormatPeso(Convert.ToDecimal(reader["TotalExpenses"]));
                        lblCompletedExpenses_Amount.Text = FormatPeso(Convert.ToDecimal(reader["CompletedExpenses"]));
                        lblPlannedExpenses_Amount.Text = FormatPeso(Convert.ToDecimal(reader["PlannedExpenses"]));
                    }
                }
            }
        }

        private void RefreshGrid()
        {
            try
            {
                string category = cbFilterCategory.SelectedItem == null
                    ? "All"
                    : cbFilterCategory.SelectedItem.ToString();

                // ExpenseID is selected so Edit/Delete know which row was clicked
                // (it isn't shown because AutoGenerateColumns is false).
                string query = @"SELECT ExpenseID, ExpenseName, ExpenseCategory, ExpenseAmount,
                                      ExpenseDateCreated, ExpenseStatus
                                FROM ExpenseTable
                                WHERE UserID = @uid
                                    AND ExpenseName LIKE @search
                                    AND (@category = 'All' OR CAST(ExpenseCategory AS VARCHAR(100)) = @category)
                                ORDER BY ExpenseDateCreated DESC, ExpenseID DESC";

                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
                {
                    da.SelectCommand.Parameters.Add("@search", SqlDbType.VarChar).Value =
                        "%" + txtSearchExpense.Text.Trim() + "%";
                    da.SelectCommand.Parameters.Add("@category", SqlDbType.VarChar).Value = category;
                    da.SelectCommand.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;

                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    dgvExpenseList.AutoGenerateColumns = false;
                    dgvExpenseList.DataSource = dt;
                }

                sumtotal();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading expenses: " + ex.Message);
            }
        }

        private void ClearForm()
        {
            editingExpenseId = null;
            txtExpenseName.Clear();
            cbCategory.SelectedIndex = -1;
            txtExpensesAmount.Clear();
            dtpExpensesDate.Value = DateTime.Now;
            rbPlanned.Checked = false;
            rbCompleted.Checked = false;
            btnAddExpense.Text =  "Add Expense";
        }

        private void dgvExpenseList_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataRowView row = dgvExpenseList.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (row == null) return;

            DataGridViewColumn col = dgvExpenseList.Columns[e.ColumnIndex];
            bool isDelete = col.Name == "Delete" || col.HeaderText == "Delete";
            bool isEdit = col.Name == "Edit" || col.HeaderText == "Edit";

            int expenseId = Convert.ToInt32(row["ExpenseID"]);

            if (isDelete)
            {
                var result = MessageBox.Show("Are you sure you want to delete this expense entry?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                    DeleteExpense(expenseId);
            }
            else if (isEdit)
            {
                var result = MessageBox.Show("Are you sure you want to edit this expense entry?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result != DialogResult.Yes) return;

                editingExpenseId = expenseId;

                txtExpenseName.Text = Convert.ToString(row["ExpenseName"]).Trim();
                cbCategory.SelectedItem = Convert.ToString(row["ExpenseCategory"]).Trim();
                txtExpensesAmount.Text = Convert.ToDecimal(row["ExpenseAmount"]).ToString("0.##");
                dtpExpensesDate.Value = Convert.ToDateTime(row["ExpenseDateCreated"]);

                string status = Convert.ToString(row["ExpenseStatus"]).Trim();
                rbPlanned.Checked = status == "Planned";
                rbCompleted.Checked = status == "Completed";

                btnAddExpense.Text = "Update Expense";
            }
        }

        private void btnCalculator_Click(object sender, EventArgs e)
        {
            pnlCalcu.Visible = !pnlCalcu.Visible;
        }

        private void ucExpenses_Load(object sender, EventArgs e)
        {
            if (DesignMode) return;

            dgvExpenseList.AllowUserToAddRows = false;
            dgvExpenseList.ReadOnly = true;
            dgvExpenseList.RowHeadersVisible = false;
            btnAddExpense.Text = "Add Expense";
           
        }

        private void btnClearEntry_Click(object sender, EventArgs e)
        {
            txtboxDisplay.Text = calc.ClearEntry();
        }
        //reminder for other me to use this  to display on dashboard charts and graphs
        //public List<expense> GetExpenses() {return expenses;}
    }
}