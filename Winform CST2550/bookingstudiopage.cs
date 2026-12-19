using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EventManagementSystem.Agent;
using EventManagementSystem.Security;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    
    internal class BookingStudioPage : Panel
    {
        private readonly RoundedPanel detailsCard, venueCard, staffCard, footer;
        private readonly ComboBox cboClient, cboType;
        private readonly TextBox txtName, txtOther, txtPreferences;
        private readonly DateTimePicker dtpDate;
        private readonly NumericUpDown numGuests;
        private readonly Button btnFind, btnAskAi, btnCreate;
        private readonly ListBox lstVenues, lstStaff;
        private readonly Label lblVenueNote, lblStaffNote, lblSummary, lblError;

        private VenueRecommendation[] venues = new VenueRecommendation[0];
        private readonly List<StaffLoadItem> staffLoads = new List<StaffLoadItem>();

        private string resultsKey;               // the details the shown results belong to
        private string adviceKey;                // the details + venues the last AI advice belongs to
        private VenueRecommendation[] lastAdvice;
        private int requestVersion;              // newer requests make older answers stale
        private bool busy;

        private static readonly Color BestFitColour = Color.FromArgb(22, 163, 74);
        private static readonly Color EnquiryColour = Color.FromArgb(217, 119, 6);
        private static readonly Color ConfirmedColour = Color.FromArgb(37, 99, 235);

        public BookingStudioPage()
        {
            BackColor = Theme.PageBack;
            AutoScroll = true;
            Ui.AddPageHeader(this, "Booking Studio",
                "Plan an enquiry in one place: best-fit venues, AI advice and staff allocation. Nothing is saved until you confirm.");

            // Event details
            detailsCard = Ui.Card(30, 104, 330, 560);
            Controls.Add(detailsCard);
            AddCardTitle(detailsCard, "1 · Event details");
            int y = 52;
            cboClient = new ComboBox(); AddField(detailsCard, "Client", cboClient, ref y);
            cboClient.DropDownStyle = ComboBoxStyle.DropDownList;
            txtName = new TextBox(); AddField(detailsCard, "Event name", txtName, ref y);
            txtName.MaxLength = FormRules.MaxNameLength;
            cboType = new ComboBox(); AddField(detailsCard, "Event type", cboType, ref y);
            cboType.DropDownStyle = ComboBoxStyle.DropDownList;
            cboType.Items.AddRange(AppData.EventTypes);
            cboType.SelectedIndex = 0;
            txtOther = new TextBox(); AddField(detailsCard, "If \"Other\", what kind of event?", txtOther, ref y);
            txtOther.MaxLength = FormRules.MaxOtherLength;
            dtpDate = new DateTimePicker(); AddField(detailsCard, "Date", dtpDate, ref y);
            dtpDate.Format = DateTimePickerFormat.Long;
            dtpDate.Value = DateTime.Today.AddDays(30);
            numGuests = new NumericUpDown(); AddField(detailsCard, "Number of guests", numGuests, ref y);
            numGuests.Minimum = 1; numGuests.Maximum = 100000; numGuests.Value = 50;
            txtPreferences = new TextBox(); AddField(detailsCard, "Preferences for the AI advisor (optional)", txtPreferences, ref y);
            txtPreferences.MaxLength = 300;
            Label prefNote = Note(detailsCard, "Sent to the AI only when you press \"Ask AI advisor\". No personal details.", y - 6);
            prefNote.Height = 32;
            btnFind = Ui.PrimaryButton("Find venues & staff", 20, y + 30, 290);
            btnFind.Click += Find_Click;
            detailsCard.Controls.Add(btnFind);

            // Venues
            venueCard = Ui.Card(380, 104, 420, 560);
            Controls.Add(venueCard);
            AddCardTitle(venueCard, "2 · Venue");
            btnAskAi = Ui.SmallButton("Ask AI advisor", false, 150);
            btnAskAi.Click += AskAi_Click;
            venueCard.Controls.Add(btnAskAi);
            lblVenueNote = Note(venueCard, "Enter the details and press \"Find venues & staff\".", 52);
            lblVenueNote.Height = 36;
            lstVenues = MakeList(84);
            lstVenues.DrawItem += Venue_Draw;
            lstVenues.SelectedIndexChanged += (sender, e) => UpdateSummary();
            venueCard.Controls.Add(lstVenues);

            // Staff allocation 
            staffCard = Ui.Card(820, 104, 380, 560);
            Controls.Add(staffCard);
            AddCardTitle(staffCard, "3 · Staff allocation");
            lblStaffNote = Note(staffCard, "Recommended: the lowest workload (enquiries + confirmed events), lowest staff ID on a tie. Pick anyone else to override.", 52);
            lblStaffNote.Height = 36;
            lstStaff = MakeList(52);
            lstStaff.DrawItem += Staff_Draw;
            lstStaff.SelectedIndexChanged += (sender, e) => UpdateSummary();
            staffCard.Controls.Add(lstStaff);

            //  Summary and confirmation 
            footer = Ui.Card(30, 680, 1170, 96);
            Controls.Add(footer);
            lblSummary = new Label();
            lblSummary.Font = Theme.Body;
            lblSummary.ForeColor = Theme.TextDark;
            lblSummary.UseMnemonic = false;
            lblSummary.Location = new Point(20, 14);
            footer.Controls.Add(lblSummary);
            lblError = Ui.ErrorLabel(20, 50, 600);
            lblError.Height = 36;
            footer.Controls.Add(lblError);
            btnCreate = Ui.PrimaryButton("Create enquiry...", 0, 24, 200);
            btnCreate.Click += Create_Click;
            footer.Controls.Add(btnCreate);

            // Changing a detail makes the shown results out of date
            txtName.TextChanged += (sender, e) => UpdateSummary();
            cboClient.SelectedIndexChanged += (sender, e) => UpdateSummary();
            cboType.SelectedIndexChanged += (sender, e) => DetailsChanged();
            dtpDate.ValueChanged += (sender, e) => DetailsChanged();
            numGuests.ValueChanged += (sender, e) => DetailsChanged();

            Resize += (sender, e) => LayoutCards();
            LayoutCards();
            RefreshData();
            UpdateAiButton();
        }

     

        private void LayoutCards()
        {
            int width = Math.Max(1100, ClientSize.Width - 60);
            int detailsWidth = 330;
            int rest = width - detailsWidth - 40;
            int venueWidth = rest * 53 / 100;
            int staffWidth = rest - venueWidth;
            int height = Math.Max(520, ClientSize.Height - 104 - 130);

            detailsCard.SetBounds(30, 104, detailsWidth, height);
            venueCard.SetBounds(30 + detailsWidth + 20, 104, venueWidth, height);
            staffCard.SetBounds(venueCard.Right + 20, 104, staffWidth, height);
            footer.SetBounds(30, 104 + height + 16, width, 96);

            btnAskAi.Location = new Point(venueCard.Width - btnAskAi.Width - 20, 12);
            lblVenueNote.Width = venueCard.Width - 40;
            lstVenues.SetBounds(16, 94, venueCard.Width - 32, venueCard.Height - 110);
            lblStaffNote.Width = staffCard.Width - 40;
            lstStaff.SetBounds(16, 94, staffCard.Width - 32, staffCard.Height - 110);
            btnCreate.Location = new Point(footer.Width - btnCreate.Width - 22, 24);
            lblSummary.Size = new Size(footer.Width - btnCreate.Width - 60, 34);
            lblError.Width = footer.Width - btnCreate.Width - 60;
        }

        private static void AddCardTitle(Control card, string text)
        {
            Label title = new Label();
            title.Text = text;
            title.Font = Theme.Heading;
            title.ForeColor = Theme.TextDark;
            title.AutoSize = true;
            title.Location = new Point(18, 16);
            card.Controls.Add(title);
        }

        private static void AddField(Control card, string label, Control input, ref int y)
        {
            Label lbl = new Label();
            lbl.Text = label;
            lbl.Font = Theme.SmallBold;
            lbl.ForeColor = Theme.TextMuted;
            lbl.AutoSize = true;
            lbl.Location = new Point(20, y);
            card.Controls.Add(lbl);

            input.Font = new Font("Segoe UI", 10.5F);
            input.Location = new Point(20, y + 20);
            input.Width = 290;
            input.BackColor = Theme.InputBack;
            input.ForeColor = Theme.TextDark;
            card.Controls.Add(input);
            y += 58;
        }

        private static Label Note(Control card, string text, int y)
        {
            Label note = new Label();
            note.Text = text;
            note.Font = Theme.Small;
            note.ForeColor = Theme.TextMuted;
            note.AutoSize = false;
            note.UseMnemonic = false;
            note.Size = new Size(card.Width - 40, 20);
            note.Location = new Point(20, y);
            card.Controls.Add(note);
            return note;
        }

        private static ListBox MakeList(int itemHeight)
        {
            ListBox list = new ListBox();
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.ItemHeight = itemHeight;
            list.BorderStyle = BorderStyle.None;
            list.BackColor = Theme.CardBack;
            list.IntegralHeight = false;
            return list;
        }

        

        // Called when the page is shown and after every reload: refreshes the client list
        public void RefreshData()
        {
            int selectedClient = SelectedId(cboClient);
            cboClient.Items.Clear();
            foreach (ClientItem c in AppData.Clients)
            {
                cboClient.Items.Add(new ComboItem(c.ClientId, c.FullName));
            }
            SelectById(cboClient, selectedClient);
            if (cboClient.SelectedIndex == -1 && cboClient.Items.Count > 0) { cboClient.SelectedIndex = 0; }
            UpdateAiButton();
            UpdateSummary();
        }

        private string CurrentKey()
        {
            return dtpDate.Value.Date.ToString("yyyy-MM-dd") + "|" + (int)numGuests.Value + "|" + (string)cboType.SelectedItem;
        }

        private bool ResultsAreCurrent()
        {
            return resultsKey != null && resultsKey == CurrentKey();
        }

        private void DetailsChanged()
        {
            if (resultsKey != null && !ResultsAreCurrent())
            {
                lblVenueNote.Text = "The details changed. Press \"Find venues & staff\" again.";
                lblVenueNote.ForeColor = EnquiryColour;
            }
            UpdateSummary();
        }

        private void UpdateAiButton()
        {
            bool configured = Backend.VenueAdvisor.IsConfigured();
            Ui.SetUsable(btnAskAi, configured);
            btnAskAi.AccessibleDescription = configured ? null : "The AI advisor is not configured (ANTHROPIC_API_KEY is not set).";
        }

        // Find suitable venues  and the staff workload 
        private async void Find_Click(object sender, EventArgs e)
        {
            if (busy) { return; }
            lblError.Text = "";
            UserSession owner = Session.Current;
            if (owner == null) { return; }

            DateTime date = dtpDate.Value.Date;
            int guests = (int)numGuests.Value;
            string key = CurrentKey();
            int version = ++requestVersion;
            busy = true;
            UseWaitCursor = true;
            try
            {
                ServiceResult<VenueAvailability[]> found = await Backend.Recommendations.FindSuitableVenuesAsync(owner, date, guests);
                List<StaffLoadItem> loads = new List<StaffLoadItem>();
                string staffError = found.GetIsSuccess() ? await Recommendations.LoadStaffLoadsAsync(loads) : null;

                // A newer request, a sign-out or another user: this answer is no longer wanted
                if (version != requestVersion || owner != Session.Current || IsDisposed) { return; }

                string problem = Backend.Problem(found);
                if (problem != null)
                {
                    ClearResults(problem);
                    return;
                }

                VenueAvailability[] suitable = found.GetValue();
                venues = VenueRecommendation.FromSuitable(suitable);
                // The AI's earlier advice is reused only for exactly the same details and venues
                if (lastAdvice != null && adviceKey == AdviceKey(suitable)) { venues = lastAdvice; }
                resultsKey = key;
                FillVenueList(0);
                lblVenueNote.ForeColor = Theme.TextMuted;
                lblVenueNote.Text = suitable.Length == 0
                    ? "No active venue is free with enough capacity on this date. Try another date or fewer guests."
                    : suitable.Length + " suitable venue(s), smallest first. \"Best fit\" is the recommendation.";

                staffLoads.Clear();
                staffLoads.AddRange(loads);
                lstStaff.Items.Clear();
                for (int i = 0; i < staffLoads.Count; i++) { lstStaff.Items.Add(staffLoads[i].StaffId); }
                if (lstStaff.Items.Count > 0) { lstStaff.SelectedIndex = 0; }   
                lblStaffNote.ForeColor = staffError == null ? Theme.TextMuted : Theme.NumberRed;
                if (staffError != null) { lblStaffNote.Text = staffError; }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine(ex.ToString());
                if (version == requestVersion && !IsDisposed) { ClearResults(Backend.UnreachableMessage(ex)); }
            }
            finally
            {
                if (version == requestVersion) { busy = false; UseWaitCursor = false; }
                UpdateSummary();
            }
        }

        // Ask the AI Venue Advisor to explain and rank the venues already found 
        private async void AskAi_Click(object sender, EventArgs e)
        {
            if (busy) { return; }
            if (!Backend.VenueAdvisor.IsConfigured())
            {
                MessageBox.Show("The AI advisor is not configured. Set the ANTHROPIC_API_KEY environment variable "
                    + "(and optionally EMS_AI_MODEL) before starting the application.", "AI advisor",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!ResultsAreCurrent() || venues.Length == 0)
            {
                lblVenueNote.Text = "Find suitable venues first; the AI only explains venues that are free and big enough.";
                lblVenueNote.ForeColor = EnquiryColour;
                return;
            }

            VenueAvailability[] suitable = CurrentAvailabilities();
            string key = AdviceKey(suitable);
            int selectedVenue = SelectedVenueId();
            if (lastAdvice != null && adviceKey == key)
            {
                venues = lastAdvice;
                FillVenueList(selectedVenue);
                lblVenueNote.Text = "Showing the AI's earlier advice for these details (no new request).";
                return;
            }

            UserSession owner = Session.Current;
            if (owner == null) { return; }
            int version = ++requestVersion;
            busy = true;
            UseWaitCursor = true;
            lblVenueNote.ForeColor = Theme.TextMuted;
            lblVenueNote.Text = "Asking the AI advisor...";
            try
            {
                ServiceResult<VenueRecommendation[]> advice = await Backend.VenueAdvisor.RecommendAsync(suitable,
                    (string)cboType.SelectedItem, txtPreferences.Text);
                if (version != requestVersion || owner != Session.Current || IsDisposed) { return; }

                if (!advice.GetIsSuccess())
                {
                    lblVenueNote.ForeColor = Theme.NumberRed;
                    lblVenueNote.Text = advice.GetMessage();
                    return;
                }

                venues = advice.GetValue();
                lastAdvice = venues;
                adviceKey = key;
                FillVenueList(selectedVenue);
                lblVenueNote.Text = "AI advice added. \"Best fit\" is still the system's recommendation; the AI's picks are marked.";
            }
            finally
            {
                if (version == requestVersion) { busy = false; UseWaitCursor = false; }
            }
        }

        // Create the enquiry after an explicit confirmation
        private async void Create_Click(object sender, EventArgs e)
        {
            if (busy) { return; }
            lblError.Text = "";
            string problem = CheckReady();
            if (problem != null) { lblError.Text = problem; return; }

            int clientId = SelectedId(cboClient);
            VenueRecommendation venue = venues[lstVenues.SelectedIndex];
            StaffLoadItem staff = staffLoads[lstStaff.SelectedIndex];
            StaffLoadItem recommended = Recommendations.FindRecommended(staffLoads);
            string name = FormRules.NormaliseName(txtName.Text);
            string type = (string)cboType.SelectedItem;
            string other = type == "Other" ? txtOther.Text : null;
            DateTime date = dtpDate.Value.Date;
            int guests = (int)numGuests.Value;

            string staffText = staff.StaffName + (staff.IsRecommended ? " (recommended)"
                : " (your choice; recommended: " + (recommended == null ? "none" : recommended.StaffName) + ")");
            string message = "Create this enquiry?\n\n"
                + "Client:  " + AppData.ClientName(clientId) + "\n"
                + "Event:  " + name + " (" + (type == "Other" ? other : type) + ")\n"
                + "Date:  " + date.ToString("dddd d MMMM yyyy") + "\n"
                + "Guests:  " + guests + "\n"
                + "Venue:  " + venue.GetAvailability().GetVenue().GetName() + " (holds " + venue.GetAvailability().GetVenue().GetCapacity() + ")"
                + (venue.GetIsBestFit() ? " - best fit" : "") + "\n"
                + "Staff in charge:  " + staffText + "\n\n"
                + "It is saved as an Enquiry: the venue is not reserved until the event is confirmed.";
            if (MessageBox.Show(message, "Confirm new enquiry", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            UserSession owner = Session.Current;
            if (owner == null) { return; }
            busy = true;
            UseWaitCursor = true;
            try
            {
                // The chosen person must still be active 
                ServiceResult<StaffWorkload> chosen = await Backend.Recommendations.ChooseStaffAsync(owner, staff.StaffId);
                problem = Backend.Problem(chosen);
                if (problem != null) { lblError.Text = problem; return; }

                ServiceResult<int> created = await Backend.Events.CreateEnquiryAsync(owner, clientId, venue.GetVenueId(),
                    chosen.GetValue().GetStaffId(), name, type, other, null, date, guests, new int[0]);
                problem = Backend.Problem(created);
                if (problem != null)
                {
                    // Lost connection or timeout the enquiry may or may not exist.
                    if (created.GetErrorCode() == ServiceErrorCodes.DatabaseError)
                    {
                        await AppData.ReloadAsync();
                        lblError.Text = "The database stopped responding, so the enquiry may or may not have been created. "
                            + "Check the Events list before trying again.";
                        return;
                    }
                    lblError.Text = problem;
                    return;
                }

                await AppData.ReloadAsync();
                if (IsDisposed) { return; }
                EventItem saved = AppData.FindEvent(created.GetValue());
                Toast.Show(this, "Enquiry " + (saved != null ? saved.BookingRef : "#" + created.GetValue()) + " created");
                txtName.Text = "";
                // Workloads changed: the results must be found again before the next enquiry
                ClearResults("Enquiry created. Enter the next event's details and press \"Find venues & staff\".");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine(ex.ToString());
                lblError.Text = Backend.UnreachableMessage(ex);
            }
            finally
            {
                busy = false;
                UseWaitCursor = false;
                UpdateSummary();
            }
        }

        private string CheckReady()
        {
            if (!ResultsAreCurrent()) { return "Press \"Find venues & staff\" for the current details first."; }
            if (SelectedId(cboClient) == -1) { return "Please choose a client."; }
            string name = FormRules.NormaliseName(txtName.Text);
            string type = (string)cboType.SelectedItem;
            string problem = FormRules.RequiredText(name, "Event name", FormRules.MaxNameLength);
            if (problem == null && type == null) { problem = "Event type is not one of the standard event types."; }
            if (problem == null) { problem = FormRules.OtherPairing(type, txtOther.Text, "Other event type"); }
            if (problem != null) { return problem; }
            if (lstVenues.SelectedIndex < 0 || lstVenues.SelectedIndex >= venues.Length) { return "Please choose a venue."; }
            if (lstStaff.SelectedIndex < 0 || lstStaff.SelectedIndex >= staffLoads.Count) { return "Please choose who is in charge."; }
            return null;
        }

        private void ClearResults(string note)
        {
            venues = new VenueRecommendation[0];
            resultsKey = null;
            lstVenues.Items.Clear();
            staffLoads.Clear();
            lstStaff.Items.Clear();
            lblVenueNote.Text = note;
            lblVenueNote.ForeColor = Theme.TextMuted;
        }

        private void FillVenueList(int selectVenueId)
        {
            lstVenues.Items.Clear();
            int select = venues.Length > 0 ? 0 : -1;
            for (int i = 0; i < venues.Length; i++)
            {
                lstVenues.Items.Add(venues[i].GetVenueId());
                if (venues[i].GetVenueId() == selectVenueId) { select = i; }
            }
            lstVenues.SelectedIndex = select;
        }

        private VenueAvailability[] CurrentAvailabilities()
        {
            VenueAvailability[] result = new VenueAvailability[venues.Length];
            for (int i = 0; i < venues.Length; i++) { result[i] = venues[i].GetAvailability(); }
            return result;
        }

        private string AdviceKey(VenueAvailability[] suitable)
        {
            string key = CurrentKey() + "|" + txtPreferences.Text.Trim();
            for (int i = 0; i < suitable.Length; i++) { key += "|" + suitable[i].GetVenue().GetVenueId(); }
            return key;
        }

        private int SelectedVenueId()
        {
            int i = lstVenues.SelectedIndex;
            return i >= 0 && i < venues.Length ? venues[i].GetVenueId() : 0;
        }

        private void UpdateSummary()
        {
            string problem = CheckReady();
            bool usable = problem == null && !busy;
            btnCreate.BackColor = usable ? Theme.Accent : Theme.Mix(Theme.Accent, Theme.CardBack, 0.55);
            btnCreate.Cursor = usable ? Cursors.Hand : Cursors.Default;
            if (problem != null)
            {
                lblSummary.Text = "Ready when the details, a venue and the person in charge are chosen.";
                return;
            }
            VenueRecommendation venue = venues[lstVenues.SelectedIndex];
            StaffLoadItem staff = staffLoads[lstStaff.SelectedIndex];
            lblSummary.Text = FormRules.NormaliseName(txtName.Text) + " · " + dtpDate.Value.ToString("d MMM yyyy") + " · "
                + (int)numGuests.Value + " guests · " + venue.GetAvailability().GetVenue().GetName() + " · " + staff.StaffName
                + (staff.IsRecommended ? " (recommended)" : " (override)");
        }

        // Drawing 

        private void Venue_Draw(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= venues.Length) { return; }
            VenueRecommendation rec = venues[e.Index];
            VenueAvailability a = rec.GetAvailability();
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            Rectangle box = new Rectangle(e.Bounds.X + 2, e.Bounds.Y + 3, e.Bounds.Width - 6, e.Bounds.Height - 6);
            using (SolidBrush back = new SolidBrush(selected ? Theme.AccentSoft : Theme.CardBack))
            using (GraphicsPath path = Ui.RoundedRect(box, 10))
            using (Pen pen = new Pen(selected ? Theme.Accent : Theme.Border))
            {
                g.FillPath(back, path);
                g.DrawPath(pen, path);
            }

            int x = box.X + 12;
            int right = box.Right - 10;
            if (rec.GetAiRank() > 0) { right = DrawPill(g, "AI pick " + rec.GetAiRank(), Theme.Accent, right, box.Y + 8) - 6; }
            if (rec.GetIsBestFit()) { right = DrawPill(g, "Best fit", BestFitColour, right, box.Y + 8) - 6; }
            TextRenderer.DrawText(g, a.GetVenue().GetName(), Theme.BodyBold, new Rectangle(x, box.Y + 7, Math.Max(0, right - x), 20),
                Theme.TextDark, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            string details = a.GetVenue().GetLocation() + " · holds " + a.GetVenue().GetCapacity()
                + " · " + (a.GetVenue().GetCapacity() - a.GetGuestCount()) + " spare";
            TextRenderer.DrawText(g, details, Theme.Small, new Rectangle(x, box.Y + 29, box.Width - 24, 18), Theme.TextMuted,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (a.GetHasEnquiry())
            {
                TextRenderer.DrawText(g, "Another enquiry on this day (still free)", Theme.Small,
                    new Rectangle(x, box.Y + 29, box.Width - 24, 18), EnquiryColour, TextFormatFlags.Right | TextFormatFlags.NoPrefix);
            }
            if (rec.GetReason().Length > 0)
            {
                TextRenderer.DrawText(g, "AI: " + rec.GetReason(), Theme.Small, new Rectangle(x, box.Y + 47, box.Width - 24, 28),
                    Theme.TextDark, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private void Staff_Draw(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= staffLoads.Count) { return; }
            StaffLoadItem load = staffLoads[e.Index];
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (SolidBrush back = new SolidBrush(selected ? Theme.AccentSoft : Theme.CardBack))
            {
                g.FillRectangle(back, e.Bounds);
            }

            int x = e.Bounds.X + 10, y = e.Bounds.Y + 4;
            int right = e.Bounds.Right - 10;
            if (load.IsRecommended) { right = DrawPill(g, "Recommended", BestFitColour, right, y) - 6; }
            TextRenderer.DrawText(g, load.StaffName + "  ·  " + load.Role, Theme.BodyBold, new Rectangle(x, y, Math.Max(0, right - x), 20),
                Theme.TextDark, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            int most = 1;
            foreach (StaffLoadItem w in staffLoads) { most = Math.Max(most, w.Total); }
            const int barWidth = 120;
            Rectangle bar = new Rectangle(x, y + 30, barWidth, 6);
            using (SolidBrush track = new SolidBrush(Theme.Border)) g.FillRectangle(track, bar);
            int enquiryWidth = barWidth * load.Enquiries / most;
            int confirmedWidth = barWidth * load.Confirmed / most;
            using (SolidBrush b = new SolidBrush(EnquiryColour)) g.FillRectangle(b, bar.X, bar.Y, enquiryWidth, bar.Height);
            using (SolidBrush b = new SolidBrush(ConfirmedColour)) g.FillRectangle(b, bar.X + enquiryWidth, bar.Y, confirmedWidth, bar.Height);
            string counts = load.Enquiries + (load.Enquiries == 1 ? " enquiry" : " enquiries") + " · " + load.Confirmed + " confirmed";
            TextRenderer.DrawText(g, counts, Theme.Small, new Point(x + barWidth + 10, y + 25), Theme.TextMuted);
        }

        private static int DrawPill(Graphics g, string text, Color colour, int right, int y)
        {
            Size size = TextRenderer.MeasureText(text, Theme.SmallBold);
            Rectangle pill = new Rectangle(right - size.Width - 14, y, size.Width + 14, 20);
            using (GraphicsPath path = Ui.RoundedRect(pill, 10))
            using (SolidBrush brush = new SolidBrush(colour))
            {
                g.FillPath(brush, path);
            }
            TextRenderer.DrawText(g, text, Theme.SmallBold, pill, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return pill.Left;
        }


        private static int SelectedId(ComboBox box)
        {
            ComboItem item = box.SelectedItem as ComboItem;
            return item == null ? -1 : item.Id;
        }

        private static void SelectById(ComboBox box, int id)
        {
            for (int i = 0; i < box.Items.Count; i++)
            {
                if (((ComboItem)box.Items[i]).Id == id) { box.SelectedIndex = i; return; }
            }
        }
    }
}
