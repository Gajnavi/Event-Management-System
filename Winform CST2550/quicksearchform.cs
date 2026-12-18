using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // One line in the quick-search results
    internal class SearchResult
    {
        public string Kind;   // "Event", "Client", "Venue" or "Vendor"
        public int Id;
        public string Title;
        public string Sub;
        public string Tag;    // status for events, kind for the rest
    }

    // Pop-up search over everything (opened from the top bar or with Ctrl+K).
    // Type to filter; arrow keys to move; Enter to open; Esc to close.
    internal class QuickSearchForm : Form
    {
        private readonly TextBox txtQuery;
        private readonly ListBox lstResults;
        private readonly Label lblEmpty;
        private static readonly Font TitleFont = new Font("Segoe UI", 11F, FontStyle.Bold);

        public SearchResult Chosen { get; private set; }

        // Shows the search over a dimmed copy of the window. Returns the chosen result or null.
        public static SearchResult Open(Form owner)
        {
            using (Form shade = new Form())
            {
                shade.FormBorderStyle = FormBorderStyle.None;
                shade.BackColor = Color.FromArgb(15, 27, 76);
                shade.Opacity = 0.45;
                shade.ShowInTaskbar = false;
                shade.StartPosition = FormStartPosition.Manual;
                shade.Bounds = owner.Bounds;
                shade.Show(owner);

                using (QuickSearchForm search = new QuickSearchForm())
                {
                    search.StartPosition = FormStartPosition.Manual;
                    search.Location = new Point(owner.Left + (owner.Width - search.Width) / 2, owner.Top + 90);
                    search.ShowDialog(shade);
                    return search.Chosen;
                }
            }
        }

        public QuickSearchForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            Size = new Size(680, 500);
            BackColor = Theme.CardBack;
            ShowInTaskbar = false;
            KeyPreview = true;
            Ui.RoundCorners(this, 16);

            // Search row
            Panel inputRow = new Panel();
            inputRow.Dock = DockStyle.Top;
            inputRow.Height = 64;
            inputRow.BackColor = Theme.CardBack;
            inputRow.Paint += (sender, e) =>
            {
                Icons.Draw(e.Graphics, "search", new Rectangle(22, 20, 24, 24), Theme.Accent);
                using (Pen pen = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(pen, 0, inputRow.Height - 1, inputRow.Width, inputRow.Height - 1);
                }
            };
            Controls.Add(inputRow);

            txtQuery = new TextBox();
            txtQuery.BorderStyle = BorderStyle.None;
            txtQuery.Font = new Font("Segoe UI", 15F);
            txtQuery.BackColor = Theme.CardBack;
            txtQuery.ForeColor = Theme.TextDark;
            txtQuery.Location = new Point(58, 18);
            txtQuery.Width = 520;
            txtQuery.TextChanged += (sender, e) => RunSearch();
            inputRow.Controls.Add(txtQuery);

            Label lblEsc = new Label();
            lblEsc.Text = "Esc";
            lblEsc.Font = Theme.SmallBold;
            lblEsc.ForeColor = Theme.TextMuted;
            lblEsc.BackColor = Theme.PageBack;
            lblEsc.TextAlign = ContentAlignment.MiddleCenter;
            lblEsc.Size = new Size(40, 24);
            lblEsc.Location = new Point(Width - 40 - 22, 20);
            inputRow.Controls.Add(lblEsc);

            // Footer
            Label footer = new Label();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 40;
            footer.Text = "   ↑ ↓  move      Enter  open      Esc  close            Tip: type a booking ref like EMS-2026-0004";
            footer.Font = Theme.Small;
            footer.ForeColor = Theme.TextMuted;
            footer.BackColor = Theme.PageBack;
            footer.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(footer);

            // Results (each line drawn by hand)
            lstResults = new ListBox();
            lstResults.Dock = DockStyle.Fill;
            lstResults.BorderStyle = BorderStyle.None;
            lstResults.BackColor = Theme.CardBack;
            lstResults.DrawMode = DrawMode.OwnerDrawFixed;
            lstResults.ItemHeight = 60;
            lstResults.IntegralHeight = false;
            lstResults.DrawItem += Results_DrawItem;
            lstResults.DoubleClick += (sender, e) => ChooseSelected();
            Controls.Add(lstResults);
            lstResults.BringToFront();

            lblEmpty = new Label();
            lblEmpty.Text = "No matches. Try a client name, a venue or a booking ref.";
            lblEmpty.Font = Theme.Subtitle;
            lblEmpty.ForeColor = Theme.TextMuted;
            lblEmpty.BackColor = Theme.CardBack;
            lblEmpty.AutoSize = true;
            lblEmpty.Location = new Point(28, 100);
            lblEmpty.Visible = false;
            Controls.Add(lblEmpty);
            lblEmpty.BringToFront();

            RunSearch();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            txtQuery.Focus();
        }

        // Clicking somewhere else closes the search
        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (Visible && DialogResult == DialogResult.None) { Close(); }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            if (keyData == Keys.Enter) { ChooseSelected(); return true; }
            if (keyData == Keys.Down && lstResults.Items.Count > 0)
            {
                lstResults.SelectedIndex = Math.Min(lstResults.Items.Count - 1, lstResults.SelectedIndex + 1);
                return true;
            }
            if (keyData == Keys.Up && lstResults.Items.Count > 0)
            {
                lstResults.SelectedIndex = Math.Max(0, lstResults.SelectedIndex - 1);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void ChooseSelected()
        {
            Chosen = lstResults.SelectedItem as SearchResult;
            if (Chosen == null) { return; }
            DialogResult = DialogResult.OK;
        }

        // The search itself
        private void RunSearch()
        {
            string q = txtQuery.Text.Trim().ToLower();
            List<SearchResult> results = new List<SearchResult>();

            // TODO: backend - a booking ref / event ID goes straight to the event service,
            // which finds it in the custom hash table in O(1). The other matches
            // come from the services' lists.
            foreach (EventItem ev in AppData.EventsByDate())
            {
                string text = (ev.EventName + " " + ev.BookingRef + " " + AppData.ClientName(ev.ClientId) + " " +
                               AppData.VenueName(ev.VenueId)).ToLower();
                bool upcoming = ev.EventDate.Date >= DateTime.Today && ev.Status != "Cancelled";
                if ((q == "" && upcoming) || (q != "" && text.Contains(q)))
                {
                    results.Add(new SearchResult
                    {
                        Kind = "Event", Id = ev.EventId, Title = ev.EventName, Tag = ev.Status,
                        Sub = ev.BookingRef + "  ·  " + AppData.VenueName(ev.VenueId) + "  ·  " + ev.EventDate.ToString("dd MMM yyyy")
                    });
                }
            }

            if (q != "")
            {
                foreach (ClientItem c in AppData.Clients)
                    if ((c.FullName + " " + c.Email + " " + c.Phone).ToLower().Contains(q))
                    {
                        results.Add(new SearchResult { Kind = "Client", Id = c.ClientId, Title = c.FullName, Tag = "Client",
                            Sub = c.ClientType + "  ·  " + AppData.CountEventsForClient(c.ClientId) + " event(s)  ·  " + c.Phone });
                    }

                foreach (VenueItem v in AppData.Venues)
                    if ((v.Name + " " + v.Location).ToLower().Contains(q))
                    {
                        results.Add(new SearchResult { Kind = "Venue", Id = v.VenueId, Title = v.Name, Tag = "Venue",
                            Sub = v.Location + "  ·  holds " + v.Capacity });
                    }

                foreach (VendorItem v in AppData.Vendors)
                    if ((v.CompanyName + " " + v.ServiceType).ToLower().Contains(q))
                    {
                        results.Add(new SearchResult { Kind = "Vendor", Id = v.VendorId, Title = v.CompanyName, Tag = "Vendor",
                            Sub = v.ServiceType + "  ·  " + v.ContactName });
                    }
            }

            lstResults.BeginUpdate();
            lstResults.Items.Clear();
            for (int i = 0; i < results.Count && i < 30; i++) { lstResults.Items.Add(results[i]); }
            lstResults.EndUpdate();
            if (lstResults.Items.Count > 0) { lstResults.SelectedIndex = 0; }
            lblEmpty.Visible = lstResults.Items.Count == 0;
        }

        // Draws one result: icon tile, title, grey line and a pill on the right
        private void Results_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) { return; }
            SearchResult r = (SearchResult)lstResults.Items[e.Index];
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool selected = (e.State & DrawItemState.Selected) != 0;

            using (SolidBrush back = new SolidBrush(Theme.CardBack)) g.FillRectangle(back, e.Bounds);
            if (selected)
            {
                Rectangle hi = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 3, e.Bounds.Width - 20, e.Bounds.Height - 6);
                using (GraphicsPath path = Ui.RoundedRect(hi, 10))
                using (SolidBrush brush = new SolidBrush(Theme.AccentSoft))
                {
                    g.FillPath(brush, path);
                }
            }

            string icon = r.Kind == "Event" ? "calendar" : r.Kind == "Client" ? "clients" : r.Kind == "Venue" ? "venues" : "vendors";
            Color iconColour = r.Kind == "Event" ? Theme.Accent : Theme.TextMuted;
            Rectangle tile = new Rectangle(e.Bounds.X + 22, e.Bounds.Y + 11, 38, 38);
            using (GraphicsPath path = Ui.RoundedRect(tile, 10))
            using (SolidBrush brush = new SolidBrush(Theme.Mix(iconColour, Theme.CardBack, 0.14)))
            {
                g.FillPath(brush, path);
            }
            Icons.Draw(g, icon, new Rectangle(tile.X + 9, tile.Y + 9, 20, 20), iconColour);

            TextRenderer.DrawText(g, r.Title, TitleFont,
                new Point(e.Bounds.X + 74, e.Bounds.Y + 9), Theme.TextDark, TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, r.Sub, Theme.Body, new Point(e.Bounds.X + 74, e.Bounds.Y + 32), Theme.TextMuted,
                TextFormatFlags.NoPrefix);

            Color pillBack, pillFore;
            Ui.GetStatusColours(r.Tag, out pillBack, out pillFore);
            Size size = TextRenderer.MeasureText(r.Tag, Theme.SmallBold);
            Rectangle pill = new Rectangle(e.Bounds.Right - 30 - size.Width - 20, e.Bounds.Y + 18, size.Width + 20, 24);
            using (GraphicsPath path = Ui.RoundedRect(pill, 12))
            using (SolidBrush brush = new SolidBrush(pillBack))
            {
                g.FillPath(brush, path);
            }
            TextRenderer.DrawText(g, r.Tag, Theme.SmallBold, pill, pillFore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    // The search "bar" in the top bar of every page. Clicking it opens QuickSearchForm.
    internal class SearchLauncher : Control
    {
        private bool hovering;

        public SearchLauncher()
        {
            Size = new Size(400, 44);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleName = "Search";
            AccessibleRole = AccessibleRole.PushButton;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { hovering = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovering = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.PageBack);

            Rectangle box = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Ui.RoundedRect(box, 11))
            using (SolidBrush brush = new SolidBrush(Theme.InputBack))
            using (Pen pen = new Pen(hovering || Focused ? Theme.Accent : Theme.Border))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            Icons.Draw(g, "search", new Rectangle(14, (Height - 20) / 2, 20, 20), Theme.TextMuted);
            TextRenderer.DrawText(g, "Search events, clients, venues…", Theme.Body, new Rectangle(44, 0, Width - 120, Height),
                Theme.TextMuted, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);

            // "Ctrl K" key hint on the right
            Rectangle chip = new Rectangle(Width - 66, (Height - 24) / 2, 54, 24);
            using (GraphicsPath path = Ui.RoundedRect(chip, 6))
            using (SolidBrush brush = new SolidBrush(Theme.PageBack))
            using (Pen pen = new Pen(Theme.Border))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }
            TextRenderer.DrawText(g, "Ctrl K", Theme.SmallBold, chip, Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
