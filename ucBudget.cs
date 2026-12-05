using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Globalization;
using BudgetBuddy;

namespace BudgetBuddy
{
    public partial class ucBudget : UserControl
    {
        private Conecction conecction;
        public ucBudget()
        {
            
            InitializeComponent();
            conecction = new Conecction();
            RefreshGrid();
        }
        private void SaveBudget()
        {
            try
            {
                using (SqlConnection conn = conecction.GetSqlConnection())
                {
                    string query = @"INSERT INTO BudgetTable
                            (BudgetName, BudgetAmount, BudgetPeriod,
                             BudgetType, BudgetDateCreated, UserID, BudgetID)
                            VALUES
                            (@BudgetName, @BudgetAmount, @BudgetPeriod,
                             @BudgetType, @BudgetDateCreated, @UserID, @BudgetID)";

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

                        cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = 1;
                        cmd.Parameters.Add("@BudgetID", SqlDbType.Int).Value= 2; ;

                        conn.Open();
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Budget successfully saved!");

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

            SaveBudget();
        }

        class budget
        {
            public string BudgetName { get; set; }
            public decimal BudgetAmount { get; set; }
            public string BudgetPeriod { get; set; }
            public string BudgetType { get; set; }
            public DateTime BudgetDateCreated { get; set; }
        }
        private void datagridincome()
        {
            dgvBudgetList.Columns[0].DataPropertyName = "IncSource";
            dgvBudgetList.Columns[1].DataPropertyName = "Amount";
            dgvBudgetList.Columns[2].DataPropertyName = "IncPeriod";
            dgvBudgetList.Columns[3].DataPropertyName = "IncDate";
            dgvBudgetList.Columns[4].DataPropertyName = "IncStatus";

            dgvBudgetList.Columns[1].DefaultCellStyle.Format = "₱#,##0.00";
            dgvBudgetList.Columns[3].DefaultCellStyle.Format = "MM/dd/yyyy";

            dgvBudgetList.AllowUserToAddRows = false;
            dgvBudgetList.ReadOnly = true;
            dgvBudgetList.RowHeadersVisible = false;
            dgvBudgetList.AutoGenerateColumns = false;
            dgvBudgetList.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            txtSearchBudget.TextChanged += (s, e) => RefreshGrid();
            

        }
        private List<budget> budgetList = new List<budget>();
        private budget BudInsert = null;
        private void sumtotal()
        {
            decimal totbudget = budgetList.Sum(x => x.BudgetAmount);
            lblTotalBudget_Amount.Text = "P" + totbudget.ToString("N2");
        }
        private void RefreshGrid()
        {
            IEnumerable<budget> query = budgetList;
            string searchText = txtSearchBudget.Text.Trim();
            if (searchText != "")
            {
                query = query.Where(x => x.BudgetName.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0);
            }


            dgvBudgetList.DataSource = null;
            dgvBudgetList.DataSource = query.OrderByDescending(x => x.BudgetDateCreated).ToList();

            sumtotal();

        }
        /// <summary>
        /// Occurs when the control is loaded.
        /// </summary>
        /// <param name="sender">The source o
        private void ucBudget_Load(object sender, EventArgs e)
        {
            SqlConnection sqlConnection = conecction.GetSqlConnection();
            string query = "SELECT BudgetName, BudgetAmount, BudgetPeriod, BudgetType, BudgetDateCreated FROM BudgetTable";
            SqlDataAdapter sqlDataAdapter = new SqlDataAdapter(query, sqlConnection);
            DataTable dataTable = new DataTable();

            sqlDataAdapter.Fill(dataTable);
            dgvBudgetList.AutoGenerateColumns = false;
            dgvBudgetList.AllowUserToAddRows = false;
            dgvBudgetList.ReadOnly = true;
            dgvBudgetList.RowHeadersVisible = false;
            dgvBudgetList.DataSource = null;
            dgvBudgetList.DataSource = dataTable;
            decimal totbudget = budgetList.Sum(x => x.BudgetAmount);
            lblTotalBudget_Amount.Text = "P" + totbudget.ToString("N2");
        }

        private void dgvBudgetList_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

                }
    }
}