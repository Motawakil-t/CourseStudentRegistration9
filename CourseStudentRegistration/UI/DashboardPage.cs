using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    /// <summary>"Final Balance" - the home page.</summary>
    public class DashboardPage : Page
    {
        private Label _students, _courses, _enrolls, _paid, _remaining;
        private Label _fFees, _fPaid, _fRemaining, _fNote, _chartTitle;
        private Panel _bar;
        private double _pct;
        private BarChart _chart;
        private DataGridView _gridEnroll, _gridPay;

        public DashboardPage()
        {
            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, (float)(100 * Math.Max(1f, FontManager.Scale))));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(UIX.Title(L.T("nav_dashboard")), 0, 0);

            TableLayoutPanel stats = Row(5);
            stats.Controls.Add(Stat("dash_students", out _students), 0, 0);
            stats.Controls.Add(Stat("dash_courses", out _courses), 1, 0);
            stats.Controls.Add(Stat("dash_enrollments", out _enrolls), 2, 0);
            stats.Controls.Add(Stat("dash_paid", out _paid), 3, 0);
            stats.Controls.Add(Stat("dash_remaining", out _remaining), 4, 0);
            root.Controls.Add(stats, 0, 1);

            TableLayoutPanel body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Margin = new Padding(0, 12, 0, 0) };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));

            TableLayoutPanel left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 0) };
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, (float)(190 * Math.Max(1f, FontManager.Scale))));
            left.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            left.Controls.Add(BuildFinance(), 0, 0);
            left.Controls.Add(BuildChart(), 0, 1);

            TableLayoutPanel right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.Transparent, Margin = new Padding(0) };
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            right.Controls.Add(GridCard("dash_recent_enrollments", out _gridEnroll), 0, 0);
            right.Controls.Add(GridCard("dash_recent_payments", out _gridPay), 0, 1);

            body.Controls.Add(left, 0, 0);
            body.Controls.Add(right, 1, 0);
            root.Controls.Add(body, 0, 2);
            Controls.Add(root);
        }

        private static TableLayoutPanel Row(int n)
        {
            TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = n, RowCount = 1, BackColor = Color.Transparent, Margin = new Padding(0) };
            for (int i = 0; i < n; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / n));
            return t;
        }

        private static CardPanel Stat(string captionKey, out Label value)
        {
            CardPanel c = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 0) };
            Label cap = new Label { Text = L.T(captionKey), Dock = DockStyle.Top, Height = 26, ForeColor = Theme.Muted, Font = FontManager.Regular(10f), BackColor = Color.Transparent };
            value = new Label { Text = "0", Dock = DockStyle.Fill, ForeColor = Theme.Dark, Font = FontManager.Bold(16f), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent, AutoEllipsis = true };
            if (L.IsRtl) value.TextAlign = ContentAlignment.MiddleRight;
            c.Controls.Add(value);
            c.Controls.Add(cap);
            return c;
        }

        private CardPanel BuildFinance()
        {
            CardPanel c = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 12) };
            Label title = new Label { Text = L.T("dash_finance"), Dock = DockStyle.Top, Height = 30, Font = FontManager.Bold(11f), ForeColor = Theme.Dark, BackColor = Color.Transparent };
            TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Top, Height = (int)(84 * Math.Max(1f, FontManager.Scale)), ColumnCount = 2, RowCount = 3, BackColor = Color.Transparent };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            string[] keys = { "sum_fee", "sum_paid", "sum_remaining" };
            Label[] vals = new Label[3];
            for (int i = 0; i < 3; i++)
            {
                t.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3f));
                t.Controls.Add(new Label { Text = L.T(keys[i]), Dock = DockStyle.Fill, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent }, 0, i);
                vals[i] = new Label { Text = "0", Dock = DockStyle.Fill, ForeColor = Theme.Text, Font = FontManager.Bold(10.5f), TextAlign = L.IsRtl ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft, BackColor = Color.Transparent };
                t.Controls.Add(vals[i], 1, i);
            }
            if (L.IsRtl) foreach (Control x in t.Controls) if (x is Label && x != vals[0] && x != vals[1] && x != vals[2]) ((Label)x).TextAlign = ContentAlignment.MiddleRight;
            _fFees = vals[0]; _fPaid = vals[1]; _fRemaining = vals[2];
            _bar = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Theme.Border, Margin = new Padding(0, 6, 0, 0) };
            _bar.Paint += delegate (object s, PaintEventArgs e)
            {
                int w = (int)(_bar.Width * Math.Max(0, Math.Min(1, _pct)));
                using (SolidBrush b = new SolidBrush(Theme.Primary))
                    e.Graphics.FillRectangle(b, L.IsRtl ? _bar.Width - w : 0, 0, w, _bar.Height);
            };
            _fNote = new Label { Dock = DockStyle.Fill, ForeColor = Theme.Muted, Font = FontManager.Regular(9f), BackColor = Color.Transparent, Padding = new Padding(0, 6, 0, 0) };
            c.Controls.Add(_fNote);
            c.Controls.Add(_bar);
            c.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 6, BackColor = Color.Transparent });
            c.Controls.Add(t);
            c.Controls.Add(title);
            return c;
        }

        private CardPanel BuildChart()
        {
            CardPanel c = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 0) };
            _chartTitle = new Label { Text = L.T("dash_chart"), Dock = DockStyle.Top, Height = 30, Font = FontManager.Bold(11f), ForeColor = Theme.Dark, BackColor = Color.Transparent };
            _chart = new BarChart { Dock = DockStyle.Fill, Font = FontManager.Regular(9f) };
            c.Controls.Add(_chart);
            c.Controls.Add(_chartTitle);
            return c;
        }

        private static CardPanel GridCard(string titleKey, out DataGridView grid)
        {
            CardPanel c = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12) };
            Label title = new Label { Text = L.T(titleKey), Dock = DockStyle.Top, Height = 30, Font = FontManager.Bold(11f), ForeColor = Theme.Dark, BackColor = Color.Transparent };
            grid = UIX.Grid();
            grid.RowTemplate.Height = (int)(30 * Math.Max(1f, FontManager.Scale));
            c.Controls.Add(grid);
            c.Controls.Add(title);
            return c;
        }

        public override void Reload()
        {
            string disp = AppConfig.DisplayCurrency;
            DashboardStats st = Database.GetDashboard(disp);
            _students.Text = st.TotalStudents.ToString();
            _courses.Text = st.TotalCourses.ToString();
            _enrolls.Text = st.TotalEnrollments.ToString();
            _paid.Text = Money.Format(st.TotalPaid, disp);
            _remaining.Text = Money.Format(st.TotalRemaining, disp);
            _fFees.Text = Money.Format(st.TotalFees, disp);
            _fPaid.Text = Money.Format(st.TotalPaid, disp);
            _fRemaining.Text = Money.Format(st.TotalRemaining, disp);
            _pct = st.TotalFees > 0m ? (double)(st.TotalPaid / st.TotalFees) : 0;
            _bar.Invalidate();
            _fNote.Text = L.T("dash_rate") + ": " + Money.RateText(Database.GetRate())
                + (st.LegacyUnknownCurrencyCount > 0 ? "\n" + L.Fmt("dash_legacy_note", st.LegacyUnknownCurrencyCount) : "");

            _chart.Points.Clear();
            foreach (MonthPoint m in st.MonthlyPayments) _chart.Points.Add(new System.Collections.Generic.KeyValuePair<string, decimal>(m.Label, m.Value));
            _chart.RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            _chart.Invalidate();

            DataTable te = UIX.Table("Id", typeof(int), "Student", typeof(string), "Course", typeof(string), "Date", typeof(DateTime), "Fee", typeof(decimal), "Currency", typeof(string));
            te.Columns["Student"].Caption = L.T("col_student"); te.Columns["Course"].Caption = L.T("col_course"); te.Columns["Date"].Caption = L.T("col_date");
            te.Columns["Fee"].Caption = L.T("col_fee"); te.Columns["Currency"].Caption = L.T("col_currency");
            foreach (EnrollmentView e in st.RecentEnrollments) te.Rows.Add(e.Id, e.StudentName, e.CourseName, e.EnrollDate, e.NetFee, Money.Label(e.Currency));
            _gridEnroll.DataSource = te; UIX.FinishGrid(_gridEnroll);

            DataTable tp = UIX.Table("Id", typeof(int), "Student", typeof(string), "Course", typeof(string), "Date", typeof(DateTime), "Amount", typeof(decimal), "Currency", typeof(string));
            tp.Columns["Student"].Caption = L.T("col_student"); tp.Columns["Course"].Caption = L.T("col_course"); tp.Columns["Date"].Caption = L.T("col_date");
            tp.Columns["Amount"].Caption = L.T("col_amount"); tp.Columns["Currency"].Caption = L.T("col_currency");
            foreach (PaymentView p in st.RecentPayments) tp.Rows.Add(p.Id, p.StudentName, p.CourseName, p.Date, p.Amount, Money.Label(p.Currency));
            _gridPay.DataSource = tp; UIX.FinishGrid(_gridPay);
        }
    }
}
