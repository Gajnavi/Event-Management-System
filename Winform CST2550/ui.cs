using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // Small helpers so every form builds labels, text boxes and buttons the same way.
    internal static class Ui
    {
        // Bold label that sits above a text box, e.g. "Username"
        public static Label FieldLabel(string text, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = Theme.BodyBold;
            lbl.ForeColor = Theme.TextDark;
            lbl.AutoSize = true;
            lbl.Location = new Point(x, y);
            return lbl;
        }

        // Puts a borderless TextBox inside a rounded frame with a grey border.
        // The border turns the accent colour while the box is being typed in.
        public static Panel InputBox(TextBox box, int x, int y, int width)
        {
            Panel frame = new Panel();
            frame.Location = new Point(x, y);
            frame.Size = new Size(width, 40);
            frame.BackColor = Theme.InputBack;
            frame.Padding = new Padding(11, 9, 10, 0);

            box.BorderStyle = BorderStyle.None;
            box.Font = new Font("Segoe UI", 11F);
            box.BackColor = Theme.InputBack;
            box.ForeColor = Theme.TextDark;
            box.Dock = DockStyle.Fill;
            frame.Controls.Add(box);

            frame.Paint += (sender, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color colour = box.Focused ? Theme.Accent : Theme.Border;
                using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, frame.Width - 1, frame.Height - 1), 8))
                using (Pen pen = new Pen(colour, box.Focused ? 2f : 1f))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            };
            box.Enter += (sender, e) => frame.Invalidate();
            box.Leave += (sender, e) => frame.Invalidate();

            // Clicking anywhere on the frame puts the cursor in the box
            frame.Click += (sender, e) => box.Focus();
            RoundCorners(frame, 8);
            return frame;
        }

        // Accent-coloured button, e.g. "Sign in", "Save"
        public static Button PrimaryButton(string text, int x, int y, int width)
        {
            Button btn = new CleanButton();
            btn.Text = text;
            btn.Font = Theme.Nav;
            btn.ForeColor = Color.White;
            btn.BackColor = Theme.Accent;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.BorderColor = Theme.Accent;   // no white edge even if Windows draws one
            btn.FlatAppearance.MouseOverBackColor = Theme.AccentDark;
            btn.Size = new Size(width, 46);
            btn.Location = new Point(x, y);
            btn.Cursor = Cursors.Hand;
            RoundCorners(btn, 9);
            return btn;
        }

        // Plain button with a grey border, e.g. "Cancel"
        public static Button SecondaryButton(string text, int x, int y, int width)
        {
            Button btn = new CleanButton();
            btn.Text = text;
            btn.Font = Theme.Nav;
            btn.ForeColor = Theme.TextDark;
            btn.BackColor = Theme.CardBack;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = Theme.Border;
            btn.FlatAppearance.BorderSize = 0;   // the square border is replaced by a rounded one below
            btn.FlatAppearance.MouseOverBackColor = Theme.PageBack;
            btn.Size = new Size(width, 46);
            btn.Location = new Point(x, y);
            btn.Cursor = Cursors.Hand;
            RoundCorners(btn, 9);

            // Rounded outline, in the colour set in FlatAppearance.BorderColor
            btn.Paint += (sender, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, btn.Width - 1, btn.Height - 1), 9))
                using (Pen pen = new Pen(btn.FlatAppearance.BorderColor, 1.5f))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            };
            return btn;
        }

        // Red text used for validation messages (room for two lines: some backend messages are long)
        public static Label ErrorLabel(int x, int y, int width)
        {
            Label lbl = new Label();
            lbl.Font = Theme.Body;
            lbl.ForeColor = Theme.NumberRed;
            lbl.AutoSize = false;
            lbl.Size = new Size(width, 40);
            lbl.Location = new Point(x, y);
            return lbl;
        }

        // Smaller button used in toolbars (Edit, Delete ...)
        public static Button SmallButton(string text, bool primary, int width)
        {
            Button btn = primary ? PrimaryButton(text, 0, 0, width) : SecondaryButton(text, 0, 0, width);
            btn.Font = Theme.BodyBold;
            btn.Height = 36;
            return btn;
        }

        // Red-outlined button for actions like "Cancel event"
        public static Button DangerButton(string text, int x, int y, int width)
        {
            Button btn = SecondaryButton(text, x, y, width);
            btn.ForeColor = Theme.NumberRed;
            btn.FlatAppearance.BorderColor = Color.FromArgb(252, 165, 165);
            btn.FlatAppearance.MouseOverBackColor = Theme.IsDark ? Color.FromArgb(60, 20, 30) : Color.FromArgb(254, 242, 242);
            return btn;
        }

        // Shows a toolbar button as usable or greyed out.
        // (A truly disabled WinForms button ignores our colours and turns light grey,
        // which looks wrong in dark mode, so the button stays enabled and only looks dimmed.
        // The click code checks that something is selected anyway.)
        public static void SetUsable(Button btn, bool usable)
        {
            btn.ForeColor = usable ? Theme.TextDark : Theme.Mix(Theme.TextMuted, Theme.CardBack, 0.55);
            btn.FlatAppearance.MouseOverBackColor = usable ? Theme.PageBack : Theme.CardBack;
            btn.Cursor = usable ? Cursors.Hand : Cursors.Default;
            btn.AccessibleDescription = usable ? null : "Select a row first";
        }

        // Rounded card with a soft shadow (the "card" look)
        public static RoundedPanel Card(int x, int y, int width, int height)
        {
            RoundedPanel card = new RoundedPanel();
            card.Location = new Point(x, y);
            card.Size = new Size(width, height);
            return card;
        }

        // Gives a control rounded corners (kept up to date when it is resized)
        public static void RoundCorners(Control control, int radius)
        {
            EventHandler apply = (sender, e) =>
            {
                if (control.Width <= 0 || control.Height <= 0) { return; }
                using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, control.Width, control.Height), radius))
                {
                    control.Region = new Region(path);
                }
            };
            control.SizeChanged += apply;
            apply(null, EventArgs.Empty);
        }

        // Page title + grey subtitle at the top of a page
        public static void AddPageHeader(Control parent, string title, string subtitle)
        {
            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = Theme.Title;
            lblTitle.ForeColor = Theme.TextDark;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(30, 24);
            parent.Controls.Add(lblTitle);

            Label lblSub = new Label();
            lblSub.Text = subtitle;
            lblSub.Font = Theme.Subtitle;
            lblSub.ForeColor = Theme.TextMuted;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(34, 66);
            parent.Controls.Add(lblSub);
        }

        // Tables
        // A DataGridView styled like the dashboard table.
        // Any column named "Status" is drawn as a coloured pill.
        public static DataGridView MakeGrid()
        {
            DataGridView grid = new DataGridView();
            grid.BackgroundColor = Theme.CardBack;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Theme.Border;
            grid.RowHeadersVisible = false;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 44;
            grid.RowTemplate.Height = 48;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;

            grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.PageBack;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.TextDark;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.PageBack;
            grid.ColumnHeadersDefaultCellStyle.Font = Theme.BodyBold;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 0, 0);

            grid.DefaultCellStyle.Font = Theme.Body;
            grid.DefaultCellStyle.ForeColor = Theme.TextDark;
            grid.DefaultCellStyle.BackColor = Theme.CardBack;
            grid.DefaultCellStyle.SelectionBackColor = Theme.AccentSoft;
            grid.DefaultCellStyle.SelectionForeColor = Theme.TextDark;
            grid.DefaultCellStyle.Padding = new Padding(10, 0, 0, 0);
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.False; // keep each row on one line

            grid.CellPainting += PaintStatusPill;

            // Row under the mouse lights up a little
            Color hover = Theme.IsDark ? Color.FromArgb(28, 39, 70) : Color.FromArgb(248, 250, 252);
            grid.CellMouseEnter += (sender, e) =>
            {
                if (e.RowIndex >= 0) { grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = hover; }
            };
            grid.CellMouseLeave += (sender, e) =>
            {
                if (e.RowIndex >= 0 && e.RowIndex < grid.Rows.Count) { grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = Theme.CardBack; }
            };
            grid.Cursor = Cursors.Hand;
            return grid;
        }

        // Adds a hidden "Id" column; every table keeps the record's ID there
        public static void AddIdColumn(DataGridView grid)
        {
            grid.Columns.Add("Id", "Id");
            grid.Columns["Id"].Visible = false;
        }

        // The ID stored in the selected row, or -1 if nothing is selected
        public static int SelectedId(DataGridView grid)
        {
            if (grid.SelectedRows.Count == 0) { return -1; }
            return Convert.ToInt32(grid.SelectedRows[0].Cells["Id"].Value);
        }

        public static void PaintStatusPill(object sender, DataGridViewCellPaintingEventArgs e)
        {
            DataGridView grid = (DataGridView)sender;
            if (e.RowIndex < 0 || e.ColumnIndex < 0) { return; }
            if (grid.Columns[e.ColumnIndex].Name != "Status") { return; }

            e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);

            string status = Convert.ToString(e.Value);
            Color back, fore;
            GetStatusColours(status, out back, out fore);

            Size textSize = TextRenderer.MeasureText(status, Theme.Body);
            Rectangle pill = new Rectangle(e.CellBounds.X + 10,
                e.CellBounds.Y + (e.CellBounds.Height - 28) / 2, textSize.Width + 28, 28);

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = RoundedRect(pill, 14))
            using (SolidBrush brush = new SolidBrush(back))
            {
                e.Graphics.FillPath(brush, path);
            }
            TextRenderer.DrawText(e.Graphics, status, Theme.Body, pill, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            e.Handled = true;
        }

        // Colours for each status word (events, venues, vendors, staff)
        public static void GetStatusColours(string status, out Color back, out Color fore)
        {
            switch (status)
            {
                case "Confirmed":
                case "Active":
                    back = Color.FromArgb(220, 245, 236); fore = Color.FromArgb(15, 118, 110); break;
                case "Enquiry":
                case "Temp password":
                    back = Color.FromArgb(254, 243, 199); fore = Color.FromArgb(180, 83, 9); break;
                case "Completed":
                    back = Color.FromArgb(219, 234, 254); fore = Color.FromArgb(29, 78, 216); break;
                case "Cancelled":
                    back = Color.FromArgb(254, 226, 226); fore = Color.FromArgb(185, 28, 28); break;
                default: // Inactive and anything else
                    back = Color.FromArgb(226, 232, 240); fore = Color.FromArgb(71, 85, 105); break;
            }
        }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // An item for a ComboBox: shows Text, remembers the record's Id
    internal class ComboItem
    {
        public int Id { get; private set; }
        public string Text { get; private set; }

        public ComboItem(int id, string text)
        {
            Id = id;
            Text = text;
        }

        public override string ToString()
        {
            return Text;
        }
    }

    // A button without the extra outline Windows adds to the default button
    // (the one Enter presses) and to the focused button. That outline showed up
    // as a white border on our coloured, rounded buttons.
    internal class CleanButton : Button
    {
        public CleanButton()
        {
            SetStyle(ControlStyles.Selectable, true);
        }

        // Never draw the dotted focus rectangle
        protected override bool ShowFocusCues
        {
            get { return false; }
        }

        // Never draw the thicker "default button" border
        public override void NotifyDefault(bool value)
        {
            base.NotifyDefault(false);
        }
    }
}
