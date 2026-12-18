using System;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // Shared layout for every Add/Edit pop-up (event, client, venue, vendor, staff).
    // Fields are stacked from top to bottom; a "wide" dialog has two columns.
    // Each dialog only builds its fields and writes ValidateAndSave().
    internal abstract class EditDialog : Form
    {
        private const int TopOfFields = 112;
        private const int RowGap = 74;

        protected readonly int FieldWidth;
        private int fieldX = 32;
        private int nextY = TopOfFields;
        private int lowestY = TopOfFields;

        private Label lblError;

        protected EditDialog(string title, string subtitle, bool wide)
        {
            FieldWidth = wide ? 352 : 396;

            Text = title;
            ClientSize = new Size(wide ? 800 : 460, 300);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.CardBack;
            Font = Theme.Body;

            Panel strip = new Panel();
            strip.BackColor = Theme.Accent;
            strip.Dock = DockStyle.Top;
            strip.Height = 6;
            Controls.Add(strip);

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.Font = Theme.Title;
            lblTitle.ForeColor = Theme.TextDark;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(30, 26);
            Controls.Add(lblTitle);

            Label lblSub = new Label();
            lblSub.Text = subtitle;
            lblSub.Font = Theme.Subtitle;
            lblSub.ForeColor = Theme.TextMuted;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(33, 70);
            Controls.Add(lblSub);
        }

        // The dialog checks the fields and saves through the backend. Return an error message
        // to show (the backend's own message when it refuses), or null when saved (the dialog closes).
        protected abstract Task<string> ValidateAndSaveAsync();

        // After a successful save the records are reloaded from the backend (lists, bell, badges).
        // A dialog that changes no records (change password) turns this off.
        protected virtual bool ReloadAfterSave
        {
            get { return true; }
        }

        private Button btnSave;
        private Button btnCancel;
        private bool saving;

        // Field builders
        protected TextBox AddTextBox(string label)
        {
            Controls.Add(Ui.FieldLabel(label, fieldX, nextY));
            TextBox box = new TextBox();
            Controls.Add(Ui.InputBox(box, fieldX, nextY + 24, FieldWidth));
            MoveDown(RowGap + 4);
            return box;
        }

        protected ComboBox AddComboBox(string label, object[] items)
        {
            Controls.Add(Ui.FieldLabel(label, fieldX, nextY));
            ComboBox combo = new ComboBox();
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.Flat;
            combo.Font = new Font("Segoe UI", 11F);
            combo.Location = new Point(fieldX, nextY + 24);
            combo.Width = FieldWidth;
            combo.BackColor = Theme.InputBack;
            combo.ForeColor = Theme.TextDark;
            combo.Items.AddRange(items);
            Controls.Add(combo);
            MoveDown(RowGap);
            return combo;
        }

        protected DateTimePicker AddDatePicker(string label)
        {
            Controls.Add(Ui.FieldLabel(label, fieldX, nextY));
            DateTimePicker picker = new DateTimePicker();
            picker.Format = DateTimePickerFormat.Custom;
            picker.CustomFormat = "dddd, dd MMMM yyyy";
            picker.Font = new Font("Segoe UI", 11F);
            picker.Location = new Point(fieldX, nextY + 24);
            picker.Width = FieldWidth;
            Controls.Add(picker);
            MoveDown(RowGap);
            return picker;
        }

        protected NumericUpDown AddNumber(string label, int min, int max)
        {
            Controls.Add(Ui.FieldLabel(label, fieldX, nextY));
            NumericUpDown number = new NumericUpDown();
            number.Minimum = min;
            number.Maximum = max;
            number.Font = new Font("Segoe UI", 11F);
            number.Location = new Point(fieldX, nextY + 24);
            number.Width = FieldWidth;
            number.BackColor = Theme.InputBack;
            number.ForeColor = Theme.TextDark;
            Controls.Add(number);
            MoveDown(RowGap);
            return number;
        }

        protected CheckBox AddCheckBox(string text)
        {
            CheckBox check = new CheckBox();
            check.Text = text;
            check.Font = Theme.Body;
            check.ForeColor = Theme.TextDark;
            check.AutoSize = true;
            check.Location = new Point(fieldX, nextY);
            Controls.Add(check);
            MoveDown(40);
            return check;
        }

        protected CheckedListBox AddCheckedList(string label, int height)
        {
            Controls.Add(Ui.FieldLabel(label, fieldX, nextY));
            CheckedListBox list = new CheckedListBox();
            list.CheckOnClick = true;
            list.BorderStyle = BorderStyle.FixedSingle;
            list.Font = Theme.Body;
            list.BackColor = Theme.InputBack;
            list.ForeColor = Theme.TextDark;
            list.Location = new Point(fieldX, nextY + 24);
            list.Size = new Size(FieldWidth, height);
            Controls.Add(list);
            MoveDown(24 + height + 22);
            return list;
        }

        // Small grey (or coloured) helper text under a field
        protected Label AddNote(string text)
        {
            Label note = new Label();
            note.Text = text;
            note.Font = Theme.Small;
            note.ForeColor = Theme.TextMuted;
            note.AutoSize = false;
            note.Size = new Size(FieldWidth, 20);
            note.Location = new Point(fieldX, nextY - 8);
            Controls.Add(note);
            MoveDown(18);
            return note;
        }

        // Wide dialogs: start filling the right-hand column
        protected void StartSecondColumn()
        {
            fieldX = 416;
            nextY = TopOfFields;
        }

        // Call once at the end of the constructor: adds error text + buttons and sizes the window
        protected void FinishLayout(string saveText)
        {
            int y = Math.Max(nextY, lowestY);

            lblError = Ui.ErrorLabel(32, y, ClientSize.Width - 64);
            Controls.Add(lblError);

            int buttonWidth = 150;
            btnSave = Ui.PrimaryButton(saveText, ClientSize.Width - 32 - buttonWidth, y + 46, buttonWidth);
            btnSave.Click += SaveClicked;
            Controls.Add(btnSave);

            btnCancel = Ui.SecondaryButton("Cancel", ClientSize.Width - 32 - buttonWidth * 2 - 12, y + 46, buttonWidth);
            btnCancel.DialogResult = DialogResult.Cancel;
            Controls.Add(btnCancel);

            AcceptButton = btnSave;
            CancelButton = btnCancel;
            ClientSize = new Size(ClientSize.Width, y + 46 + 46 + 28);
        }

        // async void: a WinForms event handler. The buttons are switched off while the backend
        // works, so a second click can't send the same request twice.
        private async void SaveClicked(object sender, EventArgs e)
        {
            if (saving) { return; }
            saving = true;
            lblError.Text = "";
            btnSave.Enabled = false;
            btnCancel.Enabled = false;
            UseWaitCursor = true;
            try
            {
                string error = await ValidateAndSaveAsync();
                if (error != null)
                {
                    lblError.Text = error;
                    return;
                }
                if (ReloadAfterSave)
                {
                    await AppData.ReloadAsync(); // lists, bell and badges show the saved record
                }
                DialogResult = DialogResult.OK;
            }
            finally
            {
                saving = false;
                UseWaitCursor = false;
                if (!IsDisposed)
                {
                    btnSave.Enabled = true;
                    btnCancel.Enabled = true;
                }
            }
        }

        private void MoveDown(int amount)
        {
            nextY += amount;
            if (nextY > lowestY) { lowestY = nextY; }
        }

        // Validation helpers
        protected static bool IsBlank(TextBox box)
        {
            return box.Text.Trim() == "";
        }

        // Simple check: something@something.something
        protected static bool LooksLikeEmail(string email)
        {
            int at = email.IndexOf('@');
            if (at < 1) { return false; }
            int dot = email.LastIndexOf('.');
            return dot > at + 1 && dot < email.Length - 1 && email.IndexOf(' ') == -1;
        }

        // Digits, spaces, + and - only, 7 to 15 digits
        protected static bool LooksLikePhone(string phone)
        {
            int digits = 0;
            foreach (char c in phone)
            {
                if (char.IsDigit(c)) { digits++; }
                else if (c != ' ' && c != '+' && c != '-') { return false; }
            }
            return digits >= 7 && digits <= 15;
        }

        // Selects the ComboItem with this Id
        protected static void SelectById(ComboBox combo, int id)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                ComboItem item = combo.Items[i] as ComboItem;
                if (item != null && item.Id == id)
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
        }

        // Id of the selected ComboItem, or -1
        protected static int SelectedComboId(ComboBox combo)
        {
            ComboItem item = combo.SelectedItem as ComboItem;
            return item == null ? -1 : item.Id;
        }
    }
}
