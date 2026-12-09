using System;
using System.Drawing;
using System.Windows.Forms;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    /// <summary>Base for every pop-up window: same font, direction and colours.</summary>
    public class BaseDialog : Form
    {
        public FlowLayoutPanel ButtonBar;

        public BaseDialog(string title)
        {
            Text = title;
            Font = FontManager.Regular(10f);
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            RightToLeft = L.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            RightToLeftLayout = false;
            KeyPreview = true;
            ButtonBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom, Height = 62, Padding = new Padding(16, 12, 16, 6),
                BackColor = Theme.Background, FlowDirection = FlowDirection.LeftToRight, WrapContents = false
            };
            Controls.Add(ButtonBar);
            KeyDown += delegate (object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape && CancelButton != null) { DialogResult = DialogResult.Cancel; } };
        }
    }

    /// <summary>Message box with translated buttons (the system MessageBox would show the Windows language).</summary>
    public static class Msg
    {
        public static void Info(IWin32Window owner, string text) { Show(owner, text, L.T("app_name"), false, false); }
        public static void Error(IWin32Window owner, string text) { Show(owner, text, L.T("msg_error_title"), false, false); }
        public static bool Confirm(IWin32Window owner, string text) { return Show(owner, text, L.T("msg_confirm_title"), true, false); }
        public static bool ConfirmDanger(IWin32Window owner, string text) { return Show(owner, text, L.T("msg_confirm_title"), true, true); }

        private static bool Show(IWin32Window owner, string text, string title, bool question, bool danger)
        {
            using (BaseDialog d = new BaseDialog(title))
            {
                Font f = FontManager.Regular(10.5f);
                Size sz = TextRenderer.MeasureText(text, f, new Size(400, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
                Label l = new Label { Text = text, Font = f, AutoSize = false, Location = new Point(20, 20), Size = new Size(420, Math.Max(40, sz.Height + 8)), BackColor = Color.Transparent };
                d.Controls.Add(l);
                d.ClientSize = new Size(460, l.Bottom + 20 + d.ButtonBar.Height);
                if (question)
                {
                    RoundButton yes = UIX.Button(L.T("btn_yes"), danger ? BtnKind.Danger : BtnKind.Primary, delegate { d.DialogResult = DialogResult.Yes; });
                    RoundButton no = UIX.Button(L.T("btn_no"), BtnKind.Secondary, delegate { d.DialogResult = DialogResult.No; });
                    d.ButtonBar.Controls.Add(no); d.ButtonBar.Controls.Add(yes);
                    d.AcceptButton = no; d.CancelButton = no;
                }
                else
                {
                    RoundButton ok = UIX.Button(L.T("btn_ok"), BtnKind.Primary, delegate { d.DialogResult = DialogResult.OK; });
                    d.ButtonBar.Controls.Add(ok);
                    d.AcceptButton = ok; d.CancelButton = ok;
                }
                return d.ShowDialog(owner) == DialogResult.Yes;
            }
        }
    }
}
