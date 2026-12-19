using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Windows.Forms;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    // Settings page, for everyone:
    //   - My account: who is signed in, and "Change password"
    //   - Appearance: light or dark, just for this user
    //   - Company branding (Admin only): company name, accent colour, contact line
    // The preview on the right shows the choices straight away; saving applies them.
    internal class SettingsPage : Panel
    {
        private readonly string displayName, username;
        private readonly bool isAdmin;

        private TextBox txtName, txtContact;
        private Button[] swatches;
        private Button btnLight, btnDark;
        private Panel preview;

        // What is picked on screen (only applied when saved)
        private Color accent;
        private bool dark;

        private static readonly Color[] Choices =
        {
            Color.FromArgb(17, 128, 128),  // teal
            Color.FromArgb(124, 58, 237),  // purple
            Color.FromArgb(194, 65, 12),   // burnt orange
            Color.FromArgb(29, 78, 216),   // blue
            Color.FromArgb(190, 24, 93)    // rose
        };
        private static readonly string[] ChoiceNames = { "Teal", "Purple", "Burnt orange", "Blue", "Rose" };

        public event Action Saved;   // the main window reopens itself with the new look

        public SettingsPage(Size size, string displayName, string username, bool isAdmin)
        {
            this.displayName = displayName;
            this.username = username;
            this.isAdmin = isAdmin;
            Size = size;
            BackColor = Theme.PageBack;
            accent = AppSettings.AccentColour;
            dark = AppSettings.IsDarkFor(username);

            Ui.AddPageHeader(this, "Settings", isAdmin
                ? "Your account, how the app looks for you, and the company's branding."
                : "Your account and how the app looks for you.");

            BuildAccountCard();
            BuildAppearanceCard();
            BuildRightSide(size);
        }

        private static Label CardHeading(string text)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = Theme.Heading;
            lbl.ForeColor = Theme.TextDark;
            lbl.AutoSize = true;
            lbl.Location = new Point(20, 18);
            return lbl;
        }

        private static Label SmallText(string text, int x, int y, int width)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = Theme.Small;
            lbl.ForeColor = Theme.TextMuted;
            lbl.AutoSize = false;
            lbl.UseMnemonic = false;
            lbl.Size = new Size(width, 34);
            lbl.Location = new Point(x, y);
            return lbl;
        }

        // My account
        private void BuildAccountCard()
        {
            RoundedPanel card = Ui.Card(32, 106, 380, 220);
            Controls.Add(card);
            card.Controls.Add(CardHeading("My account"));

            string[,] rows = { { "Name", displayName }, { "Username", username }, { "Role", Session.Role ?? (isAdmin ? "Administrator" : "Coordinator") } };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                Label key = new Label();
                key.Text = rows[i, 0];
                key.Font = Theme.Body;
                key.ForeColor = Theme.TextMuted;
                key.AutoSize = true;
                key.Location = new Point(22, 58 + i * 28);
                card.Controls.Add(key);

                Label value = new Label();
                value.Text = rows[i, 1];
                value.Font = Theme.BodyBold;
                value.ForeColor = Theme.TextDark;
                value.AutoSize = true;
                value.UseMnemonic = false;
                value.Location = new Point(120, 58 + i * 28);
                card.Controls.Add(value);
            }

            Button btnPassword = Ui.SmallButton("Change password", false, 170);
            btnPassword.Location = new Point(22, 156);
            btnPassword.Click += (sender, e) =>
            {
                using (ChangeMyPasswordForm form = new ChangeMyPasswordForm())
                {
                    if (form.ShowDialog(FindForm()) == DialogResult.OK) { Toast.Show(this, "Password changed"); }
                }
            };
            card.Controls.Add(btnPassword);
        }

        // Appearance (per user)
        private void BuildAppearanceCard()
        {
            RoundedPanel card = Ui.Card(32, 342, 380, 190);
            Controls.Add(card);
            card.Controls.Add(CardHeading("Appearance"));
            card.Controls.Add(SmallText("Only changes how the app looks for you.", 22, 48, 340));

            btnLight = Ui.SmallButton("Light", false, 100);
            btnLight.Location = new Point(22, 82);
            btnLight.Click += (sender, e) => { dark = false; StyleModeButtons(); preview.Invalidate(); };
            card.Controls.Add(btnLight);

            btnDark = Ui.SmallButton("Dark", false, 100);
            btnDark.Location = new Point(130, 82);
            btnDark.Click += (sender, e) => { dark = true; StyleModeButtons(); preview.Invalidate(); };
            card.Controls.Add(btnDark);
            StyleModeButtons();

            Button btnSave = Ui.SmallButton("Save appearance", true, 170);
            btnSave.Location = new Point(22, 132);
            btnSave.Click += SaveAppearance_Click;
            card.Controls.Add(btnSave);
        }

        // Company branding (Admin) + preview
        private void BuildRightSide(Size size)
        {
            int x = 432;
            int width = Math.Max(420, size.Width - x - 32);
            RoundedPanel card = Ui.Card(x, 106, width, isAdmin ? 330 : 110);
            card.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(card);
            card.Controls.Add(CardHeading("Company branding"));

            // Not used by staff, but the preview reads it
            txtName = new TextBox();
            txtName.Text = AppSettings.CompanyName;

            if (!isAdmin)
            {
                card.Controls.Add(SmallText("The company name, colour and contact details are set by an administrator.", 22, 52, width - 44));
            }
            else
            {
                int fieldW = Math.Min(380, width - 44);
                card.Controls.Add(Ui.FieldLabel("Company name", 22, 56));
                txtName.TextChanged += (sender, e) => preview.Invalidate();
                card.Controls.Add(Ui.InputBox(txtName, 22, 80, fieldW));

                card.Controls.Add(Ui.FieldLabel("Accent colour", 22, 132));
                swatches = new Button[Choices.Length];
                for (int i = 0; i < Choices.Length; i++)
                {
                    Button sw = new CleanButton();
                    sw.Size = new Size(40, 40);
                    sw.Location = new Point(22 + i * 52, 156);
                    sw.FlatStyle = FlatStyle.Flat;
                    sw.FlatAppearance.BorderSize = 0;
                    sw.BackColor = card.BackColor;
                    sw.Tag = i;
                    sw.Cursor = Cursors.Hand;
                    sw.AccessibleName = ChoiceNames[i];
                    sw.Paint += Swatch_Paint;
                    sw.Click += (sender, e) =>
                    {
                        accent = Choices[(int)((Button)sender).Tag];
                        foreach (Button b in swatches) { b.Invalidate(); }
                        preview.Invalidate();
                    };
                    card.Controls.Add(sw);
                    swatches[i] = sw;
                }

                card.Controls.Add(Ui.FieldLabel("Contact line on client documents", 22, 208));
                txtContact = new TextBox();
                txtContact.Text = AppSettings.ContactLine;
                card.Controls.Add(Ui.InputBox(txtContact, 22, 232, fieldW));

                Button btnSave = Ui.SmallButton("Save branding", true, 170);
                btnSave.Location = new Point(22, 284);
                btnSave.Click += SaveBranding_Click;
                card.Controls.Add(btnSave);
            }

            int previewTop = card.Bottom + 20;
            Label lblPreview = new Label();
            lblPreview.Text = "LIVE PREVIEW";
            lblPreview.Font = Theme.SmallBold;
            lblPreview.ForeColor = Theme.TextMuted;
            lblPreview.AutoSize = true;
            lblPreview.Location = new Point(x, previewTop);
            Controls.Add(lblPreview);

            preview = new Panel();
            preview.Location = new Point(x, previewTop + 24);
            preview.Size = new Size(width, Math.Max(220, size.Height - previewTop - 24 - 32));
            preview.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            preview.Paint += Preview_Paint;
            Ui.RoundCorners(preview, 16);
            Controls.Add(preview);
        }

        private void StyleModeButtons()
        {
            foreach (Button b in new[] { btnLight, btnDark })
            {
                bool on = (b == btnDark) == dark;
                b.BackColor = on ? Theme.Accent : Theme.CardBack;
                b.ForeColor = on ? Color.White : Theme.TextMuted;
                b.FlatAppearance.BorderColor = on ? Theme.Accent : Theme.Border;
            }
        }

        private void Swatch_Paint(object sender, PaintEventArgs e)
        {
            Button sw = (Button)sender;
            Color c = Choices[(int)sw.Tag];
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(sw.BackColor);
            if (c.ToArgb() == accent.ToArgb())
            {
                using (Pen ring = new Pen(c, 2)) g.DrawEllipse(ring, 1, 1, sw.Width - 3, sw.Height - 3);
            }
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, 6, 6, sw.Width - 13, sw.Height - 13);
        }

        private void Preview_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color page = dark ? Color.FromArgb(11, 18, 38) : Color.FromArgb(243, 245, 248);
            Color side = dark ? Color.FromArgb(6, 11, 26) : Color.FromArgb(15, 27, 76);
            Color card = dark ? Color.FromArgb(20, 29, 54) : Color.White;
            Color border = dark ? Color.FromArgb(40, 52, 84) : Color.FromArgb(226, 232, 240);
            Color text = dark ? Color.FromArgb(226, 232, 240) : Color.FromArgb(30, 41, 59);
            Color muted = dark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139);
            string name = txtName.Text.Trim() == "" ? "Your company" : txtName.Text.Trim();

            g.Clear(page);
            using (SolidBrush b = new SolidBrush(side)) g.FillRectangle(b, 0, 0, 150, preview.Height);

            // Sidebar: logo + menu
            Rectangle logo = new Rectangle(14, 16, 30, 30);
            using (GraphicsPath p = Ui.RoundedRect(logo, 8))
            using (SolidBrush b = new SolidBrush(accent)) g.FillPath(b, p);
            TextRenderer.DrawText(g, name.Substring(0, 1).ToUpper(), Theme.BodyBold, logo, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, name, Theme.SmallBold, new Rectangle(50, 16, 96, 32), Color.White,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            string[] items = { "Dashboard", "Events", "Clients", "Venues" };
            for (int i = 0; i < items.Length; i++)
            {
                Rectangle r = new Rectangle(10, 64 + i * 32, 130, 28);
                if (i == 0)
                {
                    using (GraphicsPath p = Ui.RoundedRect(r, 7))
                    using (SolidBrush b = new SolidBrush(accent)) g.FillPath(b, p);
                }
                TextRenderer.DrawText(g, items[i], Theme.SmallBold, new Rectangle(r.X + 10, r.Y, r.Width, r.Height),
                    i == 0 ? Color.White : Color.FromArgb(203, 213, 225), TextFormatFlags.VerticalCenter);
            }

            // Content: greeting, button, 3 cards, a table
            int x0 = 168, w = preview.Width - x0 - 18;
            TextRenderer.DrawText(g, "Good afternoon", Theme.Heading, new Point(x0, 18), text);
            Rectangle btn = new Rectangle(preview.Width - 18 - 110, 16, 110, 30);
            using (GraphicsPath p = Ui.RoundedRect(btn, 8))
            using (SolidBrush b = new SolidBrush(accent)) g.FillPath(b, p);
            TextRenderer.DrawText(g, "+ Create Event", Theme.SmallBold, btn, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            string[] labels = { "Total events", "Confirmed", "Enquiries" };
            Color[] colours = { text, dark ? Color.FromArgb(94, 234, 212) : Color.FromArgb(15, 118, 110), dark ? Color.FromArgb(251, 191, 36) : Color.FromArgb(217, 119, 6) };
            int cw = (w - 20) / 3;
            for (int i = 0; i < 3; i++)
            {
                Rectangle r = new Rectangle(x0 + i * (cw + 10), 62, cw, 70);
                using (GraphicsPath p = Ui.RoundedRect(r, 10))
                using (SolidBrush b = new SolidBrush(card))
                using (Pen pen = new Pen(border))
                {
                    g.FillPath(b, p);
                    g.DrawPath(pen, p);
                }
                TextRenderer.DrawText(g, labels[i], Theme.Small, new Point(r.X + 12, r.Y + 10), muted);
                int value = i == 0 ? AppData.Events.Count : AppData.CountByStatus(i == 1 ? "Confirmed" : "Enquiry");
                TextRenderer.DrawText(g, value.ToString(), Theme.Heading,
                    new Point(r.X + 10, r.Y + 32), colours[i]);
            }

            Rectangle table = new Rectangle(x0, 146, w, preview.Height - 146 - 18);
            using (GraphicsPath p = Ui.RoundedRect(table, 10))
            using (SolidBrush b = new SolidBrush(card))
            using (Pen pen = new Pen(border))
            {
                g.FillPath(b, p);
                g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, "Upcoming events", Theme.BodyBold, new Point(table.X + 14, table.Y + 12), text);
            int row = 0;
            foreach (EventItem ev in AppData.EventsByDate())
            {
                if (ev.EventDate.Date < DateTime.Today || ev.Status == "Cancelled" || ev.Status == "Completed") { continue; }
                int ry = table.Y + 44 + row * 34;
                if (ry > table.Bottom - 34) { break; }
                using (Pen pen = new Pen(border)) g.DrawLine(pen, table.X + 12, ry, table.Right - 12, ry);
                TextRenderer.DrawText(g, ev.EventName, Theme.Small, new Point(table.X + 14, ry + 9), text, TextFormatFlags.NoPrefix);
                Color pb, pf;
                Ui.GetStatusColours(ev.Status, out pb, out pf);
                Size ps = TextRenderer.MeasureText(ev.Status, Theme.SmallBold);
                Rectangle pill = new Rectangle(table.Right - 14 - ps.Width - 16, ry + 7, ps.Width + 16, 20);
                using (GraphicsPath p = Ui.RoundedRect(pill, 10))
                using (SolidBrush b = new SolidBrush(pb)) g.FillPath(b, p);
                TextRenderer.DrawText(g, ev.Status, Theme.SmallBold, pill, pf, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                row++;
            }
        }

        private void SaveAppearance_Click(object sender, EventArgs e)
        {
            AppSettings.SetDarkFor(username, dark);
            if (!SaveFile()) { return; }
            if (Saved != null) { Saved(); }
        }

        private void SaveBranding_Click(object sender, EventArgs e)
        {
            string name = txtName.Text.Trim();
            if (name == "")
            {
                MessageBox.Show("Please enter the company name.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (name.Length > 40)
            {
                MessageBox.Show("Company name can't be longer than 40 characters.", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            AppSettings.CompanyName = name;
            AppSettings.AccentColour = accent;
            AppSettings.ContactLine = txtContact.Text.Trim();
            if (!SaveFile()) { return; }
            if (Saved != null) { Saved(); }
        }

        private bool SaveFile()
        {
            try
            {
                AppSettings.Save();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Settings could not be saved:\n" + ex.Message, "Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }
    }

    // "Change password" from Settings: asks for the current password first
    internal class ChangeMyPasswordForm : EditDialog
    {
        private readonly TextBox txtCurrent, txtNew, txtConfirm;

        public ChangeMyPasswordForm()
            : base("Change password", "Upper and lower case letters, a digit and a symbol.", false)
        {
            txtCurrent = AddTextBox("Current password");
            txtNew = AddTextBox("New password");
            txtConfirm = AddTextBox("Confirm new password");
            txtCurrent.UseSystemPasswordChar = true;
            txtNew.UseSystemPasswordChar = true;
            txtConfirm.UseSystemPasswordChar = true;
            txtNew.MaxLength = FormRules.MaxPasswordLength;
            AddNote("8 to 128 characters.");
            FinishLayout("Change password");
        }

        // Changes no records, so nothing needs reloading afterwards
        protected override bool ReloadAfterSave
        {
            get { return false; }
        }

        protected override async Task<string> ValidateAndSaveAsync()
        {
            string newPassword = txtNew.Text;
            if (newPassword != txtConfirm.Text) { return "The two new passwords don't match."; }

            // AuthenticationService checks the current password, the password rules and that
            // the new one is different; its message is shown
            ServiceResult<bool> result = await Backend.Auth.ChangeOwnPasswordAsync(Session.Current, txtCurrent.Text, newPassword);
            return Backend.Problem(result);
        }
    }
}
