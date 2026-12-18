using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // Full-screen, branded view of one event to show a client in a meeting.
    // No admin clutter: just the event, the venue, travel time and who to contact.
    // Esc (or "Exit") closes it; "Print proposal" opens the booking confirmation.
    internal class PresentationForm : Form
    {
        private readonly EventItem ev;
        private readonly Button btnExit, btnPrint;
        private static readonly Color Back = Color.FromArgb(11, 21, 64);
        private static readonly Color Light = Color.FromArgb(203, 213, 225);
        private static readonly Color Mint = Color.FromArgb(94, 234, 212);

        private static readonly Font HugeFont = new Font("Segoe UI", 40F, FontStyle.Bold);
        private static readonly Font BigNumberFont = new Font("Segoe UI", 44F, FontStyle.Bold);
        private static readonly Font DateFont = new Font("Segoe UI", 17F);
        private static readonly Font CompanyFont = new Font("Segoe UI", 14F, FontStyle.Bold);
        private static readonly Font FactFont = new Font("Segoe UI", 16F, FontStyle.Bold);
        private static readonly Font VenueFont = new Font("Segoe UI", 26F, FontStyle.Bold);

        public PresentationForm(EventItem ev)
        {
            this.ev = ev;
            Text = ev.EventName;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            BackColor = Back;
            DoubleBuffered = true;
            KeyPreview = true;
            ShowInTaskbar = false;

            btnExit = Ui.SmallButton("Exit", false, 90);   // Esc still closes it
            btnExit.BackColor = Back;
            btnExit.ForeColor = Color.White;
            btnExit.FlatAppearance.BorderColor = Color.FromArgb(90, 110, 160);
            btnExit.FlatAppearance.MouseOverBackColor = Color.FromArgb(25, 38, 90);
            btnExit.Click += (sender, e) => Close();
            Controls.Add(btnExit);

            // The only action kept here: print the client document.
            // Enquiry -> proposal, Confirmed -> booking confirmation, otherwise nothing to print.
            btnPrint = Ui.PrimaryButton(ev.Status == "Enquiry" ? "Print proposal" : "Print confirmation", 0, 0, 200);
            btnPrint.Click += (sender, e) => DocumentBuilder.OpenConfirmation(ev, this);
            btnPrint.Visible = ev.Status == "Enquiry" || ev.Status == "Confirmed";
            Controls.Add(btnPrint);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Everything is laid out in a 1200-wide column in the middle of the screen
        private Rectangle Column
        {
            get
            {
                int w = Math.Min(1200, ClientSize.Width - 96);
                int h = 720;
                return new Rectangle((ClientSize.Width - w) / 2, Math.Max(24, (ClientSize.Height - h) / 2), w, h);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (btnExit == null) { return; }
            Rectangle col = Column;
            btnExit.Location = new Point(col.Right - btnExit.Width, col.Y + 4);
            btnPrint.Location = new Point(col.Right - btnPrint.Width, col.Bottom - 46);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle col = Column;

            // Soft decorative circles in the company colour
            using (SolidBrush b = new SolidBrush(Color.FromArgb(55, Theme.Accent))) g.FillEllipse(b, ClientSize.Width - 420, -260, 680, 680);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(30, Theme.Accent))) g.FillEllipse(b, -160, ClientSize.Height - 300, 520, 520);

            ClientItem client = AppData.FindClient(ev.ClientId);
            VenueItem venue = AppData.FindVenue(ev.VenueId);
            StaffItem staff = AppData.FindStaff(ev.StaffId);

            // Top: company + booking ref
            Rectangle logo = new Rectangle(col.X, col.Y, 46, 46);
            using (GraphicsPath p = Ui.RoundedRect(logo, 12))
            using (SolidBrush b = new SolidBrush(Theme.Accent)) g.FillPath(b, p);
            TextRenderer.DrawText(g, AppSettings.Initial, CompanyFont, logo, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, AppSettings.CompanyName, CompanyFont, new Point(col.X + 58, col.Y + 1), Color.White, TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "Prepared for " + (client == null ? "" : client.FullName), Theme.Small, new Point(col.X + 60, col.Y + 27), Light, TextFormatFlags.NoPrefix);
            string refText = "Booking ref  " + ev.BookingRef;
            Size rs = TextRenderer.MeasureText(refText, Theme.BodyBold);
            TextRenderer.DrawText(g, refText, Theme.BodyBold, new Point(col.Right - btnExit.Width - 20 - rs.Width, col.Y + 12), Light);

            // Left: status, name, date, days to go
            int y = col.Y + 110;
            string status = ev.Status.ToUpper();
            Size ss = TextRenderer.MeasureText(status, Theme.SmallBold);
            Rectangle pill = new Rectangle(col.X, y, ss.Width + 26, 28);
            using (GraphicsPath p = Ui.RoundedRect(pill, 14))
            using (SolidBrush b = new SolidBrush(ev.Status == "Cancelled" ? Color.FromArgb(252, 165, 165) : Mint)) g.FillPath(b, p);
            TextRenderer.DrawText(g, status, Theme.SmallBold, pill, Back, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            int leftW = col.Width / 2 - 20;
            TextRenderer.DrawText(g, ev.EventName, HugeFont, new Rectangle(col.X - 4, y + 40, leftW, 70), Color.White,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, ev.EventDate.ToString("dddd d MMMM yyyy"), DateFont, new Point(col.X, y + 116), Color.FromArgb(226, 232, 240));

            int days = (ev.EventDate.Date - DateTime.Today).Days;
            string bigNumber = days > 0 ? days.ToString() : (days == 0 ? "Today" : "Done");
            TextRenderer.DrawText(g, bigNumber, BigNumberFont, new Point(col.X - 6, y + 156), Mint);
            if (days > 0)
            {
                Size ns = TextRenderer.MeasureText(bigNumber, BigNumberFont);
                TextRenderer.DrawText(g, days == 1 ? "day to go" : "days to go", DateFont, new Point(col.X + ns.Width - 10, y + 186), Light);
            }

            // Right: venue card
            Rectangle venueBox = new Rectangle(col.X + col.Width / 2 + 10, col.Y + 96, col.Width / 2 - 10, 250);
            using (GraphicsPath p = Ui.RoundedRect(venueBox, 22))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(26, 42, 102)))
            using (Pen pen = new Pen(Color.FromArgb(40, 255, 255, 255)))
            {
                g.FillPath(b, p);
                g.DrawPath(pen, p);
            }
            Icons.Draw(g, "venues", new Rectangle(venueBox.X + 28, venueBox.Y + 28, 44, 44), Mint);
            TextRenderer.DrawText(g, "YOUR VENUE", Theme.SmallBold, new Point(venueBox.X + 30, venueBox.Y + 96), Mint);
            TextRenderer.DrawText(g, venue == null ? "?" : venue.Name, VenueFont, new Point(venueBox.X + 26, venueBox.Y + 118), Color.White, TextFormatFlags.NoPrefix);
            if (venue != null)
            {
                TextRenderer.DrawText(g, venue.Location + "  ·  room for " + venue.Capacity + " guests", DateFont,
                    new Point(venueBox.X + 30, venueBox.Y + 172), Light, TextFormatFlags.NoPrefix);
            }

            // Four facts
            string[,] facts =
            {
                { "VENUE", venue == null ? "?" : venue.Name, venue == null ? "" : venue.Location },
                { "GUESTS", ev.GuestCount.ToString(), venue == null ? "" : "Room for " + venue.Capacity },
                { "YOUR EVENT", ev.TypeText, ev.BookingRef },
                { "YOUR COORDINATOR", staff == null ? "?" : staff.StaffName, staff == null ? "" : staff.Email }
            };
            int factY = col.Y + 380;
            int factW = (col.Width - 3 * 16) / 4;
            for (int i = 0; i < 4; i++)
            {
                Rectangle box = new Rectangle(col.X + i * (factW + 16), factY, factW, 96);
                using (GraphicsPath p = Ui.RoundedRect(box, 16))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(18, 255, 255, 255)))
                using (Pen pen = new Pen(Color.FromArgb(35, 255, 255, 255)))
                {
                    g.FillPath(b, p);
                    g.DrawPath(pen, p);
                }
                TextRenderer.DrawText(g, facts[i, 0], Theme.SmallBold, new Point(box.X + 18, box.Y + 16), Color.FromArgb(153, 246, 228));
                TextRenderer.DrawText(g, facts[i, 1], FactFont, new Rectangle(box.X + 16, box.Y + 36, box.Width - 30, 30), Color.White,
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, facts[i, 2], Theme.Small, new Rectangle(box.X + 18, box.Y + 68, box.Width - 30, 18), Light,
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            // Suppliers (chips)
            int chipY = col.Y + 512;
            TextRenderer.DrawText(g, "YOUR SUPPLIERS", Theme.SmallBold, new Point(col.X, chipY), Color.FromArgb(153, 246, 228));
            int x = col.X;
            if (ev.VendorIds.Length == 0)
            {
                TextRenderer.DrawText(g, "To be arranged", Theme.Body, new Point(col.X, chipY + 30), Light);
            }
            foreach (int id in ev.VendorIds)
            {
                VendorItem v = AppData.FindVendor(id);
                if (v == null) { continue; }
                string text = v.CompanyName + "  ·  " + v.ServiceType;
                Size cs = TextRenderer.MeasureText(text, Theme.Body);
                Rectangle chip = new Rectangle(x, chipY + 26, cs.Width + 28, 34);
                if (chip.Right > col.X + col.Width / 2 + 60) { break; }
                using (GraphicsPath p = Ui.RoundedRect(chip, 17))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(18, 255, 255, 255)))
                using (Pen pen = new Pen(Color.FromArgb(35, 255, 255, 255)))
                {
                    g.FillPath(b, p);
                    g.DrawPath(pen, p);
                }
                TextRenderer.DrawText(g, text, Theme.Body, chip, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                x = chip.Right + 10;
            }

            // Journey: Enquiry -> Confirmed -> The big day
            string[] steps = { "Enquiry", "Confirmed", "The big day" };
            int reached = ev.Status == "Enquiry" ? 0 : (ev.Status == "Confirmed" ? 1 : (ev.Status == "Completed" ? 2 : -1));
            int sx = col.X + col.Width / 2 + 90;
            int stepW = (col.Right - sx - 40) / 2;
            for (int i = 0; i < 3; i++)
            {
                int cx = sx + i * stepW;
                int cy = chipY + 40;
                bool done = i <= reached;
                if (i < 2)
                {
                    using (Pen pen = new Pen(i < reached ? Mint : Color.FromArgb(60, 255, 255, 255), 3)) g.DrawLine(pen, cx + 20, cy, cx + stepW - 20, cy);
                }
                Rectangle dot = new Rectangle(cx - 17, cy - 17, 34, 34);
                if (done)
                {
                    using (SolidBrush b = new SolidBrush(Mint)) g.FillEllipse(b, dot);
                }
                else
                    using (Pen pen = new Pen(Color.FromArgb(110, 255, 255, 255), 2)) g.DrawEllipse(pen, dot);
                TextRenderer.DrawText(g, done ? "✓" : (i + 1).ToString(), Theme.BodyBold, dot, done ? Back : Light,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                Size ls = TextRenderer.MeasureText(steps[i], Theme.BodyBold);
                TextRenderer.DrawText(g, steps[i], Theme.BodyBold, new Point(cx - ls.Width / 2, cy + 24), done ? Color.White : Light);
            }
        }
    }
}
