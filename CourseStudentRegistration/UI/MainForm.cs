using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    /// <summary>Base class of every page shown in the main window.</summary>
    public abstract class Page : UserControl
    {
        public event Action<int> NavigateRequested;
        public event Action RebuildRequested;

        protected Page()
        {
            BackColor = Theme.Background;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            AutoScrollMinSize = new Size(900, 560);
        }

        public abstract void Reload();
        protected void GoTo(int index) { if (NavigateRequested != null) NavigateRequested(index); }
        protected void RebuildAll() { if (RebuildRequested != null) RebuildRequested(); }
        protected IWin32Window Owner { get { return FindForm(); } }
    }

    public class MainForm : Form
    {
        public const int PageDashboard = 0, PageEnroll = 1, PageStudents = 2, PageCourses = 3, PagePayments = 4, PageReports = 5, PageSettings = 6;

        private Panel _side, _content;
        private readonly List<NavItem> _items = new List<NavItem>();
        private readonly List<Page> _pages = new List<Page>();
        private int _current = -1;

        public MainForm()
        {
            Text = L.T("app_name");
            MinimumSize = new Size(1040, 660);
            Size = new Size(1320, 800);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            Build(PageDashboard);
            KeyDown += OnShortcut;
            FormClosing += delegate { try { BackupService.AutoBackup(); } catch { /* never block closing */ } };
        }

        private void OnShortcut(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D7) { Navigate(e.KeyCode - Keys.D1); e.Handled = true; }
        }

        private void Build(int pageIndex)
        {
            SuspendLayout();
            Control[] old = new Control[Controls.Count]; Controls.CopyTo(old, 0);
            foreach (Control c in old) { Controls.Remove(c); c.Dispose(); }
            _items.Clear(); _pages.Clear(); _current = -1;

            bool rtl = L.IsRtl;
            RightToLeft = rtl ? RightToLeft.Yes : RightToLeft.No;
            RightToLeftLayout = false;
            Font = FontManager.Regular(10f);
            Text = L.T("app_name");
            BackColor = Theme.Background;

            _content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(22, 18, 22, 14) };
            _side = new Panel { Dock = rtl ? DockStyle.Right : DockStyle.Left, Width = (int)(236 * Math.Min(1.15f, FontManager.Scale)), BackColor = Theme.Dark };
            Controls.Add(_content);
            Controls.Add(_side);

            Label brand = new Label
            {
                Text = L.T("app_name"), Dock = DockStyle.Top, Height = 84, ForeColor = Color.White, BackColor = Theme.Dark,
                Font = FontManager.Bold(13f), TextAlign = ContentAlignment.MiddleCenter, Padding = new Padding(8, 0, 8, 0)
            };
            Label ver = new Label
            {
                Text = L.T("version") + " " + AppConfig.Version, Dock = DockStyle.Bottom, Height = 36, ForeColor = Theme.Light,
                BackColor = Theme.Dark, Font = FontManager.Regular(9f), TextAlign = ContentAlignment.MiddleCenter
            };

            string[] names = { "nav_dashboard", "nav_enroll", "nav_students", "nav_courses", "nav_payments", "nav_reports", "nav_settings" };
            IconKind[] icons = { IconKind.Dashboard, IconKind.Enroll, IconKind.Students, IconKind.Courses, IconKind.Payments, IconKind.Reports, IconKind.Settings };
            Page[] pages = { new DashboardPage(), new EnrollPage(), new StudentsPage(), new CoursesPage(), new PaymentsPage(), new ReportsPage(), new SettingsPage() };

            Panel nav = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Dark, Padding = new Padding(0, 6, 0, 0) };
            for (int i = names.Length - 1; i >= 0; i--)
            {
                int idx = i;
                NavItem it = new NavItem { Text = L.T(names[i]), Icon = icons[i], Dock = DockStyle.Top, Font = FontManager.Regular(10.5f), Height = (int)(46 * Math.Max(1f, FontManager.Scale)), RightToLeft = RightToLeft };
                it.Click += delegate { Navigate(idx); };
                nav.Controls.Add(it);
                _items.Insert(0, it);
            }
            _side.Controls.Add(nav);
            _side.Controls.Add(ver);
            _side.Controls.Add(brand);

            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].Visible = false;
                pages[i].NavigateRequested += Navigate;
                pages[i].RebuildRequested += OnRebuild;
                _content.Controls.Add(pages[i]);
                _pages.Add(pages[i]);
            }
            ResumeLayout(true);
            Navigate(pageIndex);
        }

        private void OnRebuild()
        {
            int keep = _current;
            BeginInvoke(new Action(delegate { Build(keep < 0 ? PageDashboard : keep); }));
        }

        public void Navigate(int index)
        {
            if (index < 0 || index >= _pages.Count) return;
            for (int i = 0; i < _pages.Count; i++)
            {
                _pages[i].Visible = i == index;
                _items[i].Active = i == index;
                _items[i].Invalidate();
            }
            _current = index;
            try { _pages[index].Reload(); }
            catch (Exception ex) { Msg.Error(this, ex.Message); }
            _pages[index].Focus();
        }
    }
}
