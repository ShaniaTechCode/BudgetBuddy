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
using static BudgetBuddy.frmLogin;
namespace BudgetBuddy
{
    public partial class ucIncome : UserControl
    {
        private CalculatorEngine calc = new CalculatorEngine();
        private Conecction conecction = new Conecction();
        private int? editingIncomeId = null;
        private string defaultAddText = "";
        public ucIncome()
        {
            InitializeComponent();
            pnlCalcu.Visible = false;
            Calculator();
            datagridincome();
            defaultAddText = btnAddIncome.Text;
            this.Load += (s, e) =>
            {
                if (DesignMode) return;
                refreshIncomeList();
            };
            dtpIncomeDate.Value = DateTime.Now;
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

        private void btnCalculator_Click(object sender, EventArgs e)
        {
            pnlCalcu.Visible = !pnlCalcu.Visible;
        }

        class Income
        {
            public string IncSource { get; set; }
            public decimal Amount { get; set; }
            public string IncPeriod { get; set; }
            public DateTime IncDate { get; set; }
            public string IncStatus { get; set; }
        }

        private List<Income> incomeList = new List<Income>();
        private Income IncInsert = null;

        private void datagridincome()
        {
            dgvIncomeList.Columns[0].DataPropertyName = "IncomeName";
            dgvIncomeList.Columns[1].DataPropertyName = "IncomeAmount";
            dgvIncomeList.Columns[2].DataPropertyName = "IncomePeriod";
            dgvIncomeList.Columns[3].DataPropertyName = "IncomeDateCreated";
            dgvIncomeList.Columns[4].DataPropertyName = "IncomeStatus";

            dgvIncomeList.Columns[1].DefaultCellStyle.Format = "₱#,##0.00";
            dgvIncomeList.Columns[3].DefaultCellStyle.Format = "MM/dd/yyyy";

            dgvIncomeList.AllowUserToAddRows = false;
            dgvIncomeList.ReadOnly = true;
            dgvIncomeList.RowHeadersVisible = false;
            dgvIncomeList.AutoGenerateColumns = false;
            dgvIncomeList.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            txtSearchIncome.TextChanged += (s, e) => refreshIncomeList();


        }

        private void btnAddIncome_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSourceOfIncome.Text) || txtSourceOfIncome.Text.Trim() == "")
            {
                MessageBox.Show("please enter the name of the soource of income");
                return;
            }
            if (!decimal.TryParse(txtAmount.Text, out decimal amount) || amount <= 0)
            {
                MessageBox.Show("please enter a valid amount");
                return;
            }
            if (cbIncomePeriod.SelectedItem == null)
            {
                MessageBox.Show("please select a period");
                return;
            }
            if (dtpIncomeDate.Value == null)
            {
                MessageBox.Show("please select a valid date");
                return;
            }
            if (rbExpected.Checked == false && rbReceived.Checked == false)
            {
                MessageBox.Show("please select a status");
                return;
            }

            if (editingIncomeId.HasValue)
                UpdateIncome(editingIncomeId.Value, amount);
            else
                SaveIncome(amount);
        }

        private string GetSelectedStatus()
        {
            return rbExpected.Checked ? "Expected" : rbReceived.Checked ? "Received" : string.Empty;
        }

        private void SaveIncome(decimal amount)
        {
            try
            {
                /*string query = @"INSERT INTO IncomeTable
                                    (IncomeID, IncomeName, IncomePeriod, IncomeDateCreated,
                                     UserID, IncomeAmount, IncomeStatus)
                                 VALUES
                                    ((SELECT ISNULL(MAX(IncomeID), 0) + 1 FROM IncomeTable WITH (UPDLOCK, HOLDLOCK)),
                                     @IncomeName, @IncomePeriod, @IncomeDate,
                                     @UserID, @IncomeAmount, @IncomeStatus)";*/
                string query = @"INSERT INTO IncomeTable
                                    (IncomeID, IncomeName, IncomePeriod, IncomeDateCreated, UserID, IncomeAmount, IncomeStatus)
                                VALUES
                                    ((SELECT ISNULL(MAX(IncomeID), 0) + 1 FROM IncomeTable WITH (UPDLOCK, HOLDLOCK)),@IncomeName, @IncomePeriod, @IncomeDate, @UserID, @IncomeAmount, @IncomeStatus)";

                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@IncomeName", SqlDbType.VarChar).Value = txtSourceOfIncome.Text.Trim();
                    cmd.Parameters.Add("@IncomePeriod", SqlDbType.VarChar).Value = cbIncomePeriod.SelectedItem.ToString();
                    cmd.Parameters.Add("@IncomeDate", SqlDbType.Date).Value = dtpIncomeDate.Value.Date;
                    cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = Session.UserID;
                    cmd.Parameters.Add("@IncomeAmount", SqlDbType.Decimal).Value = amount;
                    cmd.Parameters.Add("@IncomeStatus", SqlDbType.VarChar).Value = GetSelectedStatus();

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                clearIncomeFields();
                refreshIncomeList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving income: " + ex.Message);
            }
        }

        private void UpdateIncome(int incomeId, decimal amount)
        {
            try
            {
                string query = @"UPDATE IncomeTable
                                 SET IncomeName = @IncomeName,
                                     IncomePeriod = @IncomePeriod,
                                     IncomeDateCreated = @IncomeDate,
                                     IncomeAmount = @IncomeAmount,
                                     IncomeStatus = @IncomeStatus
                                 WHERE IncomeID = @IncomeID AND UserID = @uid";

                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@IncomeName", SqlDbType.VarChar).Value = txtSourceOfIncome.Text.Trim();
                    cmd.Parameters.Add("@IncomePeriod", SqlDbType.VarChar).Value = cbIncomePeriod.SelectedItem.ToString();
                    cmd.Parameters.Add("@IncomeDate", SqlDbType.Date).Value = dtpIncomeDate.Value.Date;
                    cmd.Parameters.Add("@IncomeAmount", SqlDbType.Decimal).Value = amount;
                    cmd.Parameters.Add("@IncomeStatus", SqlDbType.VarChar).Value = GetSelectedStatus();
                    cmd.Parameters.Add("@IncomeID", SqlDbType.Int).Value = incomeId;
                    cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;

                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                clearIncomeFields();
                refreshIncomeList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating income: " + ex.Message);
            }
        }
        private void DeleteIncome(int incomeId)
        {
            try
            {
                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlCommand cmd = new SqlCommand(
                    "DELETE FROM IncomeTable WHERE IncomeID = @IncomeID AND UserID = @uid", conn))
                {
                    cmd.Parameters.Add("@IncomeID", SqlDbType.Int).Value = incomeId;
                    cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }

                // If the deleted row was being edited, reset the form
                if (editingIncomeId == incomeId)
                    clearIncomeFields();

                refreshIncomeList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting income: " + ex.Message);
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

        private void inctotal()
        {
            string query = @"SELECT
                    ISNULL(SUM(IncomeAmount), 0) AS TotalIncome,
                    ISNULL(SUM(CASE WHEN CAST(IncomeStatus AS VARCHAR(20)) = 'Received' THEN IncomeAmount ELSE 0 END), 0) AS ReceivedIncome,
                    ISNULL(SUM(CASE WHEN CAST(IncomeStatus AS VARCHAR(20)) = 'Expected' THEN IncomeAmount ELSE 0 END), 0) AS ExpectedIncome
                   FROM IncomeTable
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
                        lblTotalIncome_Amount.Text = FormatPeso(Convert.ToDecimal(reader["TotalIncome"]));
                        lblReceivedIncome_Amount.Text = FormatPeso(Convert.ToDecimal(reader["ReceivedIncome"]));
                        lblExpectedIncome_Amount.Text = FormatPeso(Convert.ToDecimal(reader["ExpectedIncome"]));
                    }
                }
            }
        }

        private void refreshIncomeList()
        {
            try
            {
                // IncomeID is selected so Edit/Delete know which row was clicked
                // (it isn't shown because AutoGenerateColumns is false).
                /*string query = @"SELECT IncomeID, IncomeName, IncomeAmount, IncomePeriod,
                                        IncomeDateCreated, IncomeStatus
                                 FROM IncomeTable
                                 WHERE CAST(IncomeName AS VARCHAR(MAX)) LIKE @search
                                 ORDER BY IncomeDateCreated DESC, IncomeID DESC";*/
                string query = @"SELECT IncomeID, IncomeName, IncomeAmount, IncomePeriod,
                        IncomeDateCreated, IncomeStatus
                 FROM IncomeTable
                 WHERE UserID = @uid AND IncomeName LIKE @search
                 ORDER BY IncomeDateCreated DESC, IncomeID DESC";
                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
                {
                    da.SelectCommand.Parameters.Add("@search", SqlDbType.VarChar).Value =
                        "%" + txtSearchIncome.Text.Trim() + "%";
                    da.SelectCommand.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;

                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    dgvIncomeList.AutoGenerateColumns = false;
                    dgvIncomeList.DataSource = dt;
                }

                inctotal();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading income: " + ex.Message);
            }
        }

        private void clearIncomeFields()
        {
            editingIncomeId = null;
            txtSourceOfIncome.Clear();
            txtAmount.Clear();
            cbIncomePeriod.SelectedIndex = -1;
            dtpIncomeDate.Value = DateTime.Now;
            rbExpected.Checked = false;
            rbReceived.Checked = false;
            btnAddIncome.Text = defaultAddText;
        }

        private void dgvIncomeList_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataRowView row = dgvIncomeList.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (row == null) return;

            DataGridViewColumn col = dgvIncomeList.Columns[e.ColumnIndex];
            bool isEdit = col.Name == "Edit" || col.HeaderText == "Edit";
            bool isDelete = col.Name == "Delete" || col.HeaderText == "Delete";

            int incomeId = Convert.ToInt32(row["IncomeID"]);

            if (isEdit)
            {
                var result = MessageBox.Show("Are you sure you want to edit this income entry?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result != DialogResult.Yes) return;

                editingIncomeId = incomeId;

                txtSourceOfIncome.Text = Convert.ToString(row["IncomeName"]).Trim();
                txtAmount.Text = Convert.ToDecimal(row["IncomeAmount"]).ToString("0.##");
                cbIncomePeriod.SelectedItem = Convert.ToString(row["IncomePeriod"]).Trim();
                dtpIncomeDate.Value = Convert.ToDateTime(row["IncomeDateCreated"]);

                string status = Convert.ToString(row["IncomeStatus"]).Trim();
                rbExpected.Checked = status == "Expected";
                rbReceived.Checked = status == "Received";

                btnAddIncome.Text = "Update Income";
            }
            else if (isDelete)
            {
                var result = MessageBox.Show("Are you sure you want to delete this income entry?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                    DeleteIncome(incomeId);
            }
        }

        private void btnClearEntry_Click(object sender, EventArgs e)
        {
            txtboxDisplay.Text = calc.ClearEntry();
        }
    }
}
