using System;
using System.Drawing;
using System.Threading.Tasks;
using EventManagementSystem.Services;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // All events, in three views: List (table with status filter chips),
    // Calendar (month view) and Board (pipeline columns).
    // Double-click (or "View") opens the event details.
    internal class EventsPage : ListPage
    {
        private string statusFilter = "All";
        private Button[] chips;
        private Button[] viewButtons;
        private string view = "List";
        private readonly CalendarView calendar;
        private readonly BoardView board;

        public EventsPage(bool isAdmin, Size size)
            : base("Events", "Every booking, from first enquiry to completed.", "+ Create Event",
                   "Search events, clients, venues...", isAdmin, size)
        {
            btnDelete.Visible = false;   // events are never deleted (database trigger): cancel them instead
            AddActionButton("View", ViewClicked);

            // Status filter chips
            ShowFilterBar();
            string[] filters = { "All", "Enquiry", "Confirmed", "Completed", "Cancelled" };
            chips = new Button[filters.Length];
            for (int i = 0; i < filters.Length; i++)
            {
                Button chip = new CleanButton();
                chip.Text = filters[i];
                chip.Tag = filters[i];
                chip.Font = Theme.BodyBold;
                chip.FlatStyle = FlatStyle.Flat;
                chip.Size = new Size(TextRenderer.MeasureText(filters[i], Theme.BodyBold).Width + 30, 32);
                chip.Margin = new Padding(0, 0, 8, 0);
                chip.FlatAppearance.BorderSize = 0;   // rounded outline drawn below instead
                Ui.RoundCorners(chip, 16);
                chip.Paint += (sender, e) =>
                {
                    Button b = (Button)sender;
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath path = Ui.RoundedRect(new Rectangle(0, 0, b.Width - 1, b.Height - 1), 15))
                    using (Pen pen = new Pen(b.FlatAppearance.BorderColor, 1.5f))
                    {
                        e.Graphics.DrawPath(pen, path);
                    }
                };
                chip.Cursor = Cursors.Hand;
                chip.Click += Chip_Click;
                filterBar.Controls.Add(chip);
                chips[i] = chip;
            }
            StyleChips();

            // List / Calendar / Board switch (next to "+ Create Event")
            string[] views = { "List", "Calendar", "Board" };
            viewButtons = new Button[views.Length];
            int x = size.Width - 32 - 190 - 16 - views.Length * 92;
            for (int i = 0; i < views.Length; i++)
            {
                Button b = Ui.SmallButton(views[i], false, 88);
                b.Tag = views[i];
                b.Location = new Point(x + i * 92, 35);
                b.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                b.Click += (sender, e) => SwitchView((string)((Button)sender).Tag);
                Controls.Add(b);
                viewButtons[i] = b;
            }

            // The calendar and board sit exactly where the list card is
            calendar = new CalendarView();
            calendar.OpenEvent += OpenDetails;
            calendar.NewEventOn += NewEventOn;
            calendar.BookVenue += BookVenue;
            board = new BoardView();
            board.OpenEvent += OpenDetails;
            board.Changed += () => RefreshList();
            foreach (Control v in new Control[] { calendar, board })
            {
                v.Bounds = CardPanel.Bounds;
                v.Anchor = CardPanel.Anchor;
                v.Visible = false;
                Controls.Add(v);
            }
            SwitchView("List");
        }

        private void SwitchView(string newView)
        {
            view = newView;
            CardPanel.Visible = view == "List";
            calendar.Visible = view == "Calendar";
            board.Visible = view == "Board";
            foreach (Button b in viewButtons)
            {
                bool selected = (string)b.Tag == view;
                b.BackColor = selected ? Theme.Accent : Theme.CardBack;
                b.ForeColor = selected ? Color.White : Theme.TextMuted;
                b.FlatAppearance.BorderColor = selected ? Theme.Accent : Theme.Border;
                b.FlatAppearance.MouseOverBackColor = selected ? Theme.AccentDark : Theme.PageBack;
            }
            RefreshViews();
        }

        private void RefreshViews()
        {
            if (calendar == null) { return; }
            if (view == "Calendar") { calendar.RefreshView(); }
            if (view == "Board") { board.RefreshView(); }
        }

        // Double-clicked an empty day in the calendar: new event on that date
        private void NewEventOn(DateTime date)
        {
            using (EventEditForm form = new EventEditForm(null, date))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            RefreshList();
            Toast.Show(this, "Event created");
        }

        // Clicked a venue in the calendar's availability list: new event with venue, date and guests filled in
        private void BookVenue(int venueId, DateTime date, int guests)
        {
            using (EventEditForm form = EventEditForm.ForVenueAndDate(venueId, date, guests))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            RefreshList();
            Toast.Show(this, "Enquiry created");
        }

        protected override void DefineColumns(DataGridView grid)
        {
            grid.Columns.Add("Ref", "Ref");
            grid.Columns.Add("Event", "Event");
            grid.Columns.Add("Client", "Client");
            grid.Columns.Add("Venue", "Venue");
            grid.Columns.Add("Date", "Date");
            grid.Columns.Add("Guests", "Guests");
            grid.Columns.Add("Status", "Status");
            grid.Columns["Ref"].FillWeight = 100;
            grid.Columns["Event"].FillWeight = 160;
            grid.Columns["Guests"].FillWeight = 55;
        }

        protected override void FillRows()
        {
            RefreshViews(); // keep the calendar / board in step with the list

            // Loaded from EventService (AppData.ReloadAsync)
            foreach (EventItem e in AppData.EventsByDate())
            {
                if (statusFilter != "All" && e.Status != statusFilter) { continue; }
                AddRow(e.EventId, e.BookingRef, e.EventName, AppData.ClientName(e.ClientId),
                    AppData.VenueName(e.VenueId), e.EventDate.ToString("dd MMM yyyy"), e.GuestCount, e.Status);
            }
        }

        protected override void AddClicked()
        {
            using (EventEditForm form = new EventEditForm(null))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            RefreshList();
            Toast.Show(this, "Event created");
        }

        protected override void EditItem(int id)
        {
            EventItem ev = AppData.FindEvent(id);
            if (ev == null) { return; }
            if (FormRules.IsFinal(ev.Status))
            {
                MessageBox.Show("Completed or Cancelled events cannot be changed.", "Edit event",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (EventEditForm form = new EventEditForm(AppData.FindEvent(id)))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            RefreshList();
            Toast.Show(this, "Event saved");
        }

        protected override void RowOpened(int id)
        {
            OpenDetails(id);
        }

        private void ViewClicked()
        {
            if (SelectedId != -1) { OpenDetails(SelectedId); }
        }

        private void OpenDetails(int id)
        {
            if (AppData.FindEvent(id) == null) { return; }
            using (EventDetailsForm form = new EventDetailsForm(AppData.FindEvent(id)))
            {
                form.ShowDialog(this);
            }
            RefreshList(); // status may have changed
        }

        protected override Task<string> DeleteItemAsync(int id)
        {
            return Task.FromResult("Events cannot be deleted. Cancel the event instead.");
        }

        protected override string ItemName(int id)
        {
            return AppData.FindEvent(id).EventName;
        }

        // Opened from a dashboard card: list view with that status selected
        public void ShowStatus(string status)
        {
            statusFilter = status;
            StyleChips();
            SwitchView("List");
            RefreshList();
        }

        // Filter chips
        private void Chip_Click(object sender, System.EventArgs e)
        {
            statusFilter = (string)((Button)sender).Tag;
            StyleChips();
            RefreshList();
        }

        // Selected chip is teal, the others white
        private void StyleChips()
        {
            foreach (Button chip in chips)
            {
                bool selected = (string)chip.Tag == statusFilter;
                chip.BackColor = selected ? Theme.Accent : Theme.CardBack;
                chip.ForeColor = selected ? Color.White : Theme.TextMuted;
                chip.FlatAppearance.BorderColor = selected ? Theme.Accent : Theme.Border;
                chip.FlatAppearance.MouseOverBackColor = selected ? Theme.Accent : Theme.PageBack;
            }
        }
    }
}
