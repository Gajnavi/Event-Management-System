using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // A panel with rounded corners and a soft shadow: the "card" look used everywhere.
    // Controls placed inside automatically get the card's colour as their background.
    internal class RoundedPanel : Panel
    {
        private Color fill;

        public int Radius { get; set; }
        public bool Shadow { get; set; }

        public RoundedPanel()
        {
            Radius = 14;
            Shadow = true;
            Fill = Theme.CardBack;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        // The card's colour (also given to the controls inside it)
        public Color Fill
        {
            get { return fill; }
            set { fill = value; BackColor = value; Invalidate(); }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.PageBack); // the corners show the page behind
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle body = new Rectangle(1, 1, Width - 3, Height - (Shadow ? 6 : 3));

            // Shadow: a few see-through rounded shapes below the card
            if (Shadow && !Theme.IsDark)
            {
                for (int i = 1; i <= 4; i++)
                {
                    Rectangle s = new Rectangle(body.X, body.Y + i, body.Width, body.Height);
                    using (GraphicsPath path = Ui.RoundedRect(s, Radius))
                    using (SolidBrush brush = new SolidBrush(Color.FromArgb(9 - i, 15, 27, 76)))
                    {
                        g.FillPath(brush, path);
                    }
                }
            }

            using (GraphicsPath path = Ui.RoundedRect(body, Radius))
            using (SolidBrush brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
                Color edge = Theme.IsDark ? Theme.Border : Color.FromArgb(232, 236, 242);
                using (Pen pen = new Pen(edge))
                {
                    g.DrawPath(pen, path);
                }
            }
        }
    }
}
