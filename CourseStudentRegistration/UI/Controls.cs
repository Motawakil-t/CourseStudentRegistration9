using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using CourseStudentRegistration.Services;

namespace CourseStudentRegistration.UI
{
    public enum BtnKind { Primary, Secondary, Danger }

    public static class GfxUtil
    {
        public static GraphicsPath Round(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    /// <summary>Plain rounded button with three kinds. No animation, no shadow.</summary>
    public class RoundButton : Button
    {
        public BtnKind Kind { get; set; }
        private bool _hover, _down;

        public RoundButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Height = 38;
            MinimumSize = new Size(90, 38);
            Cursor = Cursors.Hand;
            Margin = new Padding(0, 0, 8, 0);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs pe)
        {
            Graphics g = pe.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill, border, text;
            if (!Enabled) { fill = Color.FromArgb(232, 235, 240); border = fill; text = Color.FromArgb(150, 158, 170); }
            else if (Kind == BtnKind.Primary)
            {
                fill = _down ? Theme.Dark : (_hover ? ControlPaint.Dark(Theme.Primary, 0.08f) : Theme.Primary);
                border = fill; text = Color.White;
            }
            else if (Kind == BtnKind.Danger)
            {
                fill = _hover ? Color.FromArgb(253, 236, 234) : Color.White; border = Theme.Danger; text = Theme.Danger;
            }
            else
            {
                fill = _down ? Theme.Selection : (_hover ? Theme.HeaderBack : Color.White); border = Theme.Border; text = Theme.Dark;
            }
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = GfxUtil.Round(r, Theme.Radius))
            using (SolidBrush b = new SolidBrush(fill))
            using (Pen p = new Pen(border))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            TextFormatFlags f = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (RightToLeft == RightToLeft.Yes) f |= TextFormatFlags.RightToLeft;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(6, 0, Width - 12, Height), text, f);
            if (Focused && ShowFocusCues)
                using (Pen fp = new Pen(Theme.Light) { DashStyle = DashStyle.Dot })
                    g.DrawRectangle(fp, 3, 3, Width - 7, Height - 7);
        }
    }

    /// <summary>White panel with a thin border and mild rounded corners.</summary>
    public class CardPanel : Panel
    {
        public CardPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Padding = new Padding(16);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = GfxUtil.Round(new Rectangle(0, 0, Width - 1, Height - 1), Theme.Radius))
            using (SolidBrush b = new SolidBrush(Theme.Surface))
            using (Pen p = new Pen(Theme.Border))
            {
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
        }
    }

    /// <summary>Navigation entry in the side bar.</summary>
    public class NavItem : Control
    {
        public IconKind Icon { get; set; }
        public bool Active { get; set; }
        private bool _hover;

        public NavItem()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            Height = 46; Cursor = Cursors.Hand; TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty); base.OnKeyDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Dark);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color fill = Active ? Theme.Primary : (_hover ? Theme.SideHover : Theme.Dark);
            Rectangle r = new Rectangle(8, 2, Width - 16, Height - 4);
            using (GraphicsPath path = GfxUtil.Round(r, Theme.Radius))
            using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, path);
            bool rtl = RightToLeft == RightToLeft.Yes;
            int iconX = rtl ? r.Right - 14 - 20 : r.X + 14;
            Icons.Draw(g, Icon, new Rectangle(iconX, (Height - 20) / 2, 20, 20), Active ? Color.White : Color.FromArgb(214, 232, 252));
            Rectangle tr = rtl ? new Rectangle(r.X + 6, 0, r.Width - 54, Height) : new Rectangle(r.X + 46, 0, r.Width - 54, Height);
            TextFormatFlags f = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (rtl) f |= TextFormatFlags.RightToLeft | TextFormatFlags.Right;
            TextRenderer.DrawText(g, Text, Font, tr, Active ? Color.White : Color.FromArgb(226, 238, 252), f);
            if (Focused)
                using (Pen fp = new Pen(Theme.Light) { DashStyle = DashStyle.Dot }) g.DrawRectangle(fp, r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3);
        }
    }

    /// <summary>Very small bar chart: last months of payments.</summary>
    public class BarChart : Control
    {
        public List<KeyValuePair<string, decimal>> Points = new List<KeyValuePair<string, decimal>>();
        public string Caption = "";

        public BarChart()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Points.Count == 0) return;
            Rectangle area = new Rectangle(8, 8, Width - 16, Height - 40);
            decimal max = 0m;
            foreach (KeyValuePair<string, decimal> p in Points) if (p.Value > max) max = p.Value;
            using (Pen grid = new Pen(Theme.Border))
                for (int i = 0; i <= 3; i++) g.DrawLine(grid, area.X, area.Bottom - i * area.Height / 3, area.Right, area.Bottom - i * area.Height / 3);
            int n = Points.Count;
            int slot = area.Width / n;
            int barW = Math.Max(14, slot / 2);
            bool rtl = RightToLeft == RightToLeft.Yes;
            for (int i = 0; i < n; i++)
            {
                int idx = rtl ? n - 1 - i : i;
                KeyValuePair<string, decimal> p = Points[idx];
                int h = max > 0m ? (int)((double)(p.Value / max) * (area.Height - 18)) : 0;
                int x = area.X + i * slot + (slot - barW) / 2;
                Rectangle bar = new Rectangle(x, area.Bottom - h, barW, h);
                if (h > 0)
                    using (SolidBrush b = new SolidBrush(idx == n - 1 ? Theme.Primary : Theme.Light)) g.FillRectangle(b, bar);
                if (p.Value > 0m)
                    TextRenderer.DrawText(g, Money.Format(p.Value).Replace(".00", ""), Font, new Rectangle(x - slot / 2 + barW / 2, area.Bottom - h - 20, slot, 18), Theme.Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, p.Key, Font, new Rectangle(x - slot / 2 + barW / 2, area.Bottom + 6, slot, 22), Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }
}
