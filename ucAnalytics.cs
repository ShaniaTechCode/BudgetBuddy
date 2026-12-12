using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using BudgetBuddy;
using Guna.UI2.WinForms;
using Microsoft.Data.SqlClient;
using static BudgetBuddy.frmLogin;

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
            this.Load += (s, e) => { LoadBudgetUsed(); LoadIncomeSummary(); LoadExpensesChart(); LoadIncomeVsExpensesChart(); };
            this.VisibleChanged += (s, e) =>
            {
                if (Visible)
                {
                    LoadBudgetUsed();
                    LoadIncomeSummary();
                    LoadExpensesChart();
                    LoadIncomeVsExpensesChart();
                }
            };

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
                    FROM BudgetTable
                    WHERE UserID = @uid";

                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@spent", SqlDbType.VarChar).Value = SpentType;
                    cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;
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
                                message = "You've used " + rounded + "% of your budget." +
                                    "\n You're over budget, so hold off on spending and review your expenses.";
                            else if (rounded == 100)
                                message = "You've used 100% of your budget." +
                                    "\n You have nothing left, so avoid any new spending.";
                            else if (rounded >= 80)
                                message = "You've used " + rounded + "% of your budget." +
                                    "\n You're close to the limit, so cut back on non-essentials.";
                            else if (rounded >= 50)
                                message = "You've used " + rounded + "% of your budget." +
                                    "\n You're past halfway, so keep an eye on your spending.";
                            else if (rounded > 0)
                                message = "You've used " + rounded + "% of your budget." +
                                    "\n Great job, you're staying well within your budget!";
                            else
                                message = "You've used 0% of your budget." +
                                    " Nothing spent yet, keep it up!";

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
        private void LoadIncomeSummary()
        {
            if (DesignMode) return;

            try
            {
                string query = "SELECT ISNULL(SUM(IncomeAmount), 0) FROM IncomeTable WHERE UserID = @uid";

                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;
                    conn.Open();
                    decimal totalIncome = Convert.ToDecimal(cmd.ExecuteScalar());

                    lbl_TotalIncomeAmount.Text = FormatPeso(totalIncome);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading income summary: " + ex.Message);
            }
        }

        private static T FindFirst<T>(Control parent) where T : Control
        {
            foreach (Control c in parent.Controls)
            {
                if (c is T match) return match;
                T inner = FindFirst<T>(c);
                if (inner != null) return inner;
            }
            return null;
        }

        private static Control FindControlByText(Control parent, string text)
        {
            foreach (Control c in parent.Controls)
            {
                if (c.Text.Trim().Equals(text, StringComparison.OrdinalIgnoreCase)) return c;
                Control inner = FindControlByText(c, text);
                if (inner != null) return inner;
            }
            return null;
        }

        private static Chart FindChartExcept(Control parent, Chart skip)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is Chart ch && ch != skip) return ch;
                Chart inner = FindChartExcept(c, skip);
                if (inner != null) return inner;
            }
            return null;
        }

        private void LoadExpensesChart()
        {
            if (DesignMode) return;

            try
            {
                Chart chart = FindFirst<Chart>(this);
                Chart chart2 = FindChartExcept(this, chtIncomeVsExpenses);



                if (chart == null) return;

                string[] categories = { "Food", "Transportation", "Bills", "Health", "Shopping", "Others" };


                Control[] amountLabels =
                {
            lblFoodAmount, lblTransportationAmount, lblBillsAmount,
            lblHealthAmount, lblShoppingAmount, lblOthersAmount
                };
                Control[] percentLabels =
                {
            lblFoodPercentage, lblTransportationPercentage, lblBillsPercentage,
            lblHealthPercentage, lblShoppingPercentage, lblOthersPercentage
                };

                // Ring colors, in the same order as the categories
                Color[] colors =
                {
                    Color.FromArgb(249, 115, 22),    // Food (orange)
                    Color.FromArgb(59, 130, 246),    // Transportation (blue)
                    Color.FromArgb(239, 68, 68),     // Bills (red)
                    Color.FromArgb(34, 197, 94),     // Health (green)
                    Color.FromArgb(168, 85, 247),    // Shopping (purple)
                    Color.FromArgb(156, 163, 175)    // Others (gray)
                };

                var totals = categories.ToDictionary(k => k, k => 0m);

                string query = @"SELECT CAST(ExpenseCategory AS VARCHAR(50)) AS Category,
                                        SUM(ExpenseAmount) AS Total
                                    FROM ExpenseTable
                                    WHERE UserID = @uid
                                    GROUP BY CAST(ExpenseCategory AS VARCHAR(50))";

                using (SqlConnection conn = conecction.GetSqlConnection())
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;
                    conn.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string name = Convert.ToString(reader["Category"]).Trim();
                            decimal amount = Convert.ToDecimal(reader["Total"]);

                            // Any category not in the list is counted under "Others"
                            string key = categories.FirstOrDefault(k =>
                                string.Equals(k, name, StringComparison.OrdinalIgnoreCase)) ?? "Others";

                            totals[key] += amount;
                        }
                    }
                }

                decimal grandTotal = totals.Values.Sum();

                if (chart.ChartAreas.Count == 0) chart.ChartAreas.Add(new ChartArea());

                if (chart.Legends.Count == 0) chart.Legends.Add(new Legend());

                Legend legend = chart.Legends[0];
                legend.Enabled = true;
                legend.Docking = Docking.Right;
                legend.Alignment = StringAlignment.Center;
                legend.BackColor = Color.Transparent;
                legend.Font = new Font("Segoe UI", 9F);

                chart.Series.Clear();

                Series series = new Series("Expenses")
                {
                    ChartType = SeriesChartType.Doughnut,
                    Label = "#PERCENT{P0}"
                };
                series["DoughnutRadius"] = "55";

                for (int i = 0; i < categories.Length; i++)
                {
                    string cat = categories[i];
                    decimal amount = totals[cat];
                    decimal percent = grandTotal > 0 ? amount / grandTotal * 100 : 0;

                    // Fill this category's labels
                    amountLabels[i].Text = "₱" + amount.ToString("#,##0.##");
                    percentLabels[i].Text = percent.ToString("0.0") + "%";

                    // Empty categories are left out of the ring
                    if (amount > 0)
                    {
                        int p = series.Points.AddXY(cat, amount);
                        series.Points[p].Color = colors[i];
                        series.Points[p].LegendText = cat;
                        series.Points[p].ToolTip = cat + ": ₱" + amount.ToString("#,##0.##");
                    }
                }

                chart.Series.Add(series);

                lblTotalAmount.Text = FormatPeso(totals.Values.Sum());
                lbl_TotalExpensesAmount.Text = FormatPeso(totals.Values.Sum());


            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading expenses chart: " + ex.Message);
            }
        }

        private Dictionary<string, decimal> GetMonthlyTotals(string table, string dateColumn, string amountColumn, DateTime from)
        {
            var result = new Dictionary<string, decimal>();

            string query = "SELECT YEAR(" + dateColumn + ") AS Y, MONTH(" + dateColumn + ") AS M, " +
                           "SUM(" + amountColumn + ") AS Total FROM " + table +
                           " WHERE UserID = @uid AND " + dateColumn + " >= @from " +
                           "GROUP BY YEAR(" + dateColumn + "), MONTH(" + dateColumn + ")";

            using (SqlConnection conn = conecction.GetSqlConnection())
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@from", SqlDbType.Date).Value = from;
                cmd.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string key = Convert.ToInt32(reader["Y"]) + "-" + Convert.ToInt32(reader["M"]);
                        result[key] = Convert.ToDecimal(reader["Total"]);
                    }
                }
            }

            return result;
        }

        private void LoadIncomeVsExpensesChart()
        {
            if (DesignMode) return;

            try
            {
                const int monthsToShow = 6;    // change this to show more or fewer months

                DateTime thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                DateTime start = thisMonth.AddMonths(-(monthsToShow - 1));

                var income = GetMonthlyTotals("IncomeTable", "IncomeDateCreated", "IncomeAmount", start);
                var expenses = GetMonthlyTotals("ExpenseTable", "ExpenseDateCreated", "ExpenseAmount", start);

                if (chtIncomeVsExpenses.ChartAreas.Count == 0)
                    chtIncomeVsExpenses.ChartAreas.Add(new ChartArea());

                ChartArea area = chtIncomeVsExpenses.ChartAreas[0];
                area.AxisX.Interval = 1;
                area.AxisX.MajorGrid.Enabled = false;
                area.AxisY.Minimum = 0;
                area.AxisY.LabelStyle.Format = "N0";
                area.AxisY.MajorGrid.LineColor = Color.Gainsboro;    // light grid lines (delete if you prefer the current ones)

                if (chtIncomeVsExpenses.Legends.Count == 0)
                    chtIncomeVsExpenses.Legends.Add(new Legend());

                Legend legend = chtIncomeVsExpenses.Legends[0];
                legend.Docking = Docking.Top;
                legend.Alignment = StringAlignment.Far;      // top right, like your design
                legend.BackColor = Color.Transparent;

                chtIncomeVsExpenses.Series.Clear();

                Series incomeSeries = new Series("Income")
                {
                    ChartType = SeriesChartType.Column,
                    Color = Color.FromArgb(52, 142, 83)       // green
                };
                Series expenseSeries = new Series("Expenses")
                {
                    ChartType = SeriesChartType.Column,
                    Color = Color.FromArgb(250, 95, 95)       // red
                };
                incomeSeries["PointWidth"] = "0.7";
                expenseSeries["PointWidth"] = "0.7";

                for (int i = 0; i < monthsToShow; i++)
                {
                    DateTime m = start.AddMonths(i);
                    string key = m.Year + "-" + m.Month;

                    decimal inc = income.ContainsKey(key) ? income[key] : 0m;
                    decimal exp = expenses.ContainsKey(key) ? expenses[key] : 0m;

                    string label = m.ToString("MMM yyyy");

                    int a = incomeSeries.Points.AddXY(label, inc);
                    incomeSeries.Points[a].ToolTip = "Income, " + m.ToString("MMMM yyyy") + ": " + FormatPeso(inc);

                    int b = expenseSeries.Points.AddXY(label, exp);
                    expenseSeries.Points[b].ToolTip = "Expenses, " + m.ToString("MMMM yyyy") + ": " + FormatPeso(exp);
                }

                chtIncomeVsExpenses.Series.Add(incomeSeries);
                chtIncomeVsExpenses.Series.Add(expenseSeries);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading income vs expenses chart: " + ex.Message);
            }
        }

        private void pnlBudgetPerformance_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblTotalAmount_Click(object sender, EventArgs e)
        {

        }
    }
}
