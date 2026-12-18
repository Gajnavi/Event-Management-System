using System;
using System.Threading.Tasks;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // Shows one event: booking reference, status progress, key facts,
    // and buttons to move it along (Confirm -> Complete) or cancel it.
    internal class EventDetailsForm : Form
    {
        private EventItem ev;   // replaced by the reloaded record after every change
        private readonly Panel body;

        // True if anything was changed, so the list behind can refresh
        public bool Changed { get; private set; }

        public EventDetailsForm(EventItem ev)
        {
            this.ev = ev;

            Text = "Event details";
            ClientSize = new Size(800, 650);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.CardBack;
            Font = Theme.Body;

            body = new Panel();
            body.Dock = DockStyle.Fill;
            Controls.Add(body);

            Panel strip = new Panel();
            strip.BackColor = Theme.Accent;
            strip.Dock = DockStyle.Top;
            strip.Height = 6;
            Controls.Add(strip);

            BuildContent();
        }

        // Everything is built in one place, so after a change we can just rebuild
        private void BuildContent()
        {
            body.Controls.Clear();

            // Header
            Label lblTitle = new Label();
            lblTitle.Text = ev.EventName;
            lblTitle.Font = Theme.Title;
            lblTitle.ForeColor = Theme.TextDark;
            lblTitle.UseMnemonic = false; // show & as & (not as an underline)
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(30, 22);
            body.Controls.Add(lblTitle);

            Label lblSub = new Label();
            lblSub.Text = ev.BookingRef + "   ·   " + ev.TypeText;
            lblSub.Font = Theme.Subtitle;
            lblSub.ForeColor = Theme.TextMuted;
            lblSub.UseMnemonic = false; // show & as & (not as an underline)
            lblSub.AutoSize = true;
            lblSub.Location = new Point(33, 66);
            body.Controls.Add(lblSub);

            // Status progress
            Panel stepper = new Panel();
            stepper.Location = new Point(32, 104);
            stepper.Size = new Size(736, 78);
            stepper.Paint += Stepper_Paint;
            body.Controls.Add(stepper);

            // Info cards (3 across, 2 down)
            ClientItem client = AppData.FindClient(ev.ClientId);
            VenueItem venue = AppData.FindVenue(ev.VenueId);
            StaffItem staff = AppData.FindStaff(ev.StaffId);

            AddInfoCard(0, 0, "CLIENT", client == null ? "?" : client.FullName, client == null ? "" : client.Phone);
            AddInfoCard(1, 0, "DATE", ev.EventDate.ToString("ddd dd MMM yyyy"), WhenText(ev.EventDate));
            AddInfoCard(2, 0, "GUESTS", ev.GuestCount.ToString(),
                venue == null ? "" : "of " + venue.Capacity + " capacity");
            AddInfoCard(0, 1, "VENUE", venue == null ? "?" : venue.Name, venue == null ? "" : venue.Location);
            AddInfoCard(1, 1, "STAFF IN CHARGE", staff == null ? "?" : staff.StaffName, staff == null ? "" : staff.Email);
            AddInfoCard(2, 1, "VENDORS", ev.VendorIds.Length == 0 ? "None yet" : ev.VendorIds.Length + " booked", VendorNames());

            // Notes
            body.Controls.Add(Ui.FieldLabel("Notes", 32, 410));
            Label lblNotes = new Label();
            lblNotes.Text = string.IsNullOrEmpty(ev.Description) ? "No notes added." : ev.Description;
            lblNotes.Font = Theme.Body;
            lblNotes.ForeColor = Theme.TextMuted;
            lblNotes.UseMnemonic = false; // show & as & (not as an underline)
            lblNotes.AutoSize = false;
            lblNotes.Size = new Size(736, 60);
            lblNotes.Location = new Point(32, 434);
            body.Controls.Add(lblNotes);

            // Client-facing buttons
            Button btnPresent = Ui.SecondaryButton("Client view", 32, 500, 190);
            btnPresent.Click += Present_Click;
            body.Controls.Add(btnPresent);

            // The booking confirmation is only for confirmed events
            // (an enquiry gets a proposal instead, from presentation mode)
            if (ev.Status == "Confirmed")
            {
                Button btnConfirmation = Ui.SecondaryButton("Booking confirmation", 32 + 190 + 12, 500, 220);
                btnConfirmation.Click += Confirmation_Click;
                body.Controls.Add(btnConfirmation);
            }

            // Main buttons
            int y = 572;
            Button btnClose = Ui.SecondaryButton("Close", 800 - 32 - 110, y, 110);
            btnClose.DialogResult = DialogResult.OK;
            body.Controls.Add(btnClose);
            CancelButton = btnClose;

            // Completed and Cancelled events are final, so they can't be edited
            Button btnEdit = Ui.SecondaryButton("Edit", btnClose.Left - 12 - 110, y, 110);
            btnEdit.Click += Edit_Click;
            bool canEdit = !FormRules.IsFinal(ev.Status);
            btnEdit.Visible = canEdit;
            body.Controls.Add(btnEdit);
            // (use canEdit, not btnEdit.Visible: Visible reads false until the window is on screen)
            int nextRight = canEdit ? btnEdit.Left : btnClose.Left;

            // The main action depends on where the event is in its life
            string nextAction = null;
            if (ev.Status == "Enquiry") { nextAction = "Confirm event"; }
            else if (ev.Status == "Confirmed") { nextAction = "Mark completed"; }

            if (nextAction != null)
            {
                Button btnNext = Ui.PrimaryButton(nextAction, nextRight - 12 - 180, y, 180);
                btnNext.Click += NextStatus_Click;
                body.Controls.Add(btnNext);
            }

            // A cancelled event stays as a record; rebooking makes a new event from it
            if (ev.Status == "Cancelled")
            {
                Button btnRebook = Ui.PrimaryButton("Rebook as new event", nextRight - 12 - 210, y, 210);
                btnRebook.Click += Rebook_Click;
                body.Controls.Add(btnRebook);
            }

            if (ev.Status == "Enquiry" || ev.Status == "Confirmed")
            {
                Button btnCancelEvent = Ui.DangerButton("Cancel event", 32, y, 150);
                btnCancelEvent.Click += CancelEvent_Click;
                body.Controls.Add(btnCancelEvent);
            }
        }

        private void Present_Click(object sender, EventArgs e)
        {
            using (PresentationForm form = new PresentationForm(ev))
            {
                form.ShowDialog(this);
            }
        }

        // Builds the HTML/CSS booking confirmation and opens it in the browser
        private void Confirmation_Click(object sender, EventArgs e)
        {
            DocumentBuilder.OpenConfirmation(ev, this);
        }

        // One white box with a small grey heading, a big value and a grey line under it
        private void AddInfoCard(int column, int row, string heading, string value, string detail)
        {
            Panel card = Ui.Card(32 + column * 252, 200 + row * 104, 232, 90);
            body.Controls.Add(card);

            Label lblHeading = new Label();
            lblHeading.Text = heading;
            lblHeading.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblHeading.ForeColor = Theme.TextMuted;
            lblHeading.AutoSize = true;
            lblHeading.Location = new Point(14, 12);
            card.Controls.Add(lblHeading);

            Label lblValue = new Label();
            lblValue.Text = value;
            lblValue.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblValue.ForeColor = Theme.TextDark;
            lblValue.UseMnemonic = false; // show & as & (not as an underline)
            lblValue.AutoSize = false;
            lblValue.AutoEllipsis = true;
            lblValue.Size = new Size(206, 26);
            lblValue.Location = new Point(12, 32);
            card.Controls.Add(lblValue);

            Label lblDetail = new Label();
            lblDetail.Text = detail;
            lblDetail.Font = Theme.Small;
            lblDetail.ForeColor = Theme.TextMuted;
            lblDetail.UseMnemonic = false; // show & as & (not as an underline)
            lblDetail.AutoSize = false;
            lblDetail.AutoEllipsis = true;
            lblDetail.Size = new Size(206, 20);
            lblDetail.Location = new Point(14, 60);
            card.Controls.Add(lblDetail);
        }

        // "Today", "Tomorrow", "in 5 days", "3 days ago"
        private static string WhenText(DateTime date)
        {
            int days = (date.Date - DateTime.Today).Days;
            if (days == 0) { return "Today"; }
            if (days == 1) { return "Tomorrow"; }
            if (days > 1) { return "in " + days + " days"; }
            if (days == -1) { return "Yesterday"; }
            return -days + " days ago";
        }

        private string VendorNames()
        {
            string names = "";
            foreach (int id in ev.VendorIds)
            {
                VendorItem v = AppData.FindVendor(id);
                if (v == null) { continue; }
                if (names != "") { names += ", "; }
                names += v.CompanyName;
            }
            return names;
        }

        // Draws  (1)----(2)----(3)  Enquiry / Confirmed / Completed, or a red cancelled bar
        private void Stepper_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Panel panel = (Panel)sender;

            if (ev.Status == "Cancelled")
            {
                Rectangle bar = new Rectangle(0, 10, panel.Width - 1, 56);
                using (GraphicsPath path = Ui.RoundedRect(bar, 8))
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(254, 226, 226)))
                {
                    g.FillPath(brush, path);
                }
                TextRenderer.DrawText(g, EventActions.CancelledText(ev), Theme.BodyBold,
                    new Rectangle(18, 10, panel.Width - 36, 56), Color.FromArgb(185, 28, 28),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
                return;
            }

            string[] steps = { "Enquiry", "Confirmed", "Completed" };
            int current = Array.IndexOf(steps, ev.Status);
            int spacing = (panel.Width - 120) / (steps.Length - 1);

            for (int i = 0; i < steps.Length; i++)
            {
                int cx = 60 + i * spacing;
                int cy = 22;
                bool done = i <= current;
                Color colour = done ? Theme.Accent : Theme.Border;

                // Line to the next step
                if (i < steps.Length - 1)
                {
                    using (Pen pen = new Pen(i < current ? Theme.Accent : Theme.Border, 4))
                    {
                        g.DrawLine(pen, cx + 16, cy, cx + spacing - 16, cy);
                    }
                }

                // Circle with a tick or the step number
                using (SolidBrush brush = new SolidBrush(colour))
                {
                    g.FillEllipse(brush, cx - 15, cy - 15, 30, 30);
                }
                bool ticked = i < current || (i == current && ev.Status == "Completed");
                string mark = ticked ? "✓" : (i + 1).ToString();
                TextRenderer.DrawText(g, mark, Theme.BodyBold, new Rectangle(cx - 15, cy - 15, 30, 30),
                    done ? Color.White : Theme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                // Step name underneath
                TextRenderer.DrawText(g, steps[i], i == current ? Theme.BodyBold : Theme.Body,
                    new Rectangle(cx - 60, cy + 22, 120, 24), done ? Theme.TextDark : Theme.TextMuted,
                    TextFormatFlags.HorizontalCenter);
            }
        }

        // Buttons
        private bool busy;

        // Confirm or Complete through EventService (it re-checks the venue, date, capacity and clashes)
        private async void NextStatus_Click(object sender, EventArgs e)
        {
            if (busy) { return; }
            busy = true;
            Button button = (Button)sender;
            button.Enabled = false;
            UseWaitCursor = true;
            string error;
            try
            {
                error = ev.Status == "Enquiry" ? await EventActions.Confirm(ev) : await EventActions.Complete(ev);
                if (error == null) { await ReloadEvent(); }
            }
            finally
            {
                busy = false;
                UseWaitCursor = false;
                if (!button.IsDisposed) { button.Enabled = true; }
            }

            if (error != null)
            {
                MessageBox.Show(error, "Can't change the status", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Toast.Show(this, "Status changed to " + ev.Status);
        }

        // Reloads every record from the backend, then shows this event as it now stands
        private async Task ReloadEvent()
        {
            int id = ev.EventId;
            await AppData.ReloadAsync();
            EventItem fresh = AppData.FindEvent(id);
            if (fresh != null) { ev = fresh; }
            Changed = true;
            BuildContent();
        }

        // After a dialog that already reloaded the records (edit, cancel)
        private void ShowReloadedEvent()
        {
            EventItem fresh = AppData.FindEvent(ev.EventId);
            if (fresh != null) { ev = fresh; }
            Changed = true;
            BuildContent();
        }

        private void Rebook_Click(object sender, EventArgs e)
        {
            using (EventEditForm form = EventEditForm.Rebook(ev))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            Changed = true;
            Toast.Show(this, "New booking created");
        }

        private void Edit_Click(object sender, EventArgs e)
        {
            if (FormRules.IsFinal(ev.Status)) { return; }
            using (EventEditForm form = new EventEditForm(ev))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            ShowReloadedEvent();
            Toast.Show(this, "Event saved");
        }

        private void CancelEvent_Click(object sender, EventArgs e)
        {
            using (CancelEventForm form = new CancelEventForm(ev))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            ShowReloadedEvent();
            Toast.Show(this, "Event cancelled");
        }
    }

    // Small pop-up that asks why an event is being cancelled.
    // The backend also records who cancelled (the signed-in staff member) and when.
    internal class CancelEventForm : EditDialog
    {
        private readonly EventItem ev;
        private readonly TextBox txtReason;

        public CancelEventForm(EventItem ev)
            : base("Cancel event", "The event stays as a record and can be rebooked.", false)
        {
            this.ev = ev;
            txtReason = AddTextBox("Reason for cancelling");
            txtReason.MaxLength = FormRules.MaxCancellationReasonLength;
            AddNote("Saved with your name and today's date.");
            FinishLayout("Cancel event");
        }

        protected override Task<string> ValidateAndSaveAsync()
        {
            return EventActions.Cancel(ev, txtReason.Text);
        }
    }
}
