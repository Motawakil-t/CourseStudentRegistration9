using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CourseStudentRegistration.Data;
using CourseStudentRegistration.Models;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    public class SettingsPage : Page
    {
        private readonly ComboBox _lang, _disp, _font;
        private readonly TextBox _rate;
        private readonly Label _rateInfo;

        private static readonly string[] LangCodes = { "fa-AF", "ps-AF", "en" };

        public SettingsPage()
        {
            Label title = UIX.Title(L.T("nav_settings"));
            title.Location = new Point(0, 0);
            Controls.Add(title);

            FlowLayoutPanel col = new FlowLayoutPanel { Location = new Point(0, 52), FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Color.Transparent };
            const int CW = 820;

            // language
            _lang = UIX.Combo(300);
            _lang.Items.Add("دری (Dari)"); _lang.Items.Add("پښتو (Pashto)"); _lang.Items.Add("English");
            _lang.SelectedIndex = Math.Max(0, Array.IndexOf(LangCodes, L.Language));
            _lang.SelectionChangeCommitted += OnLanguage;
            col.Controls.Add(Card("set_language", CW, 112, UIX.Field(L.T("set_language_label"), _lang, 300)));

            // currency and rate
            _disp = UIX.Combo(240); _disp.Items.Add(Money.Name(Cur.AFN)); _disp.Items.Add(Money.Name(Cur.USD));
            _disp.SelectedIndex = AppConfig.DisplayCurrency == Cur.USD ? 1 : 0;
            _disp.SelectionChangeCommitted += delegate { AppConfig.SetDisplayCurrency(_disp.SelectedIndex == 1 ? Cur.USD : Cur.AFN); Msg.Info(Owner, L.T("ok_saved")); };
            _rate = UIX.Text(240);
            _rateInfo = new Label { AutoSize = false, Width = CW - 60, Height = 44, ForeColor = Theme.Muted, BackColor = Color.Transparent };
            FlowLayoutPanel curRow = UIX.Flow();
            curRow.Controls.Add(UIX.Field(L.T("set_display_currency"), _disp, 240));
            curRow.Controls.Add(UIX.Field(L.T("set_rate_label"), _rate, 240));
            FlowLayoutPanel rateBtn = UIX.Flow(); rateBtn.Margin = new Padding(0, 22, 0, 0);
            rateBtn.Controls.Add(UIX.Button(L.T("btn_save_rate"), BtnKind.Primary, OnSaveRate));
            curRow.Controls.Add(rateBtn);
            col.Controls.Add(Card("set_currency", CW, 190, curRow, _rateInfo));

            // appearance
            _font = UIX.Combo(300); _font.Items.Add(L.T("set_font_normal")); _font.Items.Add(L.T("set_font_large"));
            _font.SelectedIndex = AppConfig.FontScaleName == "large" ? 1 : 0;
            _font.SelectionChangeCommitted += delegate { AppConfig.SetFontScale(_font.SelectedIndex == 1 ? "large" : "normal"); RebuildAll(); };
            col.Controls.Add(Card("set_appearance", CW, 112, UIX.Field(L.T("set_font_size"), _font, 300)));

            // data
            FlowLayoutPanel dataBtns = UIX.Flow();
            dataBtns.Controls.Add(UIX.Button(L.T("btn_backup"), BtnKind.Primary, OnBackup));
            dataBtns.Controls.Add(UIX.Button(L.T("btn_restore"), BtnKind.Secondary, OnRestore));
            dataBtns.Controls.Add(UIX.Button(L.T("btn_migrate"), BtnKind.Secondary, OnMigrate));
            Label path = new Label { AutoSize = false, Width = CW - 60, Height = 48, ForeColor = Theme.Muted, BackColor = Color.Transparent, Text = L.T("set_data_path") + ": " + Database.DataFile };
            col.Controls.Add(Card("set_data", CW, 160, dataBtns, path));

            // about
            Label about = new Label { AutoSize = false, Width = CW - 60, Height = 56, ForeColor = Theme.Text, BackColor = Color.Transparent,
                Text = L.T("app_name") + "\n" + L.T("version") + ": " + AppConfig.Version + "   |   " + L.T("set_offline_note") };
            col.Controls.Add(Card("set_about", CW, 120, about));
            Controls.Add(col);
        }

        private static CardPanel Card(string titleKey, int width, int height, params Control[] content)
        {
            CardPanel c = new CardPanel { Width = width, Height = height, Margin = new Padding(0, 0, 0, 14), Padding = new Padding(22, 16, 22, 10) };
            FlowLayoutPanel f = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
            foreach (Control x in content) f.Controls.Add(x);
            c.Controls.Add(f);
            c.Controls.Add(new Label { Text = L.T(titleKey), Dock = DockStyle.Top, Height = 32, Font = FontManager.Bold(11.5f), ForeColor = Theme.Dark, BackColor = Color.Transparent });
            return c;
        }

        public override void Reload()
        {
            _rate.Text = Money.Format(Database.GetRate()).Replace(",", "");
            _rateInfo.Text = L.T("set_rate_note");
        }

        private void OnLanguage(object s, EventArgs e)
        {
            AppConfig.SetLanguage(LangCodes[Math.Max(0, _lang.SelectedIndex)]);
            RebuildAll();       // whole window is rebuilt in the new language and direction, no restart needed
        }

        private void OnSaveRate(object s, EventArgs e)
        {
            decimal r;
            if (!Money.TryParse(_rate.Text, out r) || r <= 0m || r > 100000m) { Msg.Error(Owner, L.T("v_rate")); return; }
            if (!Msg.Confirm(Owner, L.T("confirm_rate"))) return;
            try { Database.SetRate(Money.Round(r)); Msg.Info(Owner, L.T("ok_saved")); }
            catch (AppException ex) { Msg.Error(Owner, L.T(ex.Key)); }
        }

        private void OnBackup(object s, EventArgs e)
        {
            using (SaveFileDialog d = new SaveFileDialog { Filter = "Backup (*.db)|*.db", FileName = "course-manager-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".db", Title = L.T("btn_backup") })
                if (d.ShowDialog(Owner) == DialogResult.OK)
                {
                    try { BackupService.BackupTo(d.FileName); Msg.Info(Owner, L.T("ok_backup") + "\n" + d.FileName); }
                    catch (AppException ex) { Msg.Error(Owner, L.T(ex.Key)); }
                    catch (Exception ex) { Msg.Error(Owner, L.T("err_backup_failed") + "\n" + ex.Message); }
                }
        }

        private void OnRestore(object s, EventArgs e)
        {
            using (OpenFileDialog d = new OpenFileDialog { Filter = "Backup (*.db)|*.db", Title = L.T("btn_restore") })
            {
                if (d.ShowDialog(Owner) != DialogResult.OK) return;
                if (!Msg.ConfirmDanger(Owner, L.T("confirm_restore"))) return;
                try
                {
                    string safety = BackupService.Restore(d.FileName);
                    AppConfig.Load();
                    Msg.Info(Owner, L.T("ok_restore") + "\n" + safety);
                    RebuildAll();
                }
                catch (AppException ex) { Msg.Error(Owner, L.T(ex.Key)); }
                catch (Exception ex) { Msg.Error(Owner, L.T("err_unexpected") + "\n" + ex.Message); }
            }
        }

        private void OnMigrate(object s, EventArgs e)
        {
            string conn;
            using (BaseDialog d = new BaseDialog(L.T("btn_migrate")))
            {
                Label help = new Label { Text = L.T("migrate_help"), AutoSize = false, Location = new Point(20, 16), Size = new Size(500, 96), BackColor = Color.Transparent };
                TextBox tb = UIX.Text(500); tb.Location = new Point(20, 118); tb.Text = LegacyMigration.DefaultConnection; tb.RightToLeft = RightToLeft.No;
                d.Controls.Add(help); d.Controls.Add(tb);
                d.ClientSize = new Size(540, 170 + d.ButtonBar.Height);
                RoundButton go = UIX.Button(L.T("btn_migrate_start"), BtnKind.Primary, delegate { d.DialogResult = DialogResult.OK; });
                RoundButton no = UIX.Button(L.T("btn_cancel"), BtnKind.Secondary, delegate { d.DialogResult = DialogResult.Cancel; });
                d.ButtonBar.Controls.Add(go); d.ButtonBar.Controls.Add(no);
                if (d.ShowDialog(Owner) != DialogResult.OK) return;
                conn = tb.Text;
            }
            try
            {
                Cursor = Cursors.WaitCursor;
                MigrationResult r = LegacyMigration.Run(conn);
                Cursor = Cursors.Default;
                Msg.Info(Owner, L.Fmt("migrate_done", r.Found, r.Students, r.Courses, r.Enrollments, r.Payments, r.Skipped));
            }
            catch (AppException ex) { Cursor = Cursors.Default; Msg.Error(Owner, L.T(ex.Key) + (ex.Detail.Length > 0 ? "\n\n" + ex.Detail : "")); }
            catch (Exception ex) { Cursor = Cursors.Default; Msg.Error(Owner, L.T("err_unexpected") + "\n" + ex.Message); }
        }
    }
}
