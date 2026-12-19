using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // One number card on the dashboard, e.g. "Confirmed 3".
    // The number counts up from 0 when it is set, and a small icon sits top-right.
    internal class StatCard : RoundedPanel
    {
        private readonly Label lblValue;
        private readonly Label lblNote;
        private readonly Color numberColour;
        private readonly string icon;

        private readonly Timer countTimer;
        private int target;
        private int step;
        private bool hovering;

        public event Action Clicked;   // the dashboard opens the matching Events list

        public StatCard(string title, Color numberColour, string icon)
        {
            this.numberColour = numberColour;
            this.icon = icon;
            Size = new Size(200, 124);
            Margin = new Padding(0, 0, 16, 0);

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblTitle.ForeColor = Theme.TextMuted;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(18, 16);
            Controls.Add(lblTitle);

            lblValue = new Label();
            lblValue.Text = "0";
            lblValue.Font = new Font("Segoe UI", 26F, FontStyle.Bold);
            lblValue.ForeColor = numberColour;
            lblValue.AutoSize = true;
            lblValue.Location = new Point(13, 42);
            Controls.Add(lblValue);

            lblNote = new Label();
            lblNote.Font = Theme.Small;
            lblNote.ForeColor = Theme.TextMuted;
            lblNote.AutoSize = false;
            lblNote.AutoEllipsis = true;
            lblNote.Location = new Point(18, 92);
            lblNote.Size = new Size(Width - 30, 18);
            lblNote.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
            Controls.Add(lblNote);

            // Count-up animation: a few steps every 30 ms
            countTimer = new Timer();
            countTimer.Interval = 30;
            countTimer.Tick += CountTimer_Tick;

            // The whole card is clickable, including the text on it
            Cursor = Cursors.Hand;
            foreach (Control c in new Control[] { this, lblTitle, lblValue, lblNote })
            {
                c.Click += (sender, e) => { if (Clicked != null) Clicked(); };
                c.MouseEnter += (sender, e) => { hovering = true; Invalidate(); };
                c.MouseLeave += (sender, e) => { hovering = ClientRectangle.Contains(PointToClient(MousePosition)); Invalidate(); };
            }
        }

        // Sets the number and runs the count-up animation
        public void SetValue(int value)
        {
            target = value;
            step = 0;
            lblValue.Text = "0";
            countTimer.Start();
        }

        // The small grey line under the number
        public void SetNote(string note)
        {
            lblNote.Text = note;
        }

        private void CountTimer_Tick(object sender, EventArgs e)
        {
            step++;
            double progress = Math.Min(1.0, step / 20.0);
            double eased = 1 - Math.Pow(1 - progress, 3);    // starts fast, slows down at the end
            lblValue.Text = ((int)Math.Round(target * eased)).ToString();
            if (progress >= 1.0) { countTimer.Stop(); }
        }

        // Draws the rounded icon tile in the top-right corner
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Rectangle tile = new Rectangle(Width - 18 - 32, 13, 32, 32);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Ui.RoundedRect(tile, 8))
            using (SolidBrush brush = new SolidBrush(Theme.Mix(numberColour, Theme.CardBack, 0.14)))
            {
                e.Graphics.FillPath(brush, path);
            }
            Icons.Draw(e.Graphics, icon, new Rectangle(tile.X + 7, tile.Y + 7, 18, 18), numberColour);

            // Accent outline while the mouse is over the card
            if (hovering)
            {
                using (GraphicsPath path = Ui.RoundedRect(new Rectangle(1, 1, Width - 3, Height - 6), Radius))
                using (Pen pen = new Pen(Theme.Accent, 2))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { countTimer.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
