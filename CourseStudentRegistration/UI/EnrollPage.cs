using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    /// <summary>Student registration form.</summary>
    public class EnrollPage : Page
    {
        private TextBox _name, _father, _phone, _address, _fee, _discount, _paid, _balance, _notes;
        private ComboBox _course, _currency;
        private DateTimePicker _date;
        private Label _equiv, _rateInfo;
        private readonly ErrorProvider _err = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };
        private List<Course> _courses = new List<Course>();
        private string _prevCur = Cur.AFN;
        private bool _loading;

        public EnrollPage()
        {
            Label title = UIX.Title(L.T("nav_enroll"));
            title.Location = new Point(0, 0);
            Controls.Add(title);

            CardPanel card = new CardPanel { Location = new Point(0, 52), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Height = 570, Padding = new Padding(22, 20, 22, 10) };
            card.Width = 1000;

            const int W = 300;
            _name = UIX.Text(W); _father = UIX.Text(W); _phone = UIX.Text(W); _address = UIX.Text(W * 2 + 18);
            _course = UIX.Combo(W); _currency = UIX.Combo(W); _date = UIX.Date(W);
            _fee = UIX.Text(W); _discount = UIX.Text(W); _paid = UIX.Text(W);
            _balance = UIX.Text(W); _balance.ReadOnly = true; _balance.BackColor = Theme.RowAlt; _balance.TabStop = false;
            _notes = UIX.Text(W * 2 + 18); _notes.Multiline = true; _notes.Height = 64;
            _name.MaxLength = 100; _father.MaxLength = 100; _phone.MaxLength = 30; _address.MaxLength = 200; _notes.MaxLength = 500;

            _currency.Items.Add(Money.Name(Cur.AFN)); _currency.Items.Add(Money.Name(Cur.USD));
            _currency.SelectedIndex = 0;

            FlowLayoutPanel flow = UIX.Flow();
            flow.Dock = DockStyle.Top; flow.AutoSize = false; flow.Height = 380;
            flow.Controls.Add(UIX.Field(L.T("f_student_name"), _name, W));
            flow.Controls.Add(UIX.Field(L.T("f_father_name"), _father, W));
            flow.Controls.Add(UIX.Field(L.T("f_phone"), _phone, W));
            flow.Controls.Add(UIX.Field(L.T("f_address"), _address, W * 2 + 18));
            flow.Controls.Add(UIX.Field(L.T("f_course"), _course, W));
            flow.Controls.Add(UIX.Field(L.T("f_enroll_date"), _date, W));
            flow.Controls.Add(UIX.Field(L.T("f_currency"), _currency, W));
            flow.Controls.Add(UIX.Field(L.T("f_fee"), _fee, W));
            flow.Controls.Add(UIX.Field(L.T("f_discount"), _discount, W));
            flow.Controls.Add(UIX.Field(L.T("f_paid"), _paid, W));
            flow.Controls.Add(UIX.Field(L.T("f_balance"), _balance, W));
            flow.Controls.Add(UIX.Field(L.T("f_notes"), _notes, W * 2 + 18));

            _equiv = new Label { AutoSize = false, Dock = DockStyle.Top, Height = 26, ForeColor = Theme.Muted, BackColor = Color.Transparent };
            _rateInfo = new Label { AutoSize = false, Dock = DockStyle.Top, Height = 26, ForeColor = Theme.Muted, BackColor = Color.Transparent };

            FlowLayoutPanel buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 54, BackColor = Color.Transparent, Padding = new Padding(0, 8, 0, 0) };
            buttons.Controls.Add(UIX.Button(L.T("btn_save"), BtnKind.Primary, OnSave));
            buttons.Controls.Add(UIX.Button(L.T("btn_clear"), BtnKind.Secondary, delegate { ClearForm(); }));
            buttons.Controls.Add(UIX.Button(L.T("btn_cancel"), BtnKind.Secondary, OnCancel));

            card.Controls.Add(buttons);
            card.Controls.Add(_rateInfo);
            card.Controls.Add(_equiv);
            card.Controls.Add(flow);
            Controls.Add(card);
            Resize += delegate { card.Width = Math.Max(660, ClientSize.Width - 4); };

            _course.SelectedIndexChanged += delegate { OnCourseChanged(); };
            _currency.SelectedIndexChanged += delegate { OnCurrencyChanged(); };
            _fee.TextChanged += delegate { Recalc(); };
            _discount.TextChanged += delegate { Recalc(); };
            _paid.TextChanged += delegate { Recalc(); };
        }

        private string CurrentCurrency { get { return _currency.SelectedIndex == 1 ? Cur.USD : Cur.AFN; } }

        public override void Reload()
        {
            _loading = true;
            _courses = Database.GetCourses(true);
            string keep = _course.SelectedItem == null ? null : _course.SelectedItem.ToString();
            _course.Items.Clear();
            foreach (Course c in _courses) _course.Items.Add(c.Name);
            if (keep != null && _course.Items.Contains(keep)) _course.SelectedItem = keep;
            _loading = false;
            _rateInfo.Text = L.T("dash_rate") + ": " + Money.RateText(Database.GetRate());
            Recalc();
        }

        private Course SelectedCourse
        {
            get { return _course.SelectedIndex >= 0 && _course.SelectedIndex < _courses.Count ? _courses[_course.SelectedIndex] : null; }
        }

        private void OnCourseChanged()
        {
            if (_loading) return;
            Course c = SelectedCourse;
            if (c == null) return;
            decimal rate = Database.GetRate();
            _fee.Text = Money.Format(Money.Convert(c.Fee, c.Currency, CurrentCurrency, rate)).Replace(",", "");
            Recalc();
        }

        private void OnCurrencyChanged()
        {
            if (_loading) return;
            string now = CurrentCurrency;
            if (now == _prevCur) return;
            decimal rate = Database.GetRate();
            foreach (TextBox tb in new[] { _fee, _discount, _paid })
            {
                decimal v;
                if (Money.TryParse(tb.Text, out v)) tb.Text = Money.Convert(v, _prevCur, now, rate).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            }
            _prevCur = now;
            Recalc();
        }

        private void Recalc()
        {
            decimal fee = 0, disc = 0, paid = 0;
            Money.TryParse(_fee.Text, out fee); Money.TryParse(_discount.Text, out disc); Money.TryParse(_paid.Text, out paid);
            decimal bal = Math.Max(0m, fee - disc - paid);
            string cur = CurrentCurrency, other = cur == Cur.AFN ? Cur.USD : Cur.AFN;
            decimal rate = Database.GetRate();
            _balance.Text = Money.Format(bal) + " " + Money.Label(cur);
            _equiv.Text = L.T("equiv") + ":  " + L.T("f_fee") + " " + Money.Format(Money.Convert(Math.Max(0m, fee - disc), cur, other, rate), other)
                + "   |   " + L.T("f_paid") + " " + Money.Format(Money.Convert(paid, cur, other, rate), other)
                + "   |   " + L.T("f_balance") + " " + Money.Format(Money.Convert(bal, cur, other, rate), other);
        }

        private bool Check(Control c, bool ok, string key, ref Control first)
        {
            _err.SetError(c, ok ? "" : L.T(key));
            if (!ok && first == null) first = c;
            return ok;
        }

        private bool Validate(out decimal fee, out decimal disc, out decimal paid)
        {
            Control first = null;
            fee = disc = paid = 0m;
            string phone = UIX.Phone(_phone.Text);
            int digits = 0; foreach (char ch in phone) if (char.IsDigit(ch)) digits++;
            bool phoneChars = true; foreach (char ch in phone) if (!(char.IsDigit(ch) || ch == '+' || ch == ' ' || ch == '-')) phoneChars = false;

            Check(_name, _name.Text.Trim().Length >= 2, "v_name", ref first);
            Check(_father, _father.Text.Trim().Length >= 2, "v_father", ref first);
            Check(_phone, phoneChars && digits >= 9 && digits <= 15, "v_phone", ref first);
            Check(_course, SelectedCourse != null, "v_course", ref first);
            bool feeOk = Money.TryParse(_fee.Text, out fee) && fee > 0m;
            Check(_fee, feeOk, "v_fee", ref first);
            bool discOk = string.IsNullOrWhiteSpace(_discount.Text) || Money.TryParse(_discount.Text, out disc);
            Check(_discount, discOk && (!feeOk || disc <= fee), "v_discount", ref first);
            bool paidOk = string.IsNullOrWhiteSpace(_paid.Text) || Money.TryParse(_paid.Text, out paid);
            Check(_paid, paidOk && (!feeOk || paid <= fee - disc), "v_paid", ref first);
            Check(_date, _date.Value.Date <= DateTime.Today.AddDays(1), "v_date", ref first);
            if (first != null) first.Focus();
            return first == null;
        }

        private void OnSave(object sender, EventArgs e)
        {
            decimal fee, disc, paid;
            if (!Validate(out fee, out disc, out paid)) { Msg.Error(Owner, L.T("v_fix_fields")); return; }
            try
            {
                bool existing;
                Student s = new Student { FullName = _name.Text.Trim(), FatherName = _father.Text.Trim(), Phone = UIX.Phone(_phone.Text), Address = _address.Text.Trim() };
                Database.Enroll(s, SelectedCourse.Id, _date.Value.Date, Money.Round(fee), Money.Round(disc), CurrentCurrency, Money.Round(paid), _notes.Text.Trim(), out existing);
                Msg.Info(Owner, existing ? L.T("ok_enrolled_existing") : L.T("ok_enrolled"));
                ClearForm();
            }
            catch (AppException ex) { Msg.Error(Owner, L.T(ex.Key)); }
            catch (Exception ex) { Msg.Error(Owner, L.T("err_unexpected") + "\n" + ex.Message); }
        }

        private bool IsDirty()
        {
            return _name.Text.Length > 0 || _father.Text.Length > 0 || _phone.Text.Length > 0 || _address.Text.Length > 0 || _paid.Text.Length > 0 || _notes.Text.Length > 0;
        }

        private void OnCancel(object sender, EventArgs e)
        {
            if (IsDirty() && !Msg.Confirm(Owner, L.T("confirm_discard"))) return;
            ClearForm();
            GoTo(MainForm.PageDashboard);
        }

        private void ClearForm()
        {
            _loading = true;
            _name.Clear(); _father.Clear(); _phone.Clear(); _address.Clear(); _notes.Clear();
            _fee.Clear(); _discount.Clear(); _paid.Clear();
            _course.SelectedIndex = -1; _date.Value = DateTime.Today;
            _currency.SelectedIndex = AppConfig.DisplayCurrency == Cur.USD ? 1 : 0; _prevCur = CurrentCurrency;
            foreach (Control c in new Control[] { _name, _father, _phone, _course, _fee, _discount, _paid, _date }) _err.SetError(c, "");
            _loading = false;
            Recalc();
            _name.Focus();
        }
    }
}
