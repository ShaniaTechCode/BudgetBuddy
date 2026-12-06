using BudgetBuddy;
using Guna.UI2.WinForms;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BudgetBuddy
{
    public partial class ucAnalytics : UserControl
    {
        private CalculatorEngine calc = new CalculatorEngine();
        private Conecction conecction = new Conecction();
        public ucAnalytics()
        {
            InitializeComponent();
            pnlCalcu.Visible = false;
            Calculator();
            this.Load += (s, e) => LoadBudgetUsed();
            this.VisibleChanged += (s, e) => { if (Visible) LoadBudgetUsed(); };
            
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
        }
        //responsible for checking the numbers entered into the calculator and parsing/formatting them to display correctly


        //responsible for the clear button click event
        private void btnClear_Click(object sender, EventArgs e)
        {
            txtboxDisplay.Text = calc.Clear();
        }

        //for hiding or showing the calculator panel when the calculator button is clicked
        private void btnCalculator_Click(object sender, EventArgs e)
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
        private const string SpentType = "Spent";

        private void LoadBudgetUsed()
        {
            if (DesignMode) return;

            try
            {
                string query = @"SELECT
                ISNULL(SUM(CASE WHEN CAST(BudgetType AS VARCHAR(50)) = @spent THEN 0 ELSE BudgetAmount END), 0) AS TotalBudget,
                ISNULL(SUM(CASE WHEN CAST(BudgetType AS VARCHAR(50)) = @spent THEN BudgetAmount ELSE 0 END), 0) AS TotalSpent
             FROM BudgetTable";

                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@spent", SqlDbType.VarChar).Value = SpentType;
                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            decimal totalBudget = Convert.ToDecimal(reader["TotalBudget"]);
                            decimal totalSpent = Convert.ToDecimal(reader["TotalSpent"]);
                            lblTotalBudgetAmount.Text = FormatPeso(totalBudget);
                            lblRemainingBalanceAmount.Text = FormatPeso(totalBudget - totalSpent);
                            decimal percent = totalBudget > 0 ? totalSpent / totalBudget * 100 : 0;
                            int rounded = (int)Math.Round(percent, MidpointRounding.AwayFromZero);


                            circleBudgetUsed.Value = Math.Min(100, rounded);
                            lblBudgetUsedPercent.Text = rounded + "%";

                            //bar
                            Color barColor;
                            if (rounded >= 100)
                                barColor = Color.FromArgb(185, 28, 28);
                            else if (rounded >= 80)
                                barColor = Color.FromArgb(239, 68, 68);
                            else if (rounded >= 50)
                                barColor = Color.FromArgb(249, 115, 22);
                            else
                                barColor = Color.FromArgb(59, 130, 246);

                            circleBudgetUsed.ProgressColor = barColor;
                            circleBudgetUsed.ProgressColor2 = barColor;

                            //status message
                            string message;
                            if (totalBudget <= 0)
                                message = "No budget set yet. Add a budget to start tracking your spending.";
                            else if (rounded > 100)
                                message = "You've used " + rounded + "% of your budget. You're over budget, so hold off on spending and review your expenses.";
                            else if (rounded == 100)
                                message = "You've used 100% of your budget. You have nothing left, so avoid any new spending.";
                            else if (rounded >= 80)
                                message = "You've used " + rounded + "% of your budget. You're close to the limit, so cut back on non-essentials.";
                            else if (rounded >= 50)
                                message = "You've used " + rounded + "% of your budget. You're past halfway, so keep an eye on your spending.";
                            else if (rounded > 0)
                                message = "You've used " + rounded + "% of your budget. Great job, you're staying well within your budget!";
                            else
                                message = "You've used 0% of your budget. Nothing spent yet, keep it up!";

                            lblBudgetStatusMessage.Text = message;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading budget usage: " + ex.Message);
            }
        }
        
    }
}
