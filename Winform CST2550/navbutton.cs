using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // One item of the sidebar menu: rounded highlight, icon, name and an optional badge.
    // It is drawn by hand so it can look modern; it still works like a normal button.
    internal class NavButton : Button
    {
        private bool hovering;

        public string PageName { get; private set; }
        public string IconName { get; private set; }
        public bool Active { get; set; }
        public string Badge { get; set; }   // e.g. "3", or null for none

        public NavButton(string pageName, string iconName)
        {
            PageName = pageName;
            IconName = iconName;
            Text = pageName;
            Size = new Size(212, 44);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Theme.Sidebar);

            // Highlight behind the active (or hovered) item
            if (Active || hovering)
            {
                using (GraphicsPath path = Ui.RoundedRect(new Rectangle(0, 0, Width - 1, Height - 1), 10))
                using (SolidBrush brush = new SolidBrush(Active ? Theme.Accent : Theme.SidebarHover))
                {
                    g.FillPath(brush, path);
                }
            }

            Color colour = Active ? Color.White : Theme.SidebarText;
            Icons.Draw(g, IconName, new Rectangle(14, (Height - 20) / 2, 20, 20), colour);
            TextRenderer.DrawText(g, Text, Theme.Nav, new Rectangle(46, 0, Width - 90, Height), colour,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);

            // Small yellow badge on the right, e.g. number of enquiries
            if (!string.IsNullOrEmpty(Badge))
            {
                Size size = TextRenderer.MeasureText(Badge, Theme.SmallBold);
                Rectangle pill = new Rectangle(Width - 14 - Math.Max(22, size.Width + 10), (Height - 20) / 2,
                    Math.Max(22, size.Width + 10), 20);
                using (GraphicsPath path = Ui.RoundedRect(pill, 10))
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(217, 119, 6)))
                {
                    g.FillPath(brush, path);
                }
                TextRenderer.DrawText(g, Badge, Theme.SmallBold, pill, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            if (Focused && ShowFocusCues)
            {
                using (Pen pen = new Pen(Color.FromArgb(120, 255, 255, 255)) { DashStyle = DashStyle.Dot })
                {
                    g.DrawRectangle(pen, 2, 2, Width - 5, Height - 5);
                }
            }
        }
    }
}
