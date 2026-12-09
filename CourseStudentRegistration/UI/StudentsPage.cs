using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    public class StudentsPage : Page
    {
        private readonly TextBox _search;
        private readonly ComboBox _course, _balance;
        private readonly DataGridView _grid;
        private readonly Label _count;
        private List<Course> _courses = new List<Course>();
        private bool _loading;

        public StudentsPage()
        {
            _search = UIX.Text(240);
            _course = UIX.Combo(220);
            _balance = UIX.Combo(180);
            _balance.Items.Add(L.T("flt_all")); _balance.Items.Add(L.T("flt_has_balance")); _balance.Items.Add(L.T("flt_no_balance")); _balance.SelectedIndex = 0;
            _grid = UIX.Grid();
            _count = new Label { Dock = DockStyle.Bottom, Height = 28, ForeColor = Theme.Muted, BackColor = Color.Transparent };

            TableLayoutPanel root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(UIX.Title(L.T("nav_students")), 0, 0);

            FlowLayoutPanel bar = UIX.Flow();
            bar.Margin = new Padding(0, 0, 0, 10);
            bar.Controls.Add(UIX.Field(L.T("btn_search"), _search, 240));
            bar.Controls.Add(UIX.Field(L.T("f_course"), _course, 220));
            bar.Controls.Add(UIX.Field(L.T("col_remaining"), _balance, 180));
            FlowLayoutPanel btns = UIX.Flow();
            btns.Margin = new Padding(0, 22, 0, 0);
            btns.Controls.Add(UIX.Button(L.T("btn_profile"), BtnKind.Primary, delegate { OpenProfile(); }));
            btns.Controls.Add(UIX.Button(L.T("btn_edit"), BtnKind.Secondary, OnEdit));
            btns.Controls.Add(UIX.Button(L.T("btn_delete"), BtnKind.Danger, OnDelete));
            btns.Controls.Add(UIX.Button(L.T("nav_enroll"), BtnKind.Secondary, delegate { GoTo(MainForm.PageEnroll); }));
            bar.Controls.Add(btns);
            root.Controls.Add(bar, 0, 1);

            CardPanel card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(1, 1, 1, 1) };
            card.Controls.Add(_grid);
            card.Controls.Add(_count);
            root.Controls.Add(card, 0, 2);
            Controls.Add(root);

            _search.TextChanged += delegate { Fill(); };
            _course.SelectedIndexChanged += delegate { if (!_loading) Fill(); };
            _balance.SelectedIndexChanged += delegate { Fill(); };
            _grid.CellDoubleClick += delegate (object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0) OpenProfile(); };
        }

        public override void Reload()
        {
            _loading = true;
            _courses = Database.GetCourses(false);
            int keep = _course.SelectedIndex;
            _course.Items.Clear(); _course.Items.Add(L.T("flt_all"));
            foreach (Course c in _courses) _course.Items.Add(c.Name);
            _course.SelectedIndex = keep >= 0 && keep < _course.Items.Count ? keep : 0;
            _loading = false;
            Fill();
        }

        private void Fill()
        {
            if (_loading) return;
            string disp = AppConfig.DisplayCurrency;
            List<Student> students = Database.GetStudents();
            ILookup<int, EnrollmentView> en = Database.LoadEnrollments().ToLookup(e => e.StudentId);
            int courseId = _course.SelectedIndex > 0 ? _courses[_course.SelectedIndex - 1].Id : 0;
            string q = Money.NormalizeDigits(_search.Text ?? "").Trim().ToLowerInvariant();

            DataTable t = UIX.Table("Id", typeof(int), "Name", typeof(string), "Father", typeof(string), "Phone", typeof(string), "Address", typeof(string), "Courses", typeof(int), "Remaining", typeof(decimal));
            t.Columns["Name"].Caption = L.T("col_student"); t.Columns["Father"].Caption = L.T("col_father"); t.Columns["Phone"].Caption = L.T("col_phone");
            t.Columns["Address"].Caption = L.T("col_address"); t.Columns["Courses"].Caption = L.T("col_courses_count");
            t.Columns["Remaining"].Caption = L.T("col_remaining") + " (" + Money.Label(disp) + ")";
            foreach (Student s in students)
            {
                if (q.Length > 0 && !(Money.NormalizeDigits(s.FullName + " " + s.FatherName + " " + s.Phone + " " + s.Address).ToLowerInvariant().Contains(q))) continue;
                List<EnrollmentView> list = en[s.Id].ToList();
                if (courseId > 0 && !list.Any(e => e.CourseId == courseId)) continue;
                bool hasBal = list.Any(e => e.Remaining > 0m);
                if (_balance.SelectedIndex == 1 && !hasBal) continue;
                if (_balance.SelectedIndex == 2 && hasBal) continue;
                decimal rem = list.Where(e => !e.CurrencyUnknown).Sum(e => Money.Convert(e.Remaining, e.Currency, disp, e.Rate));
                t.Rows.Add(s.Id, s.FullName, s.FatherName, s.Phone, s.Address, list.Count, rem);
            }
            _grid.DataSource = t; UIX.FinishGrid(_grid);
            _count.Text = L.T("rep_count") + ": " + t.Rows.Count;
        }

        private int Selected()
        {
            int id = UIX.SelectedId(_grid);
            if (id == 0) Msg.Info(Owner, L.T("select_row"));
            return id;
        }

        private void OpenProfile()
        {
            int id = Selected(); if (id == 0) return;
            using (StudentProfileDialog d = new StudentProfileDialog(id)) d.ShowDialog(Owner);
            Fill();
        }

        private void OnEdit(object sender, EventArgs e)
        {
            int id = Selected(); if (id == 0) return;
            Student s = Database.GetStudent(id); if (s == null) return;
            using (StudentEditDialog d = new StudentEditDialog(s)) if (d.ShowDialog(Owner) == DialogResult.OK) Fill();
        }

        private void OnDelete(object sender, EventArgs e)
        {
            int id = Selected(); if (id == 0) return;
            if (!Msg.ConfirmDanger(Owner, L.T("confirm_delete_student"))) return;
            try { Database.DeleteStudent(id); Fill(); Msg.Info(Owner, L.T("ok_deleted")); }
            catch (AppException ex) { Msg.Error(Owner, L.T(ex.Key)); }
        }
    }
}
