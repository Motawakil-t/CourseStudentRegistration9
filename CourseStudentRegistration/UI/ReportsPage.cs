using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    public class ReportsPage : Page
    {
        private readonly ComboBox _type;
        private readonly DateTimePicker _from, _to;
        private readonly TextBox _search;
        private readonly DataGridView _grid;
        private readonly Label _summary;
        private ReportResult _last;
        private bool _loading;
        private static readonly ReportType[] Types = { ReportType.Enrollments, ReportType.Students, ReportType.Courses, ReportType.Payments, ReportType.Balances, ReportType.Revenue, ReportType.Daily, ReportType.Monthly, ReportType.Yearly };

        public ReportsPage()
        {
            _type = UIX.Combo(260);
            foreach (ReportType t in Types) _type.Items.Add(ReportService.TypeName(t));
            _type.SelectedIndex = 0;
            _from = UIX.Date(150); _to = UIX.Date(150);
            _from.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _search = UIX.Text(200);
            _grid = UIX.Grid();
            _summary = new Label { Dock = DockStyle.Bottom, Height = 34, ForeColor = Theme.Dark, Font = FontManager.Bold(10.5f), Padding = new Padding(12, 8, 12, 0), BackColor = Color.Transparent };

            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(UIX.Title(L.T("nav_reports")), 0, 0);

            FlowLayoutPanel filters = UIX.Flow();
            filters.Controls.Add(UIX.Field(L.T("rep_type"), _type, 260));
            filters.Controls.Add(UIX.Field(L.T("flt_from"), _from, 150));
            filters.Controls.Add(UIX.Field(L.T("flt_to"), _to, 150));
            filters.Controls.Add(UIX.Field(L.T("btn_search"), _search, 200));
            root.Controls.Add(filters, 0, 1);

            FlowLayoutPanel btns = UIX.Flow();
            btns.Margin = new Padding(0, 0, 0, 10);
            btns.Controls.Add(UIX.Button(L.T("btn_show_report"), BtnKind.Primary, delegate { Run(); }));
            btns.Controls.Add(UIX.Button(L.T("btn_print"), BtnKind.Secondary, OnPrint));
            btns.Controls.Add(UIX.Button(L.T("btn_export"), BtnKind.Secondary, OnExport));
            root.Controls.Add(btns, 0, 2);

            CardPanel card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(1) };
            card.Controls.Add(_grid); card.Controls.Add(_summary);
            root.Controls.Add(card, 0, 3);
            Controls.Add(root);

            _type.SelectedIndexChanged += delegate { if (!_loading) Run(); };
            _from.ValueChanged += delegate { if (!_loading) Run(); };
            _to.ValueChanged += delegate { if (!_loading) Run(); };
            _search.TextChanged += delegate { if (!_loading) Run(); };
        }

        public override void Reload() { Run(); }

        private void Run()
        {
            if (_from.Value.Date > _to.Value.Date) { _summary.Text = L.T("v_date_range"); return; }
            _last = ReportService.Build(Types[Math.Max(0, _type.SelectedIndex)], _from.Value, _to.Value, _search.Text);
            _grid.DataSource = _last.Table; UIX.FinishGrid(_grid);
            _summary.Text = _last.Summary;
        }

        private void OnPrint(object s, EventArgs e)
        {
            if (_last == null) Run();
            if (_last == null) return;
            Exporter.Print(Owner, _last.Table, _last.Title + "  (" + _from.Value.ToString("yyyy-MM-dd") + " - " + _to.Value.ToString("yyyy-MM-dd") + ")", _last.Summary);
        }

        private void OnExport(object s, EventArgs e)
        {
            if (_last == null) Run();
            if (_last == null) return;
            using (SaveFileDialog d = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = _last.Title + "-" + DateTime.Today.ToString("yyyyMMdd") + ".csv", Title = L.T("btn_export") })
                if (d.ShowDialog(Owner) == DialogResult.OK)
                {
                    try { Exporter.ExportCsv(_last.Table, _last.Title, _last.Summary, d.FileName); Msg.Info(Owner, L.T("ok_exported")); }
                    catch (Exception ex) { Msg.Error(Owner, L.T("err_unexpected") + "\n" + ex.Message); }
                }
        }
    }
}
