using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // The dashboard page: greeting, 4 number cards, the "next event" countdown,
    // "needs attention" list, upcoming events table and the status chart.
    // Everything is worked out from the event data each time the page is shown.
    internal class DashboardHome : Panel
    {
        private readonly string userName;
        private readonly Action<string> showEvents;   // opens Events with a status filter

        private readonly Panel content;              // scrolls if the window is small
        private Label lblGreeting, lblDate;
        private Button btnCreate;
        private StatCard cardTotal, cardConfirmed, cardEnquiries, cardCompleted;
        private HeroCard hero;
        private AttentionCard attention;
        private RoundedPanel tableCard;
        private DataGridView grid;
        private LinkLabel lnkViewAll;
        private StatusCard status;

        // Number of "needs attention" items (the dashboard shows it on the bell)
        public int AttentionCount { get { return attention.Count; } }

        public DashboardHome(string userName, Action<string> showEvents)
        {
            this.userName = userName;
            this.showEvents = showEvents;
            BackColor = Theme.PageBack;
            AutoScroll = true;

            content = new Panel();
            content.BackColor = Theme.PageBack;
            content.Location = new Point(0, 0);
            Controls.Add(content);

            Build();
        }

        // Build the parts (positions are set in LayoutParts)
        private void Build()
        {
            lblGreeting = new Label();
            lblGreeting.Font = new Font("Segoe UI", 21F, FontStyle.Bold);
            lblGreeting.ForeColor = Theme.TextDark;
            lblGreeting.AutoSize = true;
            content.Controls.Add(lblGreeting);

            lblDate = new Label();
            lblDate.Font = Theme.Subtitle;
            lblDate.ForeColor = Theme.TextMuted;
            lblDate.AutoSize = true;
            content.Controls.Add(lblDate);

            btnCreate = Ui.PrimaryButton("+  Create Event", 0, 0, 180);
            btnCreate.Click += (sender, e) => CreateEvent();
            content.Controls.Add(btnCreate);

            cardTotal = new StatCard("Total events", Theme.NumberDark, "calendar");
            cardConfirmed = new StatCard("Confirmed", Theme.NumberGreen, "check");
            cardEnquiries = new StatCard("Enquiries", Theme.NumberOrange, "chat");
            cardCompleted = new StatCard("Completed", Theme.NumberBlue, "star");
            content.Controls.Add(cardTotal);
            content.Controls.Add(cardConfirmed);
            content.Controls.Add(cardEnquiries);
            content.Controls.Add(cardCompleted);

            // Clicking a card opens the Events list filtered to that status
            cardTotal.Clicked += () => showEvents("All");
            cardConfirmed.Clicked += () => showEvents("Confirmed");
            cardEnquiries.Clicked += () => showEvents("Enquiry");
            cardCompleted.Clicked += () => showEvents("Completed");

            hero = new HeroCard();
            hero.OpenClicked += OpenEvent;
            hero.PresentClicked += PresentEvent;
            content.Controls.Add(hero);

            attention = new AttentionCard();
            attention.ItemClicked += OpenEvent;
            content.Controls.Add(attention);

            // Upcoming events table
            tableCard = Ui.Card(0, 0, 600, 330);
            content.Controls.Add(tableCard);

            Label lblTable = new Label();
            lblTable.Text = "Upcoming events";
            lblTable.Font = Theme.Heading;
            lblTable.ForeColor = Theme.TextDark;
            lblTable.AutoSize = true;
            lblTable.Location = new Point(20, 18);
            tableCard.Controls.Add(lblTable);

            lnkViewAll = new LinkLabel();
            lnkViewAll.Text = "View all →";
            lnkViewAll.Font = Theme.BodyBold;
            lnkViewAll.LinkColor = Theme.Accent;
            lnkViewAll.ActiveLinkColor = Theme.AccentDark;
            lnkViewAll.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkViewAll.AutoSize = true;
            lnkViewAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lnkViewAll.LinkClicked += (sender, e) => showEvents("All");
            tableCard.Controls.Add(lnkViewAll);

            grid = Ui.MakeGrid();
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Ui.AddIdColumn(grid);
            grid.Columns.Add("Event", "Event");
            grid.Columns.Add("Client", "Client");
            grid.Columns.Add("Venue", "Venue");
            grid.Columns.Add("Date", "Date");
            grid.Columns.Add("Status", "Status");
            grid.Columns["Event"].FillWeight = 150;
            grid.CellDoubleClick += (sender, e) => { if (e.RowIndex >= 0) OpenEvent(Ui.SelectedId(grid)); };
            tableCard.Controls.Add(grid);

            status = new StatusCard();
            content.Controls.Add(status);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutParts();
        }

        // Places every part for the current width (two columns, stacked rows)
        private void LayoutParts()
        {
            if (status == null) { return; }
            // Always leave room for the vertical scroll bar, so no sideways scrolling appears
            int width = Math.Max(900, Width - SystemInformation.VerticalScrollBarWidth - 2);
            int inner = width - 64;
            content.Width = width;

            lblGreeting.Location = new Point(28, 22);
            lblDate.Location = new Point(32, 64);
            btnCreate.Location = new Point(width - 32 - btnCreate.Width, 28);

            int cardW = (inner - 48) / 4;
            StatCard[] cards = { cardTotal, cardConfirmed, cardEnquiries, cardCompleted };
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Bounds = new Rectangle(32 + i * (cardW + 16), 106, cardW, 124);
            }

            int half = (inner - 16) / 2;
            hero.Bounds = new Rectangle(32, 246, half, 240);
            attention.Bounds = new Rectangle(32 + half + 16, 246, inner - half - 16, 240);

            int tableW = (int)((inner - 16) * 0.62);
            // The bottom row grows to fill the window (e.g. when it is maximised)
            int bottomH = Math.Max(330, Height - 502 - 32);
            tableCard.Bounds = new Rectangle(32, 502, tableW, bottomH);
            status.Bounds = new Rectangle(32 + tableW + 16, 502, inner - tableW - 16, bottomH);
            lnkViewAll.Location = new Point(tableCard.Width - 20 - lnkViewAll.Width, 20);
            grid.Bounds = new Rectangle(14, 56, tableCard.Width - 28, tableCard.Height - 70);

            content.Height = 502 + bottomH + 32;
        }

        // Fill everything from the data (called whenever the page is shown)
        public void RefreshData()
        {
            // Events loaded from EventService (AppData.ReloadAsync)
            List<EventItem> byDate = AppData.EventsByDate();
            DateTime today = DateTime.Today;

            // Greeting and date line
            int hour = DateTime.Now.Hour;
            string part = hour < 12 ? "Good morning" : (hour < 18 ? "Good afternoon" : "Good evening");
            string firstName = userName.Split(' ')[0];
            lblGreeting.Text = part + ", " + firstName;

            int thisWeek = 0, upcoming = 0, confirmedSoon = 0, enquiriesSoon = 0, completedThisMonth = 0;
            foreach (EventItem ev in byDate)
            {
                bool active = ev.Status == "Enquiry" || ev.Status == "Confirmed";
                int days = (ev.EventDate.Date - today).Days;
                if (active && days >= 0) { upcoming++; }
                if (active && days >= 0 && days < 7) { thisWeek++; }
                if (ev.Status == "Confirmed" && days >= 0 && days < 7) { confirmedSoon++; }
                if (ev.Status == "Enquiry" && days >= 0 && days < 14) { enquiriesSoon++; }
                if (ev.Status == "Completed" && ev.EventDate.Month == today.Month && ev.EventDate.Year == today.Year) { completedThisMonth++; }
            }
            lblDate.Text = today.ToString("dddd d MMMM yyyy") + "  ·  " + thisWeek + " event" + (thisWeek == 1 ? "" : "s") + " this week";

            // Number cards (they count up)
            cardTotal.SetValue(AppData.Events.Count);
            cardTotal.SetNote(upcoming + " still to come");
            cardConfirmed.SetValue(AppData.CountByStatus("Confirmed"));
            cardConfirmed.SetNote(confirmedSoon + " in the next 7 days");
            cardEnquiries.SetValue(AppData.CountByStatus("Enquiry"));
            cardEnquiries.SetNote(enquiriesSoon + " happening within 14 days");
            cardCompleted.SetValue(AppData.CountByStatus("Completed"));
            cardCompleted.SetNote(completedThisMonth + " this month");

            // Next event (first upcoming one that is still going ahead)
            EventItem next = null;
            foreach (EventItem ev in byDate)
            {
                if (ev.EventDate.Date >= today && (ev.Status == "Confirmed" || ev.Status == "Enquiry")) { next = ev; break; }
            }
            hero.ShowEvent(next);

            attention.SetItems(byDate);

            // Upcoming table
            grid.Rows.Clear();
            foreach (EventItem ev in byDate)
            {
                if (ev.EventDate.Date < today || (ev.Status != "Enquiry" && ev.Status != "Confirmed")) { continue; }
                grid.Rows.Add(ev.EventId, ev.EventName, AppData.ClientName(ev.ClientId), AppData.VenueName(ev.VenueId),
                    ev.EventDate.ToString("dd MMM yyyy"), ev.Status);
            }
            grid.ClearSelection();

            status.Refresh(byDate);
        }

        // Bell clicked: scroll to the top and make "Needs attention" light up briefly
        public void FlashAttention()
        {
            AutoScrollPosition = new Point(0, 0);
            attention.Flash();
        }

        // Actions
        private void CreateEvent()
        {
            using (EventEditForm form = new EventEditForm(null))
            {
                if (form.ShowDialog(FindForm()) != DialogResult.OK) { return; }
            }
            RefreshData();
            Toast.Show(this, "Event created");
        }

        private void OpenEvent(int eventId)
        {
            EventItem ev = AppData.FindEvent(eventId);
            if (ev == null) { return; }
            using (EventDetailsForm form = new EventDetailsForm(ev))
            {
                form.ShowDialog(FindForm());
            }
            RefreshData();
        }

        private void PresentEvent(int eventId)
        {
            EventItem ev = AppData.FindEvent(eventId);
            if (ev == null) { return; }
            using (PresentationForm form = new PresentationForm(ev))
            {
                form.ShowDialog(FindForm());
            }
        }
    }

    // 
    // Dark card with the next event and a live countdown
    // 
    internal class HeroCard : RoundedPanel
    {
        private EventItem ev;
        private readonly Timer tick;
        private readonly Button btnOpen, btnPresent;

        public event Action<int> OpenClicked;
        public event Action<int> PresentClicked;

        private static readonly Font NameFont = new Font("Segoe UI", 19F, FontStyle.Bold);
        private static readonly Font DigitFont = new Font("Segoe UI", 18F, FontStyle.Bold);

        public HeroCard()
        {
            Fill = Theme.Hero;
            Radius = 16;

            btnOpen = Ui.SmallButton("Open event", true, 104);
            btnOpen.Height = 32;
            btnOpen.Font = Theme.SmallBold;
            btnOpen.Click += (sender, e) => { if (ev != null && OpenClicked != null) OpenClicked(ev.EventId); };
            Controls.Add(btnOpen);

            btnPresent = Ui.SmallButton("Client view", false, 112);
            btnPresent.Height = 32;
            btnPresent.Font = Theme.SmallBold;
            btnPresent.BackColor = Theme.Hero;
            btnPresent.ForeColor = Color.White;
            btnPresent.FlatAppearance.BorderColor = Color.FromArgb(110, 130, 170);
            btnPresent.FlatAppearance.MouseOverBackColor = Theme.Mix(Color.White, Theme.Hero, 0.12);
            btnPresent.Click += (sender, e) => { if (ev != null && PresentClicked != null) PresentClicked(ev.EventId); };
            Controls.Add(btnPresent);

            tick = new Timer();
            tick.Interval = 1000;
            tick.Tick += (sender, e) => Invalidate(new Rectangle(0, 110, Width, 74));
            tick.Start();
        }

        public void ShowEvent(EventItem next)
        {
            ev = next;
            btnOpen.Visible = ev != null;
            btnPresent.Visible = ev != null;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (btnOpen == null) { return; }
            btnOpen.Location = new Point(24, Height - 54);
            btnPresent.Location = new Point(24 + btnOpen.Width + 8, Height - 54);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Decorative circle in the corner, kept inside the rounded card
            using (GraphicsPath clip = Ui.RoundedRect(new Rectangle(1, 1, Width - 3, Height - 6), Radius))
            {
                g.SetClip(clip);
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(90, Theme.Accent)))
                {
                    g.FillEllipse(brush, Width - 170, -80, 250, 250);
                }
                g.ResetClip();
            }

            Color light = Color.FromArgb(203, 213, 225);
            if (ev == null)
            {
                TextRenderer.DrawText(g, "No upcoming events", NameFont, new Point(24, 40), Color.White);
                TextRenderer.DrawText(g, "Create one to see the countdown here.", Theme.Body, new Point(26, 80), light);
                return;
            }

            using (SolidBrush dot = new SolidBrush(Color.FromArgb(45, 212, 191)))
            {
                g.FillEllipse(dot, 26, 24, 8, 8);
            }
            TextRenderer.DrawText(g, "NEXT EVENT", Theme.SmallBold, new Point(40, 20), Color.FromArgb(153, 246, 228));
            TextRenderer.DrawText(g, ev.EventName, NameFont, new Point(22, 38), Color.White, TextFormatFlags.NoPrefix);
            string sub = AppData.VenueName(ev.VenueId) + "  ·  " + ev.GuestCount + " guests  ·  " + ev.BookingRef;
            TextRenderer.DrawText(g, sub, Theme.Body, new Point(25, 80), light, TextFormatFlags.NoPrefix);

            // Countdown boxes (to the start of the event day)
            TimeSpan left = ev.EventDate.Date - DateTime.Now;
            if (left < TimeSpan.Zero) { left = TimeSpan.Zero; }
            string[] values = { left.Days.ToString(), left.Hours.ToString("00"), left.Minutes.ToString("00"), left.Seconds.ToString("00") };
            string[] units = { "DAYS", "HOURS", "MINS", "SECS" };
            for (int i = 0; i < 4; i++)
            {
                Rectangle box = new Rectangle(24 + i * 80, 112, 70, 64);
                using (GraphicsPath path = Ui.RoundedRect(box, 12))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
                using (Pen pen = new Pen(Color.FromArgb(45, 255, 255, 255)))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(pen, path);
                }
                TextRenderer.DrawText(g, values[i], DigitFont, new Rectangle(box.X, box.Y + 6, box.Width, 32), Color.White,
                    TextFormatFlags.HorizontalCenter);
                TextRenderer.DrawText(g, units[i], Theme.Small, new Rectangle(box.X, box.Y + 40, box.Width, 18), light,
                    TextFormatFlags.HorizontalCenter);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { tick.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // 
    // "Needs attention": events that need someone to act, worked out by rules
    // 
    internal class AttentionCard : RoundedPanel
    {
        private class Item
        {
            public int EventId;
            public string Title, Text, Icon;
            public Color Colour;
            public Rectangle Bounds;
        }

        private readonly List<Item> items = new List<Item>();
        private int hoverIndex = -1;
        public int Count { get; private set; }

        public event Action<int> ItemClicked;

        // Bell clicked: the rows light up (like hovering) a few times
        private readonly Timer flashTimer;
        private bool flashOn;
        private int flashSteps;

        public AttentionCard()
        {
            Radius = 16;
            flashTimer = new Timer();
            flashTimer.Interval = 220;
            flashTimer.Tick += (sender, e) =>
            {
                flashSteps--;
                flashOn = flashSteps > 0 && !flashOn;
                if (flashSteps <= 0) { flashTimer.Stop(); }
                Invalidate();
            };
        }

        public void Flash()
        {
            flashSteps = 6;
            flashOn = true;
            Invalidate();
            flashTimer.Start();
        }

        // The rules: (1) still an enquiry but happening within 7 days,
        // (2) venue at least 85% full, (3) no vendors booked yet within 30 days
        private static List<Item> BuildItems(List<EventItem> eventsByDate)
        {
            List<Item> found = new List<Item>();
            DateTime today = DateTime.Today;
            foreach (EventItem ev in eventsByDate)
            {
                int days = (ev.EventDate.Date - today).Days;
                if (ev.Status == "Cancelled" || ev.Status == "Completed") { continue; }

                // Past dates: the backend needs a Confirmed event marked Completed,
                // and an old Enquiry rescheduled (or cancelled) before it can be confirmed
                if (days < 0)
                {
                    found.Add(new Item { EventId = ev.EventId, Title = ev.EventName, Icon = "alert", Colour = Theme.IsDark ? Theme.NumberBlue : Theme.Sidebar,
                        Text = ev.Status == "Confirmed" ? "Date has passed: mark it completed" : "Date has passed: reschedule or cancel" });
                    continue;
                }

                VenueItem venue = AppData.FindVenue(ev.VenueId);
                if (ev.Status == "Enquiry" && venue != null && ev.GuestCount > venue.Capacity)
                {
                    found.Add(new Item { EventId = ev.EventId, Title = ev.EventName, Icon = "clients", Colour = Theme.IsDark ? Theme.NumberBlue : Theme.Sidebar,
                        Text = "Over capacity: fix before confirming" });
                }
                else if (ev.Status == "Enquiry" && days < 7)
                {
                    found.Add(new Item { EventId = ev.EventId, Title = ev.EventName, Icon = "alert", Colour = Theme.IsDark ? Theme.NumberBlue : Theme.Sidebar,
                        Text = "Still an enquiry, and it's " + (days == 0 ? "today" : "in " + days + " day" + (days == 1 ? "" : "s")) });
                }
                else if (venue != null && ev.GuestCount * 100 >= venue.Capacity * 85)
                {
                    found.Add(new Item { EventId = ev.EventId, Title = ev.EventName, Icon = "clients", Colour = Theme.IsDark ? Theme.NumberBlue : Theme.Sidebar,
                        Text = ev.GuestCount + " of " + venue.Capacity + " places booked at " + venue.Name +
                               " (" + (ev.GuestCount * 100 / venue.Capacity) + "%)" });
                }
                else if (ev.VendorIds.Length == 0 && days < 30)
                {
                    found.Add(new Item { EventId = ev.EventId, Title = ev.EventName, Icon = "vendors", Colour = Theme.IsDark ? Theme.NumberBlue : Theme.Sidebar,
                        Text = "No vendors booked yet" });
                }
            }
            return found;
        }

        // How many events need attention (the number on the bell)
        public static int CountNeeded(List<EventItem> eventsByDate)
        {
            return BuildItems(eventsByDate).Count;
        }

        public void SetItems(List<EventItem> eventsByDate)
        {
            items.Clear();
            items.AddRange(BuildItems(eventsByDate));
            Count = items.Count;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            TextRenderer.DrawText(g, "Needs attention", Theme.Heading, new Point(18, 18), Theme.TextDark);

            string badge = Count == 0 ? "All clear" : Count + " item" + (Count == 1 ? "" : "s");
            Color badgeBack = Count == 0 ? Color.FromArgb(220, 245, 236) : (Theme.IsDark ? Color.FromArgb(29, 78, 216) : Color.FromArgb(15, 27, 76));
            Color badgeFore = Count == 0 ? Color.FromArgb(15, 118, 110) : Color.White;
            Size bs = TextRenderer.MeasureText(badge, Theme.SmallBold);
            Rectangle pill = new Rectangle(Width - 22 - bs.Width - 18, 20, bs.Width + 18, 24);
            using (GraphicsPath path = Ui.RoundedRect(pill, 12))
            using (SolidBrush brush = new SolidBrush(badgeBack))
            {
                g.FillPath(brush, path);
            }
            TextRenderer.DrawText(g, badge, Theme.SmallBold, pill, badgeFore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            if (Count == 0)
            {
                TextRenderer.DrawText(g, "Nothing needs attention right now. ✓", Theme.Subtitle, new Point(20, 80), Theme.TextMuted);
                return;
            }

            // Up to 3 rows: icon tile, title, explanation, arrow
            for (int i = 0; i < items.Count && i < 3; i++)
            {
                Item it = items[i];
                it.Bounds = new Rectangle(16, 58 + i * 56, Width - 34, 50);
                using (GraphicsPath path = Ui.RoundedRect(it.Bounds, 10))
                using (Pen pen = new Pen(i == hoverIndex || flashOn ? Theme.Accent : Theme.Border, flashOn ? 2f : 1f))
                {
                    g.DrawPath(pen, path);
                }
                Rectangle tile = new Rectangle(it.Bounds.X + 10, it.Bounds.Y + 8, 34, 34);
                using (GraphicsPath path = Ui.RoundedRect(tile, 9))
                using (SolidBrush brush = new SolidBrush(Theme.Mix(it.Colour, Theme.CardBack, 0.15)))
                {
                    g.FillPath(brush, path);
                }
                Icons.Draw(g, it.Icon, new Rectangle(tile.X + 8, tile.Y + 8, 18, 18), it.Colour);
                TextRenderer.DrawText(g, it.Title, Theme.BodyBold, new Point(tile.Right + 12, it.Bounds.Y + 6), Theme.TextDark, TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, it.Text, Theme.Small, new Point(tile.Right + 12, it.Bounds.Y + 27), Theme.TextMuted, TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, "›", Theme.Heading, new Point(it.Bounds.Right - 24, it.Bounds.Y + 11), Theme.TextMuted);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int found = HitTest(e.Location);
            Cursor = found >= 0 ? Cursors.Hand : Cursors.Default;
            if (found != hoverIndex) { hoverIndex = found; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverIndex = -1;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int found = HitTest(e.Location);
            if (found >= 0 && ItemClicked != null) { ItemClicked(items[found].EventId); }
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < items.Count && i < 3; i++)
            {
                if (items[i].Bounds.Contains(p)) { return i; }
            }
            return -1;
        }
    }

    // 
    // Ring chart of the 4 statuses + bookings per venue
    // 
    internal class StatusCard : RoundedPanel
    {
        private int[] counts = new int[4];
        private readonly string[] names = { "Enquiry", "Confirmed", "Completed", "Cancelled" };
        private string[] venueNames = new string[0];
        private int[] venueCounts = new int[0];

        private static readonly Font TotalFont = new Font("Segoe UI", 20F, FontStyle.Bold);

        public StatusCard()
        {
            Radius = 16;
        }

        public void Refresh(List<EventItem> events)
        {
            counts = new int[4];
            foreach (EventItem ev in events)
            {
                int i = Array.IndexOf(names, ev.Status);
                if (i >= 0) { counts[i]++; }
            }

            // Upcoming bookings per active venue, busiest first (top 4)
            List<VenueItem> venues = new List<VenueItem>();
            foreach (VenueItem v in AppData.Venues) { if (v.IsActive) { venues.Add(v); } }
            venues.Sort((a, b) => AppData.CountUpcomingForVenue(b.VenueId).CompareTo(AppData.CountUpcomingForVenue(a.VenueId)));
            int n = Math.Min(4, venues.Count);
            venueNames = new string[n];
            venueCounts = new int[n];
            for (int i = 0; i < n; i++)
            {
                venueNames[i] = venues[i].Name;
                venueCounts[i] = AppData.CountUpcomingForVenue(venues[i].VenueId);
            }
            Invalidate();
        }

        private Color StatusColour(int i)
        {
            Color[] colours = { Theme.NumberOrange, Theme.NumberGreen, Theme.NumberBlue, Theme.NumberRed };
            return colours[i];
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            TextRenderer.DrawText(g, "Status mix", Theme.Heading, new Point(18, 18), Theme.TextDark);

            // Ring chart
            int total = 0;
            foreach (int c in counts) { total += c; }
            Rectangle ring = new Rectangle(28, 62, 120, 120);
            float start = -90;
            using (Pen track = new Pen(Theme.Border, 18))
            {
                g.DrawEllipse(track, ring);
            }
            for (int i = 0; i < 4 && total > 0; i++)
            {
                if (counts[i] == 0) { continue; }
                float sweep = 360f * counts[i] / total;
                using (Pen pen = new Pen(StatusColour(i), 18))
                {
                    g.DrawArc(pen, ring, start, Math.Max(1, sweep - 2)); // small gap between parts
                }
                start += sweep;
            }
            TextRenderer.DrawText(g, total.ToString(), TotalFont,
                new Rectangle(ring.X, ring.Y + 30, ring.Width, 36), Theme.TextDark, TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, "events", Theme.Small, new Rectangle(ring.X, ring.Y + 66, ring.Width, 18),
                Theme.TextMuted, TextFormatFlags.HorizontalCenter);

            // Legend
            for (int i = 0; i < 4; i++)
            {
                int y = 72 + i * 26;
                using (SolidBrush brush = new SolidBrush(StatusColour(i)))
                {
                    g.FillRectangle(brush, 178, y + 5, 10, 10);
                }
                TextRenderer.DrawText(g, names[i], Theme.Body, new Point(196, y), Theme.TextMuted);
                TextRenderer.DrawText(g, counts[i].ToString(), Theme.BodyBold, new Rectangle(196, y, Width - 196 - 22, 22),
                    Theme.TextDark, TextFormatFlags.Right);
            }

            // Bookings per venue
            using (Pen pen = new Pen(Theme.Border))
            {
                g.DrawLine(pen, 18, 196, Width - 20, 196);
            }
            TextRenderer.DrawText(g, "Upcoming bookings per venue", Theme.BodyBold, new Point(18, 204), Theme.TextMuted);
            int max = 1;
            foreach (int c in venueCounts) { max = Math.Max(max, c); }
            for (int i = 0; i < venueNames.Length; i++)
            {
                int y = 234 + i * 24;
                TextRenderer.DrawText(g, venueNames[i], Theme.Body, new Rectangle(18, y - 3, 120, 22), Theme.TextMuted,
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                Rectangle track = new Rectangle(142, y + 4, Width - 142 - 50, 8);
                using (GraphicsPath path = Ui.RoundedRect(track, 4))
                using (SolidBrush brush = new SolidBrush(Theme.Border))
                {
                    g.FillPath(brush, path);
                }
                int barW = (int)(track.Width * (double)venueCounts[i] / max);
                if (barW > 8)
                {
                    using (GraphicsPath path = Ui.RoundedRect(new Rectangle(track.X, track.Y, barW, 8), 4))
                    using (SolidBrush brush = new SolidBrush(Theme.Accent))
                    {
                        g.FillPath(brush, path);
                    }
                }
                TextRenderer.DrawText(g, venueCounts[i].ToString(), Theme.BodyBold, new Rectangle(Width - 46, y - 3, 26, 22),
                    Theme.TextDark, TextFormatFlags.Right);
            }
        }
    }
}
