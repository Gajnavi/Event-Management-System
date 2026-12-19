using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Windows.Forms;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    // Create / edit an event. Follows the backend's EventService:
    //   - a NEW event is always an Enquiry (status changes happen in the event details)
    //   - the date must be today or later for a new event, or when the date or venue changes
    //   - an Enquiry may go over capacity or share a day with another booking (only a WARNING here);
    //     a Confirmed event must fit the venue and be the only booking there that day (an ERROR)
    //   - Completed and Cancelled events can't be edited
    internal class EventEditForm : EditDialog
    {
        private EventItem existing;   // refreshed after a partly saved edit

        private TextBox txtName, txtOtherType, txtDescription;
        private ComboBox cboType, cboClient, cboVenue, cboStaff;
        private DateTimePicker dtpDate;
        private NumericUpDown numGuests;
        private CheckedListBox lstVendors;
        private Label lblVenueCheck;

        // The Events page uses this to open the new event afterwards
        public int SavedEventId { get; private set; }

        private readonly DateTime? presetDate;   // e.g. the day picked in the calendar
        private readonly EventItem template;     // a cancelled event being rebooked as a new one
        private readonly int presetVenueId;      // a venue picked in the calendar's availability list
        private readonly int presetGuests;       // the guest count typed in the calendar

        // Active staff workloads (Enquiry + Confirmed events), shown inside the staff drop-down.
        // Loaded from the backend's RecommendationService when the form opens (v0.8 Intelligent Staff Allocation)
        private readonly List<StaffLoadItem> workloads = new List<StaffLoadItem>();
        private bool workloadsReady;          // false while loading
        private string workloadsError;        // set if the workload could not be loaded
        private bool staffChosenByUser;       // the user picked someone: the recommendation never overrides it
        private static readonly Color EnquiryColour = Color.FromArgb(217, 119, 6);
        private static readonly Color ConfirmedColour = Color.FromArgb(37, 99, 235);

        public EventEditForm(EventItem existing) : this(existing, null, null) { }

        public EventEditForm(EventItem existing, DateTime? presetDate) : this(existing, presetDate, null) { }

        // Rebook: a NEW event, filled in from a cancelled one (the cancelled one stays as history)
        public static EventEditForm Rebook(EventItem cancelled)
        {
            return new EventEditForm(null, null, cancelled);
        }

        // From the calendar: a new event with the venue, date and guests already filled in
        public static EventEditForm ForVenueAndDate(int venueId, DateTime date, int guests)
        {
            return new EventEditForm(null, date, null, venueId, guests);
        }

        private EventEditForm(EventItem existing, DateTime? presetDate, EventItem template,
            int presetVenueId = 0, int presetGuests = 0)
            : base(existing != null ? "Edit event" : (template != null ? "Rebook event" : "New event"),
                   existing != null ? existing.BookingRef + " · " + existing.EventName
                   : (template != null ? "A new booking based on cancelled " + template.BookingRef + ". Check the date and venue."
                                       : "Fill in the details. Venue clashes and capacity are checked for you."), true)
        {
            this.existing = existing;
            this.presetDate = presetDate;
            this.template = template;
            this.presetVenueId = presetVenueId;
            this.presetGuests = presetGuests;

            // Left column: what and when
            txtName = AddTextBox("Event name");
            cboType = AddComboBox("Event type", AppData.EventTypes);
            txtOtherType = AddTextBox("If \"Other\", what kind of event?");
            cboClient = AddComboBox("Client", ClientChoices());

            // A new client can be added without leaving this form
            cboClient.Width = FieldWidth - 132;
            Button btnNewClient = Ui.SmallButton("+ New client", false, 122);
            btnNewClient.Height = cboClient.Height + 2;
            btnNewClient.Location = new Point(cboClient.Right + 10, cboClient.Top - 1);
            btnNewClient.Click += NewClient_Click;
            Controls.Add(btnNewClient);

            // The backend can't move an existing event to another client
            if (existing != null)
            {
                cboClient.Enabled = false;
                btnNewClient.Visible = false;
                cboClient.Width = FieldWidth;
            }
            dtpDate = AddDatePicker("Date");
            numGuests = AddNumber("Number of guests", 0, 100000);

            // Right column: where, who, status
            StartSecondColumn();
            cboVenue = AddComboBox("Venue", VenueChoices());
            lblVenueCheck = AddNote("");
            cboStaff = AddComboBox("Staff in charge", StaffChoices());
            // Each staff member is drawn with their workload bar and a "Recommended" tag
            cboStaff.DrawMode = DrawMode.OwnerDrawFixed;
            cboStaff.ItemHeight = 36;
            cboStaff.DropDownHeight = 36 * 6 + 2;
            cboStaff.DrawItem += StaffItem_Draw;
            cboStaff.SelectionChangeCommitted += (sender, e) => staffChosenByUser = true;
            AddNote("Bars: orange = enquiries, blue = confirmed events.");
            lstVendors = AddCheckedList("Vendors", 96);
            foreach (VendorItem v in AppData.Vendors)
            {
                // Only active vendors can be added; keep ones already on this event
                if (v.IsActive || IsLinked(v.VendorId))
                {
                    lstVendors.Items.Add(new ComboItem(v.VendorId, v.CompanyName + " (" + v.ServiceType + ")"));
                }
            }
            txtDescription = AddTextBox("Notes / description");

            FinishLayout(existing == null ? "Create enquiry" : "Save");

            txtName.MaxLength = FormRules.MaxNameLength;
            txtOtherType.MaxLength = FormRules.MaxOtherLength;
            txtDescription.MaxLength = FormRules.MaxEventDescriptionLength;

            FillFields();

            // Re-check the venue whenever something that affects it changes
            cboType.SelectedIndexChanged += (sender, e) => UpdateOtherType();
            cboVenue.SelectedIndexChanged += (sender, e) => UpdateVenueCheck();
            dtpDate.ValueChanged += (sender, e) => UpdateVenueCheck();
            numGuests.ValueChanged += (sender, e) => UpdateVenueCheck();
            UpdateOtherType();
            UpdateVenueCheck();
        }

        // Drop-down contents
        private static object[] ClientChoices()
        {
            object[] items = new object[AppData.Clients.Count];
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = new ComboItem(AppData.Clients[i].ClientId, AppData.Clients[i].FullName);
            }
            return items;
        }

        private object[] VenueChoices()
        {
            List<object> items = new List<object>();
            foreach (VenueItem v in AppData.Venues)
            {
                // Inactive venues can't be booked, but keep the current one when editing
                if (v.IsActive || (existing != null && existing.VenueId == v.VenueId))
                {
                    items.Add(new ComboItem(v.VenueId, v.Name + "  ·  holds " + v.Capacity));
                }
            }
            return items.ToArray();
        }

        private object[] StaffChoices()
        {
            List<object> items = new List<object>();
            foreach (StaffItem s in AppData.Staff)
                if (s.IsActive || (existing != null && existing.StaffId == s.StaffId))
                {
                    items.Add(new ComboItem(s.StaffId, s.StaffName));
                }
            return items.ToArray();
        }

        private bool IsLinked(int vendorId)
        {
            if (existing == null) { return false; }
            foreach (int id in existing.VendorIds) { if (id == vendorId) { return true; } }
            return false;
        }

        // The status this event will have after saving
        private string StatusAfterSave
        {
            get { return existing == null ? "Enquiry" : existing.Status; }
        }

        private void FillFields()
        {
            if (existing == null && template != null)
            {
                FillFrom(template);
                // keep the old date if it is still ahead, otherwise suggest a week from today
                dtpDate.Value = template.EventDate.Date >= FormRules.MauritiusToday() ? template.EventDate : DateTime.Today.AddDays(7);
                string notes = ("Rebooked from " + template.BookingRef + ". " + (template.Description ?? "")).Trim();
                if (notes.Length > FormRules.MaxEventDescriptionLength) { notes = notes.Substring(0, FormRules.MaxEventDescriptionLength); }
                txtDescription.Text = notes;
                return;
            }

            if (existing == null)
            {
                cboType.SelectedIndex = 0;
                if (cboClient.Items.Count > 0) { cboClient.SelectedIndex = 0; }
                if (cboVenue.Items.Count > 0) { cboVenue.SelectedIndex = 0; }
                if (presetVenueId > 0) { SelectById(cboVenue, presetVenueId); }
                // The signed-in user to start with; when the backend's workload arrives (OnShown) the
                // recommended (least busy) staff member is picked instead, unless the user already chose
                SelectById(cboStaff, Session.StaffId);
                if (cboStaff.SelectedIndex == -1 && cboStaff.Items.Count > 0) { cboStaff.SelectedIndex = 0; }
                dtpDate.Value = presetDate.HasValue ? presetDate.Value : DateTime.Today.AddDays(7);
                numGuests.Value = presetGuests > 0 ? Math.Min(presetGuests, (int)numGuests.Maximum) : 50;
                return;
            }

            FillFrom(existing);
            dtpDate.Value = existing.EventDate;
            txtDescription.Text = existing.Description;
        }

        // Copies an event's details into the boxes
        private void FillFrom(EventItem source)
        {
            txtName.Text = source.EventName;
            cboType.SelectedItem = source.EventType;
            txtOtherType.Text = source.OtherEventType;
            SelectById(cboClient, source.ClientId);
            numGuests.Value = Math.Max(0, source.GuestCount);
            SelectById(cboVenue, source.VenueId);
            SelectById(cboStaff, source.StaffId);

            for (int i = 0; i < lstVendors.Items.Count; i++)
            {
                int vendorId = ((ComboItem)lstVendors.Items[i]).Id;
                foreach (int id in source.VendorIds)
                {
                    if (id == vendorId) { lstVendors.SetItemChecked(i, true); }
                }
            }
        }

        // Loads the workload from the backend once the form is on screen. A brand-new event (not a
        // rebook, not an edit) starts with the recommended person unless the user has already chosen.
        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            List<StaffLoadItem> loaded = new List<StaffLoadItem>();
            string error = await Recommendations.LoadStaffLoadsAsync(loaded);
            if (IsDisposed) { return; }

            workloads.Clear();
            workloads.AddRange(loaded);
            workloadsError = error;
            workloadsReady = true;

            StaffLoadItem recommended = Recommendations.FindRecommended(workloads);
            if (error == null && existing == null && template == null && !staffChosenByUser && recommended != null)
            {
                SelectById(cboStaff, recommended.StaffId);
            }
            cboStaff.Invalidate();
        }

        // The workload of one staff member, or null if they are inactive (or not loaded yet)
        private StaffLoadItem FindWorkload(int staffId)
        {
            return Recommendations.Find(workloads, staffId);
        }

        // One staff member in the drop-down: name, role, "Recommended" tag,
        // and a bar split into enquiries (orange) and confirmed events (blue)
        private void StaffItem_Draw(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) { return; }
            ComboItem item = (ComboItem)cboStaff.Items[e.Index];
            StaffItem staff = AppData.FindStaff(item.Id);
            StaffLoadItem load = FindWorkload(item.Id);   // null = inactive (kept on an old event) or not loaded

            bool inBox = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool highlighted = !inBox && (e.State & DrawItemState.Selected) != 0;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush back = new SolidBrush(highlighted ? Theme.AccentSoft : Theme.InputBack))
            {
                g.FillRectangle(back, e.Bounds);
            }

            int x = e.Bounds.X + 8, y = e.Bounds.Y;
            string name = staff == null ? item.ToString() : staff.StaffName;
            TextRenderer.DrawText(g, name, Theme.BodyBold, new Point(x, y + 2), Theme.TextDark, TextFormatFlags.NoPrefix);
            int nameWidth = TextRenderer.MeasureText(name, Theme.BodyBold, Size.Empty, TextFormatFlags.NoPrefix).Width;
            // The "Recommended" tag sits at the right; the role is cut short before it
            Size ts = TextRenderer.MeasureText("Recommended", Theme.SmallBold);
            Rectangle pill = new Rectangle(e.Bounds.Right - ts.Width - 26, y + 3, ts.Width + 14, 18);
            bool recommended = load != null && load.IsRecommended;
            int roleRight = recommended ? pill.Left - 6 : e.Bounds.Right - 8;
            if (staff != null)
            {
                TextRenderer.DrawText(g, staff.Role, Theme.Small,
                    new Rectangle(x + nameWidth + 2, y + 5, Math.Max(0, roleRight - (x + nameWidth + 2)), 16), Theme.TextMuted,
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            if (recommended)
            {
                Color pillBack, pillFore;
                Ui.GetStatusColours("Active", out pillBack, out pillFore);
                using (GraphicsPath path = Ui.RoundedRect(pill, 9))
                using (SolidBrush brush = new SolidBrush(pillBack))
                {
                    g.FillPath(brush, path);
                }
                TextRenderer.DrawText(g, "Recommended", Theme.SmallBold, pill, pillFore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            if (load == null)
            {
                string note = !workloadsReady ? "Loading workload..." : (workloadsError != null ? "Workload unavailable" : "Inactive");
                TextRenderer.DrawText(g, note, Theme.Small, new Point(x, y + 19), Theme.TextMuted);
                return;
            }

            // Bar scaled to the busiest person, so the lengths compare at a glance
            int most = 1;
            foreach (StaffLoadItem w in workloads) { most = Math.Max(most, w.Total); }
            const int barWidth = 110;
            Rectangle bar = new Rectangle(x, y + 24, barWidth, 6);
            using (SolidBrush track = new SolidBrush(Theme.Border)) g.FillRectangle(track, bar);
            int enquiryWidth = barWidth * load.Enquiries / most;
            int confirmedWidth = barWidth * load.Confirmed / most;
            using (SolidBrush b = new SolidBrush(EnquiryColour)) g.FillRectangle(b, bar.X, bar.Y, enquiryWidth, bar.Height);
            using (SolidBrush b = new SolidBrush(ConfirmedColour)) g.FillRectangle(b, bar.X + enquiryWidth, bar.Y, confirmedWidth, bar.Height);

            string counts = load.Enquiries + (load.Enquiries == 1 ? " enquiry" : " enquiries") + " · " + load.Confirmed + " confirmed";
            TextRenderer.DrawText(g, counts, Theme.Small, new Point(x + barWidth + 10, y + 19), Theme.TextMuted);
        }

        // "+ New client": add a client, then pick them in the drop-down
        private void NewClient_Click(object sender, EventArgs e)
        {
            int newId;
            using (ClientEditForm form = new ClientEditForm(null))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
                newId = form.SavedClientId;
            }
            cboClient.Items.Clear();
            cboClient.Items.AddRange(ClientChoices());
            SelectById(cboClient, newId);
            Toast.Show(this, "Client added");
        }

        private void UpdateOtherType()
        {
            bool isOther = (string)cboType.SelectedItem == "Other";
            txtOtherType.ReadOnly = !isOther; // read-only (not disabled) so it keeps our colours in dark mode
            txtOtherType.TabStop = isOther;
            txtOtherType.Parent.BackColor = isOther ? Theme.InputBack : Theme.PageBack;
            txtOtherType.BackColor = txtOtherType.Parent.BackColor;
        }

        // Live message under the venue box: green = fine, amber = allowed for an enquiry
        // but must be sorted before confirming, red = can't be saved
        private void UpdateVenueCheck()
        {
            VenueItem venue = AppData.FindVenue(SelectedComboId(cboVenue));
            string problem = VenueProblem();
            string warning = problem == null ? VenueWarning() : null;

            if (venue == null)
            {
                lblVenueCheck.Text = "";
            }
            else if (problem != null)
            {
                lblVenueCheck.Text = "✗  " + problem;
                lblVenueCheck.ForeColor = Color.FromArgb(185, 28, 28);
            }
            else if (warning != null)
            {
                lblVenueCheck.Text = "!  " + warning;
                lblVenueCheck.ForeColor = Color.FromArgb(180, 83, 9);
            }
            else
            {
                int spare = venue.Capacity - (int)numGuests.Value;
                lblVenueCheck.Text = "✓  Free on this date · room for " + spare + " more guests";
                lblVenueCheck.ForeColor = Color.FromArgb(15, 118, 110);
            }
        }

        private bool DateOrVenueChanged
        {
            get
            {
                if (existing == null) { return true; }
                return existing.EventDate.Date != dtpDate.Value.Date || existing.VenueId != SelectedComboId(cboVenue);
            }
        }

        // What stops the event being saved, or null
        private string VenueProblem()
        {
            VenueItem venue = AppData.FindVenue(SelectedComboId(cboVenue));
            if (venue == null) { return "Please choose a venue."; }

            // A new booking or a move to another date/venue needs an active venue
            if (DateOrVenueChanged && !venue.IsActive) { return "The venue is inactive and cannot receive new bookings."; }

            // Only a Confirmed event must fit and have the venue to itself
            if (StatusAfterSave == "Confirmed")
            {
                int guests = (int)numGuests.Value;
                if (guests < 1) { return "Confirmed and Completed events need at least one guest."; }
                if (guests > venue.Capacity) { return "The guest count exceeds the venue capacity."; }
                int ignoreId = existing == null ? -1 : existing.EventId;
                if (AppData.HasVenueClash(venue.VenueId, dtpDate.Value, ignoreId))
                {
                    return "The venue is already booked on this date.";
                }
            }
            return null;
        }

        // Allowed for an Enquiry, but it will have to change before it can be confirmed
        private string VenueWarning()
        {
            VenueItem venue = AppData.FindVenue(SelectedComboId(cboVenue));
            if (venue == null) { return null; }

            int guests = (int)numGuests.Value;
            if (guests > venue.Capacity) { return "Over capacity (" + venue.Capacity + "). Fine for an enquiry, not for confirming."; }

            int ignoreId = existing == null ? -1 : existing.EventId;
            EventItem clash = AppData.FindVenueClash(venue.VenueId, dtpDate.Value, ignoreId);
            if (clash != null) { return "Already booked that day by a confirmed event. Pick another date to confirm."; }

            if (guests == 0) { return "No guests yet. Needs at least 1 before confirming."; }
            return null;
        }

        protected override async Task<string> ValidateAndSaveAsync()
        {
            // Completed and Cancelled events are final (the Edit button is hidden for them anyway)
            if (existing != null && FormRules.IsFinal(existing.Status))
            {
                return "Completed or Cancelled events cannot be changed.";
            }

            // Quick checks for usability. Everything else (date not in the past, active venue,
            // active staff and vendors, capacity and clashes for Confirmed events) is checked by
            // EventService, and its message is shown. An enquiry may go over capacity or share a
            // day with another booking: the backend allows it and stops it at confirmation.
            string name = FormRules.NormaliseName(txtName.Text);
            string type = (string)cboType.SelectedItem;
            string problem = FormRules.RequiredText(name, "Event name", FormRules.MaxNameLength);
            if (problem == null && type == null) { problem = "Event type is not one of the standard event types."; }
            if (problem == null) { problem = FormRules.OtherPairing(type, txtOtherType.Text, "Other event type"); }
            if (problem == null) { problem = FormRules.OptionalTextCheck(txtDescription.Text, "Event description", FormRules.MaxEventDescriptionLength); }
            if (problem != null) { return problem; }

            int clientId = SelectedComboId(cboClient);
            int venueId = SelectedComboId(cboVenue);
            int staffId = SelectedComboId(cboStaff);
            if (clientId == -1) { return "Please choose a client."; }
            if (venueId == -1) { return "Please choose a venue."; }
            if (staffId == -1) { return "Please choose who is in charge."; }

            string other = type == "Other" ? txtOtherType.Text : null;
            DateTime date = dtpDate.Value.Date;
            int guests = (int)numGuests.Value;

            int[] vendorIds = new int[lstVendors.CheckedItems.Count];
            for (int i = 0; i < vendorIds.Length; i++)
            {
                vendorIds[i] = ((ComboItem)lstVendors.CheckedItems[i]).Id;
            }

            // New event: always created as an Enquiry, with its vendors, in one backend transaction
            if (existing == null)
            {
                ServiceResult<int> created = await Backend.Events.CreateEnquiryAsync(Session.Current, clientId, venueId, staffId,
                    name, type, other, txtDescription.Text, date, guests, vendorIds);
                problem = Backend.Problem(created);
                if (problem != null)
                {
                    // Lost connection or timeout: the enquiry may or may not exist now. Nothing is retried;
                    // the lists are reloaded so the user can see whether it was created before saving again.
                    if (created.GetErrorCode() == ServiceErrorCodes.DatabaseError)
                    {
                        await AppData.ReloadAsync();
                        return "The database stopped responding, so the enquiry may or may not have been created. "
                            + "Check the Events list before saving again.";
                    }
                    return problem;
                }
                SavedEventId = created.GetValue();
                return null;
            }

            // Edit: one backend call per kind of change, only for what actually changed
            int id = existing.EventId;
            string oldOther = existing.EventType == "Other" ? existing.OtherEventType : null;
            bool detailsChanged = name != FormRules.NormaliseName(existing.EventName) || type != existing.EventType
                || !SameText(other, oldOther) || !SameText(txtDescription.Text, existing.Description)
                || guests != existing.GuestCount;
            bool moved = existing.EventDate.Date != date || existing.VenueId != venueId;
            bool savedSomething = false;
            ServiceResult<bool> step;

            // For a Confirmed event, each call checks the guest count against the venue the event is at
            // when that call runs. With more guests, move first: the old count fits the new venue whenever
            // the new count does. With the same or fewer guests, save the details first: the new count
            // fits the current venue. The backend still checks every step.
            bool moveFirst = moved && guests > existing.GuestCount;

            if (moveFirst)
            {
                step = await Backend.Events.RescheduleAsync(Session.Current, id, venueId, date);
                problem = Backend.Problem(step);
                if (problem != null) { return await StopAfterProblem(savedSomething, problem, step.GetErrorCode(), id); }
                savedSomething = true;
            }

            if (detailsChanged)
            {
                step = await Backend.Events.UpdateEventDetailsAsync(Session.Current, id, name, type, other,
                    txtDescription.Text, guests);
                problem = Backend.Problem(step);
                if (problem != null) { return await StopAfterProblem(savedSomething, problem, step.GetErrorCode(), id); }
                savedSomething = true;
            }

            if (moved && !moveFirst)
            {
                step = await Backend.Events.RescheduleAsync(Session.Current, id, venueId, date);
                problem = Backend.Problem(step);
                if (problem != null) { return await StopAfterProblem(savedSomething, problem, step.GetErrorCode(), id); }
                savedSomething = true;
            }

            if (existing.StaffId != staffId)
            {
                step = await Backend.Events.ReassignStaffAsync(Session.Current, id, staffId);
                problem = Backend.Problem(step);
                if (problem != null) { return await StopAfterProblem(savedSomething, problem, step.GetErrorCode(), id); }
                savedSomething = true;
            }

            // Vendors: remove the unticked ones, then add the newly ticked ones
            for (int i = 0; i < existing.VendorIds.Length; i++)
            {
                if (Contains(vendorIds, existing.VendorIds[i])) { continue; }
                step = await Backend.Events.RemoveVendorAsync(Session.Current, id, existing.VendorIds[i]);
                problem = Backend.Problem(step);
                if (problem != null) { return await StopAfterProblem(savedSomething, problem, step.GetErrorCode(), id); }
                savedSomething = true;
            }
            for (int i = 0; i < vendorIds.Length; i++)
            {
                if (Contains(existing.VendorIds, vendorIds[i])) { continue; }
                step = await Backend.Events.AssignVendorAsync(Session.Current, id, vendorIds[i]);
                problem = Backend.Problem(step);
                if (problem != null) { return await StopAfterProblem(savedSomething, problem, step.GetErrorCode(), id); }
                savedSomething = true;
            }

            SavedEventId = id;
            return null;
        }

        // A step did not go through. Nothing is undone and nothing is retried automatically.
        // Refused by a rule: that step was not saved. Lost connection or timeout (DatabaseError): that
        // step may or may not have been saved. Either way, when anything may have been saved the records
        // are reloaded at once, so every screen shows what is really saved, and this form compares
        // against the saved event, so pressing Save again only repeats the steps still missing.
        private async Task<string> StopAfterProblem(bool savedSomething, string problem, string errorCode, int id)
        {
            // The session has ended: the main window is closing, so there is nothing to reload
            if (errorCode == ServiceErrorCodes.SessionExpired || errorCode == ServiceErrorCodes.NotAuthenticated)
            {
                return problem;
            }

            bool uncertain = errorCode == ServiceErrorCodes.DatabaseError;
            if (!savedSomething && !uncertain) { return problem; }

            string reloadError = await AppData.ReloadAsync();
            EventItem fresh = AppData.FindEvent(id);
            if (fresh != null) { existing = fresh; }

            string message;
            if (uncertain)
            {
                message = (savedSomething ? "Some changes were saved. " : "")
                    + "The database stopped responding during the last change, so it may or may not have been saved. "
                    + "Check the event before saving again.";
            }
            else
            {
                message = "Some changes were saved, but not all: " + problem;
            }

            if (reloadError != null)
            {
                message += " The saved records could not be reloaded: " + reloadError;
            }
            return message;
        }

        // Text fields compared the way the backend stores them (trimmed, empty means none)
        private static bool SameText(string first, string second)
        {
            string a = first == null ? "" : first.Trim();
            string b = second == null ? "" : second.Trim();
            return a == b;
        }

        private static bool Contains(int[] values, int value)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] == value) { return true; }
            }
            return false;
        }
    }
}
