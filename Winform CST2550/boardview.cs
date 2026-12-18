using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // Pipeline board (shown on the Events page when "Board" is picked).
    // One column per status. Drag a card to another column, or use its button,
    // to change the event's status. Double-click a card to open the event.
    // Only the moves the backend allows work:
    //   Enquiry -> Confirmed or Cancelled, Confirmed -> Completed or Cancelled.
    // Completed and Cancelled are final; "Rebook" creates a NEW enquiry from a cancelled event.
    internal class BoardView : Panel
    {
        private static readonly string[] Statuses = { "Enquiry", "Confirmed", "Completed", "Cancelled" };

        private readonly BoardColumn[] columns = new BoardColumn[4];

        public event Action<int> OpenEvent;
        public event Action Changed;      // a status changed (the page refreshes)

        public BoardView()
        {
            BackColor = Theme.PageBack;
            for (int i = 0; i < 4; i++)
            {
                columns[i] = new BoardColumn(Statuses[i]);
                columns[i].CardDropped += MoveEvent;
                Controls.Add(columns[i]);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (columns[3] == null) { return; }
            int gap = 14;
            int w = (Width - gap * 3) / 4;
            for (int i = 0; i < 4; i++) { columns[i].Bounds = new Rectangle(i * (w + gap), 0, w, Height); }
        }

        // Rebuilds every card from the data
        public void RefreshView()
        {
            foreach (BoardColumn col in columns) { col.ClearCards(); }
            foreach (EventItem ev in AppData.EventsByDate())
            {
                int i = Array.IndexOf(Statuses, ev.Status);
                if (i < 0) { continue; }
                BoardCard card = new BoardCard(ev);
                card.Opened += id => { if (OpenEvent != null) OpenEvent(id); };
                card.MoveClicked += MoveEvent;
                card.RebookClicked += Rebook;
                columns[i].AddCard(card);
            }
            foreach (BoardColumn col in columns) { col.FinishCards(); }
        }

        // True while a status change is running, so a second click or drag is ignored
        private bool moving;

        // Changes an event's status (cancelling asks for a reason first)
        private async void MoveEvent(int eventId, string newStatus)
        {
            if (moving) { return; }
            EventItem ev = AppData.FindEvent(eventId);
            if (ev == null || ev.Status == newStatus) { return; }

            // A cancelled event is kept as it is (history); it can only be rebooked as a new event
            if (ev.Status == "Cancelled")
            {
                DialogResult answer = MessageBox.Show(
                    "Cancelled events stay cancelled so there is a record of them.\n\nRebook it as a new event instead?",
                    "Cancelled event", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer == DialogResult.Yes) { Rebook(eventId); }
                return;
            }

            if (!FormRules.CanTransition(ev.Status, newStatus))
            {
                string message = ev.Status == "Completed"
                    ? "Completed events are final and can't be moved."
                    : "Confirm the event first, then mark it as completed.";
                MessageBox.Show(message, "This status change is not allowed",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (newStatus == "Cancelled")
            {
                using (CancelEventForm form = new CancelEventForm(ev))
                {
                    if (form.ShowDialog(FindForm()) != DialogResult.OK) { return; }
                }
            }
            else
            {
                // EventService re-checks the venue, date, capacity and clashes
                moving = true;
                UseWaitCursor = true;
                string error;
                try
                {
                    error = newStatus == "Confirmed" ? await EventActions.Confirm(ev) : await EventActions.Complete(ev);
                    if (error == null) { await AppData.ReloadAsync(); }
                }
                finally
                {
                    moving = false;
                    UseWaitCursor = false;
                }
                if (error != null)
                {
                    MessageBox.Show(error, "Can't change the status", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            // The records were reloaded (by the cancel form or above): show the event as it now stands
            EventItem fresh = AppData.FindEvent(eventId);
            if (fresh != null) { ev = fresh; }

            RefreshView();
            Toast.Show(this, ev.EventName + " → " + ev.Status);
            if (Changed != null) { Changed(); }
        }

        // Opens the event form filled in from the cancelled event, to create a new booking
        private void Rebook(int eventId)
        {
            EventItem cancelled = AppData.FindEvent(eventId);
            if (cancelled == null) { return; }
            using (EventEditForm form = EventEditForm.Rebook(cancelled))
            {
                if (form.ShowDialog(FindForm()) != DialogResult.OK) { return; }
            }
            RefreshView();
            Toast.Show(this, "New booking created");
            if (Changed != null) { Changed(); }
        }
    }

    // One column: coloured header + a scrolling list of cards; accepts dropped cards
    internal class BoardColumn : RoundedPanel
    {
        private readonly string status;
        private readonly FlowLayoutPanel list;
        private bool dragOver;
        private int count;

        public event Action<int, string> CardDropped;

        public BoardColumn(string status)
        {
            this.status = status;
            Shadow = false;
            Fill = Theme.IsDark ? Color.FromArgb(17, 25, 48) : Color.FromArgb(233, 237, 243);
            AllowDrop = true;

            list = new FlowLayoutPanel();
            list.FlowDirection = FlowDirection.TopDown;
            list.WrapContents = false;
            list.AutoScroll = true;
            list.BackColor = Fill;
            list.AllowDrop = true;
            list.Location = new Point(8, 48);
            list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(list);

            // Dropping works on the column and on its list
            foreach (Control target in new Control[] { this, list })
            {
                target.DragEnter += Column_DragEnter;
                target.DragLeave += (sender, e) => { dragOver = false; Invalidate(); };
                target.DragDrop += Column_DragDrop;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (list == null) { return; }
            list.Size = new Size(Width - 12, Height - 60);
            foreach (Control c in list.Controls) { c.Width = list.ClientSize.Width - 8; }
        }

        public void ClearCards()
        {
            Control[] old = new Control[list.Controls.Count];
            list.Controls.CopyTo(old, 0);
            list.Controls.Clear();
            foreach (Control c in old) { c.Dispose(); }
            count = 0;
        }

        public void AddCard(BoardCard card)
        {
            card.Width = list.ClientSize.Width - 8;
            card.Margin = new Padding(0, 0, 0, 10);
            list.Controls.Add(card);
            count++;
        }

        public void FinishCards()
        {
            Invalidate();
        }

        private void Column_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(int)))
            {
                e.Effect = DragDropEffects.Move;
                dragOver = true;
                Invalidate();
            }
        }

        private void Column_DragDrop(object sender, DragEventArgs e)
        {
            dragOver = false;
            Invalidate();
            int eventId = (int)e.Data.GetData(typeof(int));
            if (CardDropped != null) { CardDropped(eventId, status); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color back, fore;
            Ui.GetStatusColours(status, out back, out fore);
            using (SolidBrush dot = new SolidBrush(fore)) g.FillEllipse(dot, 14, 19, 10, 10);
            TextRenderer.DrawText(g, status, Theme.BodyBold, new Point(30, 14), Theme.TextDark);

            string n = count.ToString();
            Rectangle pill = new Rectangle(Width - 18 - 28, 13, 28, 22);
            using (GraphicsPath path = Ui.RoundedRect(pill, 11))
            using (SolidBrush brush = new SolidBrush(back))
            {
                g.FillPath(brush, path);
            }
            TextRenderer.DrawText(g, n, Theme.SmallBold, pill, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            // Dashed outline while a card is dragged over this column
            if (dragOver)
            {
                using (GraphicsPath path = Ui.RoundedRect(new Rectangle(3, 3, Width - 7, Height - 7), 12))
                using (Pen pen = new Pen(fore, 2) { DashStyle = DashStyle.Dash })
                {
                    g.DrawPath(pen, path);
                }
            }
        }
    }

    // One event on the board
    internal class BoardCard : RoundedPanel
    {
        private readonly EventItem ev;
        private readonly Button btnMove;
        private Point dragStart;
        private bool mouseDown;

        public event Action<int> Opened;
        public event Action<int, string> MoveClicked;
        public event Action<int> RebookClicked;

        private static readonly Font StrikeFont = new Font("Segoe UI", 10F, FontStyle.Bold | FontStyle.Strikeout);

        public BoardCard(EventItem ev)
        {
            this.ev = ev;
            Radius = 10;
            Height = 132;
            Cursor = FormRules.IsFinal(ev.Status) ? Cursors.Hand : Cursors.SizeAll;

            // One button per column:
            //   Enquiry "Confirm →", Confirmed "Complete →", Completed "View", Cancelled "Rebook"
            string text = ev.Status == "Enquiry" ? "Confirm →" : ev.Status == "Confirmed" ? "Complete →"
                        : ev.Status == "Completed" ? "View" : "Rebook";
            string next = ev.Status == "Enquiry" ? "Confirmed" : ev.Status == "Confirmed" ? "Completed" : null;
            btnMove = Ui.SmallButton(text, false, 96);
            btnMove.Height = 28;
            btnMove.Font = Theme.SmallBold;
            btnMove.ForeColor = Theme.Accent;
            btnMove.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnMove.Click += (sender, e) =>
            {
                if (ev.Status == "Completed") { if (Opened != null) Opened(ev.EventId); }
                else if (next == null) { if (RebookClicked != null) RebookClicked(ev.EventId); }
                else if (MoveClicked != null) { MoveClicked(ev.EventId, next); }
            };
            Controls.Add(btnMove);

            DoubleClick += (sender, e) => { if (Opened != null) Opened(ev.EventId); };
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (btnMove != null) { btnMove.Location = new Point(Width - 12 - btnMove.Width, Height - 40); }
        }

        // Start a drag after the mouse moves a few pixels with the button held
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            mouseDown = e.Button == MouseButtons.Left;
            dragStart = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!mouseDown) { return; }
            if (Math.Abs(e.X - dragStart.X) + Math.Abs(e.Y - dragStart.Y) < 6) { return; }
            if (FormRules.IsFinal(ev.Status)) { mouseDown = false; return; } // completed / cancelled cards don't move
            mouseDown = false;
            DoDragDrop(ev.EventId, DragDropEffects.Move);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            mouseDown = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color back, fore;
            Ui.GetStatusColours(ev.Status, out back, out fore);
            using (SolidBrush strip = new SolidBrush(fore)) g.FillRectangle(strip, 12, 1, Width - 24, 3);

            TextRenderer.DrawText(g, ev.EventName, ev.Status == "Cancelled" ? StrikeFont : Theme.BodyBold,
                new Rectangle(12, 12, Width - 24, 22), Theme.TextDark, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, ev.BookingRef, Theme.Small, new Point(12, 34), Theme.TextMuted);

            // Little grey chips: date, venue, guests
            string[] chips = { ev.EventDate.ToString("dd MMM"), AppData.VenueName(ev.VenueId), ev.GuestCount + " guests" };
            int x = 12;
            foreach (string chip in chips)
            {
                Size s = TextRenderer.MeasureText(chip, Theme.Small);
                if (x + s.Width + 12 > Width - 12) { break; }
                Rectangle r = new Rectangle(x, 56, s.Width + 12, 22);
                using (GraphicsPath path = Ui.RoundedRect(r, 6))
                using (SolidBrush brush = new SolidBrush(Theme.PageBack))
                {
                    g.FillPath(brush, path);
                }
                TextRenderer.DrawText(g, chip, Theme.Small, r, Theme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                x += r.Width + 6;
            }

            // Staff initials + client name
            StaffItem staff = AppData.FindStaff(ev.StaffId);
            string initials = "?";
            if (staff != null)
            {
                string[] parts = staff.StaffName.Split(' ');
                initials = parts[0].Substring(0, 1) + (parts.Length > 1 ? parts[parts.Length - 1].Substring(0, 1) : "");
            }
            Rectangle avatar = new Rectangle(12, Height - 40, 26, 26);
            using (SolidBrush brush = new SolidBrush(Theme.Sidebar)) g.FillEllipse(brush, avatar);
            TextRenderer.DrawText(g, initials.ToUpper(), Theme.SmallBold, avatar, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            int nameWidth = btnMove.Left - 46;
            TextRenderer.DrawText(g, AppData.ClientName(ev.ClientId), Theme.Small,
                new Rectangle(44, Height - 40, nameWidth, 26), Theme.TextMuted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
