using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // Month calendar of events (shown on the Events page when "Calendar" is picked).
    // Click a day to see it on the right; double-click an empty day to book it.
    // The right-hand card also shows every active venue's availability that day for the
    // number of guests typed in "Guests": green available, orange enquiry (still available),
    // grey too small to confirm, red reserved. Clicking a venue opens the event form with
    // that venue, date and guest count filled in.
    internal class CalendarView : Panel
    {
        private DateTime month;          // first day of the month shown
        private DateTime selected;       // the day shown on the right
        private DateTime? hoverDay;

        private readonly RoundedPanel monthCard;
        private readonly RoundedPanel dayCard;
        private readonly Label lblMonth;
        private readonly Button btnNewOnDay;

        private readonly List<KeyValuePair<Rectangle, DateTime>> cells = new List<KeyValuePair<Rectangle, DateTime>>();
        private readonly List<KeyValuePair<Rectangle, int>> dayEvents = new List<KeyValuePair<Rectangle, int>>();
        private readonly List<KeyValuePair<Rectangle, int>> venueRows = new List<KeyValuePair<Rectangle, int>>();
        private readonly NumericUpDown numGuests;

        public event Action<int> OpenEvent;          // event ID
        public event Action<DateTime> NewEventOn;    // date
        public event Action<int, DateTime, int> BookVenue;   // venue ID, date, guests

        // Availability colours
        private static readonly Color AvailableColour = Color.FromArgb(22, 163, 74);
        private static readonly Color ReservedColour = Color.FromArgb(220, 38, 38);
        private static readonly Color EnquiryColour = Color.FromArgb(217, 119, 6);
        private static readonly Color TooSmallColour = Color.FromArgb(148, 163, 184);

        private static readonly Font ChipFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        private static readonly Font ChipStrike = new Font("Segoe UI", 8.5F, FontStyle.Bold | FontStyle.Strikeout);
        private static readonly Font DayTitleFont = new Font("Segoe UI", 15F, FontStyle.Bold);

        public CalendarView()
        {
            BackColor = Theme.PageBack;
            month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            selected = DateTime.Today;

            // Month card
            monthCard = new RoundedPanel();
            monthCard.Paint += MonthCard_Paint;
            monthCard.MouseClick += MonthCard_MouseClick;
            monthCard.MouseDoubleClick += MonthCard_MouseDoubleClick;
            monthCard.MouseMove += MonthCard_MouseMove;
            Controls.Add(monthCard);

            Button btnPrev = Ui.SmallButton("‹", false, 36);
            btnPrev.Location = new Point(20, 16);
            btnPrev.AccessibleName = "Previous month";
            btnPrev.Click += (sender, e) => { month = month.AddMonths(-1); monthCard.Invalidate(); UpdateMonthLabel(); };
            monthCard.Controls.Add(btnPrev);

            Button btnNext = Ui.SmallButton("›", false, 36);
            btnNext.Location = new Point(62, 16);
            btnNext.AccessibleName = "Next month";
            btnNext.Click += (sender, e) => { month = month.AddMonths(1); monthCard.Invalidate(); UpdateMonthLabel(); };
            monthCard.Controls.Add(btnNext);

            lblMonth = new Label();
            lblMonth.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            lblMonth.ForeColor = Theme.TextDark;
            lblMonth.AutoSize = true;
            lblMonth.Location = new Point(108, 18);
            monthCard.Controls.Add(lblMonth);

            Button btnToday = Ui.SmallButton("Today", false, 80);
            btnToday.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnToday.Click += (sender, e) =>
            {
                month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                selected = DateTime.Today;
                UpdateMonthLabel();
                monthCard.Invalidate();
                dayCard.Invalidate();
            };
            monthCard.Controls.Add(btnToday);

            // Guest count used for the venue availability colours
            Label lblGuests = new Label();
            lblGuests.Text = "Guests";
            lblGuests.Font = Theme.BodyBold;
            lblGuests.ForeColor = Theme.TextMuted;
            lblGuests.AutoSize = true;
            lblGuests.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            monthCard.Controls.Add(lblGuests);

            numGuests = new NumericUpDown();
            numGuests.Minimum = 1;
            numGuests.Maximum = 100000;
            numGuests.Value = 100;
            numGuests.Width = 90;
            numGuests.Font = new Font("Segoe UI", 11F);
            numGuests.BackColor = Theme.InputBack;
            numGuests.ForeColor = Theme.TextDark;
            numGuests.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            numGuests.ValueChanged += (sender, e) => dayCard.Invalidate();
            monthCard.Controls.Add(numGuests);

            monthCard.Resize += (sender, e) =>
            {
                btnToday.Location = new Point(monthCard.Width - 22 - btnToday.Width, 16);
                numGuests.Location = new Point(btnToday.Left - 16 - numGuests.Width, 19);
                lblGuests.Location = new Point(numGuests.Left - 6 - lblGuests.Width, 23);
            };

            // Selected day card
            dayCard = new RoundedPanel();
            dayCard.Paint += DayCard_Paint;
            dayCard.MouseClick += DayCard_MouseClick;
            dayCard.MouseMove += (sender, e) =>
            {
                bool over = false;
                foreach (KeyValuePair<Rectangle, int> d in dayEvents) { if (d.Key.Contains(e.Location)) { over = true; } }
                foreach (KeyValuePair<Rectangle, int> v in venueRows) { if (v.Key.Contains(e.Location)) { over = true; } }
                dayCard.Cursor = over ? Cursors.Hand : Cursors.Default;
            };
            Controls.Add(dayCard);

            btnNewOnDay = Ui.SmallButton("+  New event on this day", true, 250);
            btnNewOnDay.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            btnNewOnDay.Click += (sender, e) => { if (NewEventOn != null) NewEventOn(selected); };
            dayCard.Controls.Add(btnNewOnDay);

            UpdateMonthLabel();
        }

        // Called by the Events page after anything changes
        public void RefreshView()
        {
            monthCard.Invalidate();
            dayCard.Invalidate();
            btnNewOnDay.Visible = selected >= DateTime.Today;
        }

        private void UpdateMonthLabel()
        {
            lblMonth.Text = month.ToString("MMMM yyyy");
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (dayCard == null) { return; }
            int dayW = 300;
            monthCard.Bounds = new Rectangle(0, 0, Width - dayW - 16, Height);
            dayCard.Bounds = new Rectangle(Width - dayW, 0, dayW, Height);
            btnNewOnDay.Location = new Point(20, dayCard.Height - 62);
        }

        // Month grid
        private void MonthCard_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            cells.Clear();

            int left = 20, top = 92, gap = 6;
            int width = monthCard.Width - 40;
            int legendH = 40;

            // Day names, Monday first
            string[] names = { "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN" };
            int cellW = (width - gap * 6) / 7;
            for (int i = 0; i < 7; i++)
            {
                TextRenderer.DrawText(g, names[i], Theme.SmallBold, new Point(left + i * (cellW + gap) + 8, 70), Theme.TextMuted);
            }

            // First Monday on or before the 1st
            int offset = ((int)month.DayOfWeek + 6) % 7;
            DateTime first = month.AddDays(-offset);
            int daysShown = offset + DateTime.DaysInMonth(month.Year, month.Month);
            int rows = (daysShown + 6) / 7;
            int cellH = (monthCard.Height - top - legendH - 10 - gap * (rows - 1)) / rows;

            // Events grouped by day
            Dictionary<DateTime, List<EventItem>> byDay = new Dictionary<DateTime, List<EventItem>>();
            foreach (EventItem ev in AppData.EventsByDate())
            {
                if (!byDay.ContainsKey(ev.EventDate.Date)) { byDay[ev.EventDate.Date] = new List<EventItem>(); }
                byDay[ev.EventDate.Date].Add(ev);
            }

            for (int i = 0; i < rows * 7; i++)
            {
                DateTime day = first.AddDays(i);
                bool inMonth = day.Month == month.Month;
                Rectangle r = new Rectangle(left + (i % 7) * (cellW + gap), top + (i / 7) * (cellH + gap), cellW, cellH);
                cells.Add(new KeyValuePair<Rectangle, DateTime>(r, day));

                bool isSelected = day == selected;
                bool isHover = hoverDay.HasValue && hoverDay.Value == day;
                Color fill = inMonth ? (isHover ? Theme.AccentSoft : Theme.CardBack) : Theme.PageBack;
                using (GraphicsPath path = Ui.RoundedRect(r, 9))
                using (SolidBrush brush = new SolidBrush(fill))
                using (Pen pen = new Pen(isSelected ? Theme.Accent : Theme.Border, isSelected ? 2f : 1f))
                {
                    g.FillPath(brush, path);
                    g.DrawPath(pen, path);
                }

                // Day number (today in a filled circle)
                Rectangle num = new Rectangle(r.X + 6, r.Y + 6, 24, 24);
                if (day == DateTime.Today)
                {
                    using (SolidBrush brush = new SolidBrush(Theme.Accent)) g.FillEllipse(brush, num);
                }
                Color numColour = day == DateTime.Today ? Color.White : (inMonth ? Theme.TextDark : Theme.TextMuted);
                TextRenderer.DrawText(g, day.Day.ToString(), Theme.SmallBold, num, numColour,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                if (isHover && inMonth)
                {
                    TextRenderer.DrawText(g, "+", Theme.Heading, new Point(r.Right - 22, r.Y + 2), Theme.Accent);
                }

                // Up to 2 event chips, then "+N more"
                List<EventItem> list;
                if (!byDay.TryGetValue(day, out list)) { continue; }
                int chipY = r.Y + 34;
                for (int k = 0; k < list.Count && k < 2 && chipY + 20 <= r.Bottom - 4; k++)
                {
                    EventItem ev = list[k];
                    Color back, fore;
                    Ui.GetStatusColours(ev.Status, out back, out fore);
                    Rectangle chip = new Rectangle(r.X + 5, chipY, r.Width - 10, 20);
                    using (GraphicsPath path = Ui.RoundedRect(chip, 5))
                    using (SolidBrush brush = new SolidBrush(back))
                    {
                        g.FillPath(brush, path);
                    }
                    using (SolidBrush bar = new SolidBrush(fore)) g.FillRectangle(bar, chip.X, chip.Y + 3, 3, chip.Height - 6);
                    TextRenderer.DrawText(g, ev.EventName, ev.Status == "Cancelled" ? ChipStrike : ChipFont,
                        new Rectangle(chip.X + 7, chip.Y, chip.Width - 9, chip.Height), fore,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    chipY += 23;
                }
                if (list.Count > 2)
                {
                    TextRenderer.DrawText(g, "+" + (list.Count - 2) + " more", Theme.Small, new Point(r.X + 7, chipY), Theme.TextMuted);
                }
            }

            // Colour legend
            string[] statuses = { "Enquiry", "Confirmed", "Completed", "Cancelled" };
            int x = left;
            int y = monthCard.Height - legendH + 6;
            foreach (string s in statuses)
            {
                Color back, fore;
                Ui.GetStatusColours(s, out back, out fore);
                using (SolidBrush brush = new SolidBrush(fore)) g.FillRectangle(brush, x, y + 5, 10, 10);
                TextRenderer.DrawText(g, s, Theme.Small, new Point(x + 15, y + 1), Theme.TextMuted);
                x += 100;
            }
        }

        private DateTime? DayAt(Point p)
        {
            foreach (KeyValuePair<Rectangle, DateTime> c in cells)
            {
                if (c.Key.Contains(p)) { return c.Value; }
            }
            return null;
        }

        private void MonthCard_MouseMove(object sender, MouseEventArgs e)
        {
            DateTime? day = DayAt(e.Location);
            monthCard.Cursor = day.HasValue ? Cursors.Hand : Cursors.Default;
            if (day != hoverDay)
            {
                hoverDay = day;
                monthCard.Invalidate();
            }
        }

        private void MonthCard_MouseClick(object sender, MouseEventArgs e)
        {
            DateTime? day = DayAt(e.Location);
            if (!day.HasValue) { return; }
            selected = day.Value;
            if (selected.Month != month.Month)
            {
                month = new DateTime(selected.Year, selected.Month, 1);
                UpdateMonthLabel();
            }
            RefreshView();
        }

        // Double-click: open the day's event, or book an empty day
        private void MonthCard_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            DateTime? day = DayAt(e.Location);
            if (!day.HasValue) { return; }
            foreach (EventItem ev in AppData.EventsByDate())
            {
                if (ev.EventDate.Date == day.Value)
                {
                    if (OpenEvent != null) { OpenEvent(ev.EventId); }
                    return;
                }
            }
            if (day.Value >= DateTime.Today && NewEventOn != null) { NewEventOn(day.Value); }
        }

        // Selected day
        private void DayCard_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            dayEvents.Clear();

            TextRenderer.DrawText(g, "SELECTED DAY", Theme.SmallBold, new Point(20, 20), Theme.TextMuted);
            TextRenderer.DrawText(g, selected.ToString("dddd d MMMM"), DayTitleFont, new Point(18, 40), Theme.TextDark);

            int y = 84;
            List<int> bookedVenues = new List<int>();
            foreach (EventItem ev in AppData.EventsByDate())
            {
                if (ev.EventDate.Date != selected) { continue; }
                if (ev.Status != "Cancelled") { bookedVenues.Add(ev.VenueId); }

                Color back, fore;
                Ui.GetStatusColours(ev.Status, out back, out fore);
                Rectangle box = new Rectangle(18, y, dayCard.Width - 38, 78);
                dayEvents.Add(new KeyValuePair<Rectangle, int>(box, ev.EventId));
                using (GraphicsPath path = Ui.RoundedRect(box, 10))
                using (Pen pen = new Pen(Theme.Border))
                {
                    g.DrawPath(pen, path);
                }
                using (SolidBrush bar = new SolidBrush(fore)) g.FillRectangle(bar, box.X, box.Y + 8, 4, box.Height - 16);
                TextRenderer.DrawText(g, ev.EventName, Theme.BodyBold, new Rectangle(box.X + 14, box.Y + 8, box.Width - 20, 20),
                    Theme.TextDark, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, AppData.VenueName(ev.VenueId) + " · " + ev.GuestCount + " guests", Theme.Small,
                    new Point(box.X + 14, box.Y + 30), Theme.TextMuted, TextFormatFlags.NoPrefix);
                Size ps = TextRenderer.MeasureText(ev.Status, Theme.SmallBold);
                Rectangle pill = new Rectangle(box.X + 14, box.Y + 50, ps.Width + 16, 20);
                using (GraphicsPath path = Ui.RoundedRect(pill, 10))
                using (SolidBrush brush = new SolidBrush(back))
                {
                    g.FillPath(brush, path);
                }
                TextRenderer.DrawText(g, ev.Status, Theme.SmallBold, pill, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                y += 88;
                if (y > dayCard.Height - 330) { break; }
            }

            if (dayEvents.Count == 0)
            {
                Rectangle empty = new Rectangle(18, y, dayCard.Width - 38, 60);
                using (GraphicsPath path = Ui.RoundedRect(empty, 10))
                using (Pen pen = new Pen(Theme.Border) { DashStyle = DashStyle.Dash })
                {
                    g.DrawPath(pen, path);
                }
                TextRenderer.DrawText(g, "Nothing booked on this day.", Theme.Body, empty, Theme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                y += 70;
            }

            // Venue availability that day for the guests typed above
            // TODO: backend - the team's venue availability method
            venueRows.Clear();
            int guests = (int)numGuests.Value;
            bool bookable = selected >= FormRules.MauritiusToday();
            y += 10;
            using (Pen pen = new Pen(Theme.Border)) g.DrawLine(pen, 18, y, dayCard.Width - 20, y);
            TextRenderer.DrawText(g, "Venues for " + guests + " guests" + (bookable ? " · click to book" : ""),
                Theme.SmallBold, new Point(18, y + 12), Theme.TextMuted);
            y += 38;
            foreach (VenueDayCell cell in AppData.GetVenueAvailability(selected, guests))
            {
                if (y > dayCard.Height - 120) { break; }
                VenueItem v = AppData.FindVenue(cell.VenueId);
                Color colour;
                string text;
                switch (cell.State)
                {
                    case VenueDayStates.Reserved: colour = ReservedColour; text = "Reserved"; break;
                    case VenueDayStates.TooSmall: colour = TooSmallColour; text = "Too small · " + v.Capacity; break;
                    case VenueDayStates.Enquiry: colour = EnquiryColour; text = "Enquiry · still free"; break;
                    default: colour = AvailableColour; text = "Available · " + v.Capacity; break;
                }

                // A reserved venue (or a past day) can't be booked; the rest open the event form
                Rectangle row = new Rectangle(14, y - 4, dayCard.Width - 30, 28);
                if (bookable && cell.State != VenueDayStates.Reserved)
                {
                    venueRows.Add(new KeyValuePair<Rectangle, int>(row, cell.VenueId));
                }

                using (GraphicsPath path = Ui.RoundedRect(new Rectangle(20, y + 3, 12, 12), 3))
                using (SolidBrush brush = new SolidBrush(colour))
                {
                    g.FillPath(brush, path);
                }
                TextRenderer.DrawText(g, v.Name, Theme.Body, new Rectangle(38, y, dayCard.Width - 190, 20), Theme.TextDark,
                    TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, text, Theme.Small, new Rectangle(0, y + 1, dayCard.Width - 22, 20), colour,
                    TextFormatFlags.Right | TextFormatFlags.NoPrefix);
                y += 28;
            }

            // Legend
            y += 4;
            DrawLegendDot(g, 20, y, AvailableColour, "Available");
            DrawLegendDot(g, 104, y, EnquiryColour, "Enquiry");
            DrawLegendDot(g, 178, y, TooSmallColour, "Too small");
            DrawLegendDot(g, 20, y + 20, ReservedColour, "Reserved");
        }

        private static void DrawLegendDot(Graphics g, int x, int y, Color colour, string text)
        {
            using (SolidBrush brush = new SolidBrush(colour)) g.FillEllipse(brush, x, y + 5, 8, 8);
            TextRenderer.DrawText(g, text, Theme.Small, new Point(x + 12, y), Theme.TextMuted);
        }

        private void DayCard_MouseClick(object sender, MouseEventArgs e)
        {
            foreach (KeyValuePair<Rectangle, int> v in venueRows)
            {
                if (v.Key.Contains(e.Location) && BookVenue != null)
                {
                    BookVenue(v.Value, selected, (int)numGuests.Value);
                    return;
                }
            }
            foreach (KeyValuePair<Rectangle, int> d in dayEvents)
            {
                if (d.Key.Contains(e.Location) && OpenEvent != null)
                {
                    OpenEvent(d.Value);
                    return;
                }
            }
        }
    }
}
