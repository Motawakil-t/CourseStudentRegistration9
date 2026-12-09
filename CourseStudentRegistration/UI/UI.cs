using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    /// <summary>Factory helpers so every screen looks the same.</summary>
    public static class UIX
    {
        public static Label Label(string text, bool bold, bool muted)
        {
            return new Label
            {
                Text = text, AutoSize = true, ForeColor = muted ? Theme.Muted : Theme.Text,
                Font = bold ? FontManager.Bold(10f) : FontManager.Regular(10f), BackColor = Color.Transparent
            };
        }

        public static Label Title(string text)
        {
            return new Label { Text = text, AutoSize = true, ForeColor = Theme.Dark, Font = FontManager.Bold(17f), BackColor = Color.Transparent };
        }

        public static RoundButton Button(string text, BtnKind kind, EventHandler onClick)
        {
            RoundButton b = new RoundButton { Text = text, Kind = kind, Font = FontManager.Regular(10f) };
            using (Graphics g = b.CreateGraphics())
            {
                int w = TextRenderer.MeasureText(g, text, b.Font).Width + 36;
                b.Width = Math.Max(96, w);
            }
            b.Height = (int)(38 * Math.Max(1f, FontManager.Scale));
            if (onClick != null) b.Click += onClick;
            return b;
        }

        public static TextBox Text(int width)
        {
            return new TextBox { Width = width, Font = FontManager.Regular(10f), BorderStyle = BorderStyle.FixedSingle, ForeColor = Theme.Text };
        }

        public static ComboBox Combo(int width)
        {
            return new ComboBox { Width = width, Font = FontManager.Regular(10f), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Standard };
        }

        public static DateTimePicker Date(int width)
        {
            return new DateTimePicker { Width = width, Font = FontManager.Regular(10f), Format = DateTimePickerFormat.Short, Value = DateTime.Today };
        }

        /// <summary>A label stacked on top of an input control.</summary>
        public static Panel Field(string caption, Control input, int width)
        {
            Panel p = new Panel { Width = width, Margin = new Padding(0, 0, 18, 12), BackColor = Color.Transparent };
            Label l = Label(caption, false, true);
            l.Location = new Point(0, 0);
            p.Controls.Add(l);
            input.Width = width;
            input.Location = new Point(0, l.PreferredHeight + 6);
            p.Controls.Add(input);
            p.Height = input.Bottom + 2;
            if (L.IsRtl) { l.AutoSize = false; l.Width = width; l.TextAlign = ContentAlignment.TopRight; }
            return p;
        }

        public static FlowLayoutPanel Flow()
        {
            return new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, BackColor = Color.Transparent, Margin = new Padding(0) };
        }

        public static DataGridView Grid()
        {
            DataGridView g = new DataGridView();
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.MultiSelect = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.RowHeadersVisible = false;
            g.BackgroundColor = Theme.Surface;
            g.BorderStyle = BorderStyle.None;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.GridColor = Theme.Border;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersDefaultCellStyle.BackColor = Theme.HeaderBack;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Dark;
            g.ColumnHeadersDefaultCellStyle.Font = FontManager.Bold(10f);
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.HeaderBack;
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = (int)(40 * Math.Max(1f, FontManager.Scale));
            g.DefaultCellStyle.Font = FontManager.Regular(10f);
            g.DefaultCellStyle.ForeColor = Theme.Text;
            g.DefaultCellStyle.BackColor = Theme.Surface;
            g.DefaultCellStyle.SelectionBackColor = Theme.Selection;
            g.DefaultCellStyle.SelectionForeColor = Theme.Text;
            g.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = Theme.RowAlt;
            g.RowTemplate.Height = (int)(36 * Math.Max(1f, FontManager.Scale));
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.AutoGenerateColumns = true;
            return g;
        }

        /// <summary>Applies formatting to numeric/date columns and hides the Id column after binding a DataTable.</summary>
        public static void FinishGrid(DataGridView g)
        {
            DataTable src = g.DataSource as DataTable;
            foreach (DataGridViewColumn c in g.Columns)
            {
                if (src != null && src.Columns.Contains(c.Name)) c.HeaderText = src.Columns[c.Name].Caption;
                if (c.Name == "Id" || c.Name.EndsWith("Id")) { c.Visible = false; continue; }
                c.SortMode = DataGridViewColumnSortMode.Automatic;
                c.MinimumWidth = 70;
                if (c.ValueType == typeof(decimal)) { c.DefaultCellStyle.Format = "#,##0.00"; c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight; }
                else if (c.ValueType == typeof(DateTime)) c.DefaultCellStyle.Format = "yyyy-MM-dd";
                else if (c.ValueType == typeof(int)) c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
        }

        public static int SelectedId(DataGridView g)
        {
            if (g.CurrentRow == null) return 0;
            DataRowView v = g.CurrentRow.DataBoundItem as DataRowView;
            if (v == null || !v.Row.Table.Columns.Contains("Id")) return 0;
            return Convert.ToInt32(v["Id"]);
        }

        public static DataTable Table(params object[] nameType)
        {
            DataTable t = new DataTable();
            for (int i = 0; i + 1 < nameType.Length; i += 2) t.Columns.Add((string)nameType[i], (Type)nameType[i + 1]);
            return t;
        }

        public static string Phone(string s) { return Money.NormalizeDigits(s ?? "").Trim(); }
    }
}
