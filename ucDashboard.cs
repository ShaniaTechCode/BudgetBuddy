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
using System.Windows.Forms.DataVisualization.Charting;
using BudgetBuddy;
using Microsoft.Data.SqlClient;
using static BudgetBuddy.frmLogin;

namespace BudgetBuddy
{
    public partial class ucDashboard : UserControl
    {
        private Conecction conecction = new Conecction();
        private CalculatorEngine calc = new CalculatorEngine();
        public ucDashboard()
        {
            InitializeComponent();
            pnlCalcu.Visible = false;
            Calculator();
            this.Load += (s, e) => { LoadBudgetSummary(); LoadIncomeSummary(); LoadExpensesChart(); LoadCalendar(); };
            this.VisibleChanged += (s, e) => { if (Visible) { LoadBudgetSummary(); LoadIncomeSummary(); LoadExpensesChart(); LoadCalendar(); } };
        }

        //responsible for the equal button click event/ the calculation of the numbers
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
            btnPercent.Click += (s, e) => OpBtn_click('%');
            
        }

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

        public const string SpentType = "Spent";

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

        private void LoadBudgetSummary()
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
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading budget summary: " + ex.Message);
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

                    lblTotalIncomeAmount.Text = FormatPeso(totalIncome);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading income summary: " + ex.Message);
            }
        }
        //for chart display of expenses. remind me if shi went down

        private void LoadExpensesChart()
        {
            if (DesignMode) return;

            try
            {
                // Category -> color. Any category not in this list is counted under "Others".
                var colors = new Dictionary<string, Color>
        {
            { "Food",           Color.FromArgb(249, 115, 22) },// orange
            { "Transportation", Color.FromArgb(59, 130, 246) },// blue
            { "Bills",          Color.FromArgb(239, 68, 68) },// red
            { "Health",         Color.FromArgb(34, 197, 94) },// green
            { "Shopping",       Color.FromArgb(168, 85, 247) },// purple
            { "Others",         Color.FromArgb(156, 163, 175) }// gray
        };

                var totals = colors.Keys.ToDictionary(k => k, k => 0m);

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

                            string key = colors.Keys.FirstOrDefault(k =>
                                string.Equals(k, name, StringComparison.OrdinalIgnoreCase)) ?? "Others";

                            totals[key] += amount;
                        }
                    }
                }

                if (chart2.ChartAreas.Count == 0) chart2.ChartAreas.Add(new ChartArea());
                if (chart2.Legends.Count == 0) chart2.Legends.Add(new Legend());
                chart2.Legends[0].Docking = Docking.Bottom;

                chart2.Series.Clear();
                Series series = new Series("Expenses")
                {
                    ChartType = SeriesChartType.Doughnut,
                    Label = "#PERCENT{P0}"
                };
                series["DoughnutRadius"] = "55";

                foreach (var item in colors)
                {
                    decimal total = totals[item.Key];
                    if (total <= 0) continue;   // skip empty categories

                    int i = series.Points.AddXY(item.Key, total);
                    series.Points[i].Color = item.Value;
                    series.Points[i].LegendText = item.Key;
                    series.Points[i].ToolTip = item.Key + ": " + FormatPeso(total);
                }

                chart2.Series.Add(series);

                lblTotalAmount.Text = FormatPeso(totals.Values.Sum());
                lblTotalExpensesAmount.Text = FormatPeso(totals.Values.Sum());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading expenses chart: " + ex.Message);
            }
        }

        // function for calendar. *insert happy emoji here*. now lemme sleep.
        private MonthCalendar calendar;
        private FlowLayoutPanel flowUpcoming;
        private Font upcomingNameFont;
        private Font upcomingDateFont;
        private bool calendarWired = false;
        private readonly ToolTip upcomingTip = new ToolTip();

        private const int UpcomingHeaderHeight = 48;

        private const string EntriesSql = @"
            SELECT CAST(ExpenseName AS VARCHAR(100)) AS Name,
                ExpenseAmount AS Amount,
                ExpenseDateCreated AS EntryDate,
                CAST(ExpenseStatus AS VARCHAR(50)) AS Status,
        'Expense' AS Kind
    FROM ExpenseTable
    WHERE UserID = @uid
    UNION ALL
    SELECT CAST(BudgetName AS VARCHAR(100)),
        ISNULL(BudgetAmount, 0),
        BudgetDateCreated,
        CAST(BudgetType AS VARCHAR(50)),
        'Budget'
    FROM BudgetTable
    WHERE UserID = @uid";
        // This function recursively searches for the first control of type T within the given parent control and its children. It returns the first matching control found, or null if no match is found.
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
        // This function recursively searches for a control with the specified text within the given parent control and its children. It returns the first matching control found, or null if no match is found.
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
        // this function is responsible for wiring up the calendar control and the upcoming expenses panel. It sets up the fonts, creates a FlowLayoutPanel for upcoming expenses, and attaches event handlers for date selection and "View All" click events.
        private void WireCalendar()
        {
            calendarWired = true;

            upcomingNameFont = new Font(this.Font.FontFamily, 9.5F, FontStyle.Bold);
            upcomingDateFont = new Font(this.Font.FontFamily, 9F);

            //space filler
            if (pnlUpcoming.Parent != null)
            {
                int available = pnlUpcoming.Parent.ClientSize.Height - pnlUpcoming.Top - 12;
                if (available > pnlUpcoming.Height)
                    pnlUpcoming.Height = available;

                pnlUpcoming.Anchor = AnchorStyles.Top | AnchorStyles.Left |
                                     AnchorStyles.Right | AnchorStyles.Bottom;
            }
            //measures the header
            int headerBottom = 0;
            foreach (Control c in pnlUpcoming.Controls)
            {
                string t = c.Text.Trim();
                if (c is PictureBox ||
                    t.Equals("Upcoming", StringComparison.OrdinalIgnoreCase) ||
                    t.Equals("View All", StringComparison.OrdinalIgnoreCase))
                {
                    headerBottom = Math.Max(headerBottom, c.Bottom);
                }
            }
            if (headerBottom == 0) headerBottom = UpcomingHeaderHeight;// fallback
            //this enable for scrolling.
            const int listTop = 44;
            flowUpcoming = new FlowLayoutPanel
            {
                Location = new Point(4, listTop),
                Size = new Size(pnlUpcoming.ClientSize.Width - 8,
                                pnlUpcoming.ClientSize.Height - listTop - 4),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent
            };
            pnlUpcoming.Controls.Add(flowUpcoming);
            //this makes sure that scroll isnt buried behind the ui element
            flowUpcoming.BringToFront();
            calendar = FindFirst<MonthCalendar>(this);
            if (calendar != null)
                calendar.DateSelected += (s, e) => ShowExpensesForRange(e.Start.Date, e.End.Date);

            Control viewAll = FindControlByText(this, "View All");
            if (viewAll != null)
            {
                viewAll.Cursor = Cursors.Hand;
                viewAll.Click += (s, e) => ShowDefaultUpcoming();
            }
        }
        // This function queries the ExpenseTable for expenses within a specified date range. It returns a DataTable containing the results. The query can be filtered by providing optional 'from' and 'to' DateTime parameters.
        private DataTable QueryExpenses(string query, DateTime? from = null, DateTime? to = null)
        {
            DataTable dt = new DataTable();

            using (SqlConnection conn = conecction.GetSqlConnection())
            using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
            {
                da.SelectCommand.Parameters.Add("@uid", SqlDbType.Int).Value = Session.UserID;

                if (from.HasValue)
                    da.SelectCommand.Parameters.Add("@from", SqlDbType.Date).Value = from.Value.Date;
                if (to.HasValue)
                    da.SelectCommand.Parameters.Add("@to", SqlDbType.Date).Value = to.Value.Date;

                da.Fill(dt);
            }
            return dt;
        }
        // This function refreshes the bolded dates on the calendar control based on the distinct ExpenseDateCreated values in the ExpenseTable. It queries the database for these dates, converts them to DateTime objects, and updates the calendar's BoldedDates property accordingly.
        private void RefreshCalendarMarks()
        {
            if (calendar == null) return;

            DataTable dt = QueryExpenses("SELECT DISTINCT EntryDate FROM (" + EntriesSql + ") AS Entries");

            List<DateTime> dates = new List<DateTime>();
            foreach (DataRow r in dt.Rows)
                dates.Add(Convert.ToDateTime(r["EntryDate"]).Date);

            calendar.BoldedDates = dates.ToArray();
            calendar.UpdateBoldedDates();
        }
        //kinda like a cleaner for the upcoming expenses panel. it removes all controls from the flowUpcoming panel and disposes of them to free up resources.
        private void ClearUpcoming()
        {
            foreach (Control c in flowUpcoming.Controls.Cast<Control>().ToList())
            {
                flowUpcoming.Controls.Remove(c);
                c.Dispose();
            }
        }
        // This function builds a FlowLayoutPanel representing a single expense row based on the provided DataRow. It creates labels for the expense name, amount, date, and status, and adds them to the panel. The panel is then returned for display in the flowUpcoming panel.
        private void AddInfoLabel(string text, bool bold)
        {
            Label lbl = new Label
            {
                Text = text,
                AutoSize = true,
                Width = flowUpcoming.ClientSize.Width - SystemInformation.VerticalScrollBarWidth,
                Height = bold ? 22 : 36,
                Font = bold ? upcomingNameFont : upcomingDateFont,
                ForeColor = bold ? Color.FromArgb(55, 65, 81) : Color.Gray,
                Margin = new Padding(0, 0, 0, 4)
            };
            flowUpcoming.Controls.Add(lbl);
        }
        // This function builds a FlowLayoutPanel representing a single expense row based on the provided DataRow. It creates labels for the expense name, amount, date, and status, and adds them to the panel. The panel is then returned for display in the flowUpcoming panel.
        private Control BuildExpenseRow(DataRow r)
        {
            string name = Convert.ToString(r["Name"]).Trim();
            DateTime date = Convert.ToDateTime(r["EntryDate"]);
            decimal amount = Convert.ToDecimal(r["Amount"]);
            string kind = Convert.ToString(r["Kind"]);
            string status = Convert.ToString(r["Status"]).Trim();

            string statusText;
            Color dotColor;

            if (kind == "Budget")
            {
                statusText = "Budget: " + status;
                dotColor = Color.FromArgb(234, 179, 8);
            }
            else if (status.Equals("Completed", StringComparison.OrdinalIgnoreCase))
            {
                statusText = "Completed";
                dotColor = Color.FromArgb(34, 197, 94);
            }
            else
            {
                statusText = "Upcoming";
                dotColor = Color.FromArgb(59, 130, 246);
            }
            int width = flowUpcoming.ClientSize.Width - SystemInformation.VerticalScrollBarWidth;

            Panel row = new Panel { Width = width, Height = 42, Margin = new Padding(0, 0, 0, 4) };

            Label dot = new Label
            {
                Text = "●",
                ForeColor = dotColor,
                AutoSize = true,
                Location = new Point(0, 3),
                Font = new Font(this.Font.FontFamily, 8F)
            };

            Label nameLbl = new Label
            {
                Text = name,
                AutoSize = true,
                Font = upcomingNameFont,
                Location = new Point(15, 0)
            };

            Label dateLbl = new Label
            {
                Text = date.ToString("MMMM d, yyyy") + "  ·  " + statusText,
                AutoSize = true,
                AutoEllipsis = true,
                Font = upcomingDateFont,
                ForeColor = Color.FromArgb(75, 85, 99),
                Location = new Point(15, 20)
            };

            string tip = name + "\n" + FormatPeso(amount) + "  ·  " + statusText;
            upcomingTip.SetToolTip(row, tip);
            upcomingTip.SetToolTip(dot, tip);
            upcomingTip.SetToolTip(nameLbl, tip);
            upcomingTip.SetToolTip(dateLbl, tip);

            row.Controls.AddRange(new Control[] { dot, nameLbl, dateLbl });
            return row;
        }
        // This function clears all controls from the flowUpcoming panel, effectively removing any displayed upcoming expenses.
        private void FillUpcoming(DataTable dt, string caption, string emptyText)
        {
            flowUpcoming.SuspendLayout();
            ClearUpcoming();

            if (caption != null) AddInfoLabel(caption, true);

            if (dt.Rows.Count == 0)
                AddInfoLabel(emptyText, false);

            foreach (DataRow r in dt.Rows)
                flowUpcoming.Controls.Add(BuildExpenseRow(r));

            flowUpcoming.ResumeLayout();
        }
        // This function populates the flowUpcoming panel with upcoming expenses based on the provided DataTable. It creates labels for each expense, displaying the name, amount, date, and status. If there are no upcoming expenses, it displays a message indicating that.
        private void ShowExpensesForRange(DateTime from, DateTime to)
        {
            try
            {
                DataTable dt = QueryExpenses(@"
            SELECT * FROM (" + EntriesSql + @") AS Entries
            WHERE EntryDate >= @from AND EntryDate <= @to
            ORDER BY EntryDate, Kind", from, to);

                string label = from == to
                    ? from.ToString("MMMM d, yyyy")
                    : from.ToString("MMM d") + " - " + to.ToString("MMM d, yyyy");

                FillUpcoming(dt, "Entries on " + label, "Nothing on " + label + ".");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading entries: " + ex.Message);
            }
        }
        // This function displays data inserted by the user within a specified date range in the flowUpcoming panel. It queries the ExpenseTable for expenses between the provided 'from' and 'to' dates, and then calls FillUpcoming to populate the panel with the results.
        private void ShowDefaultUpcoming()
        {
            DataTable dt = QueryExpenses(@"
        SELECT TOP 30 * FROM (" + EntriesSql + @") AS Entries
        ORDER BY CASE WHEN Kind = 'Expense' AND Status = 'Planned' THEN 0 ELSE 1 END,
                 CASE WHEN Kind = 'Expense' AND Status = 'Planned' THEN EntryDate END ASC,
                 EntryDate DESC");

            FillUpcoming(dt, null, "Nothing yet. Add a budget or an expense.");
        }
        // This function displays upcoming expenses for the next 7 days. It queries the ExpenseTable for expenses within this date range and calls ShowExpensesForRange to display them in the flowUpcoming panel.
        private void LoadCalendar()
        {
            if (DesignMode) return;

            try
            {
                if (!calendarWired) WireCalendar();
                RefreshCalendarMarks();
                ShowDefaultUpcoming();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading calendar: " + ex.Message);
            }
        }

        //help-
        private void btnViewAll_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Functionality not implemented.", "Notice", MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }

        private void btnClearEntry_Click(object sender, EventArgs e)
        {
            txtboxDisplay.Text = calc.ClearEntry();
        }

        private void lblTotalAmount_Click(object sender, EventArgs e)
        {




        }
    }
}

