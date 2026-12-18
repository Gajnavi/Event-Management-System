using System;
using System.Drawing;
using System.Windows.Forms;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    // Pops up after a new staff member signs in with their temporary password.
    internal class ChangePasswordForm : Form
    {
        private readonly string temporaryPassword;

        private TextBox txtNew;
        private TextBox txtConfirm;
        private Label lblError;

        // Opened by the login form, which already has the temporary password (the backend
        // needs the current password to make the change)
        public ChangePasswordForm(string temporaryPassword)
        {
            this.temporaryPassword = temporaryPassword;

            Text = "Set a new password";
            ClientSize = new Size(460, 450);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.CardBack;
            Font = Theme.Body;

            BuildForm();
        }

        private void BuildForm()
        {
            int fieldWidth = ClientSize.Width - 64;

            // Teal strip across the top to match the app
            Panel strip = new Panel();
            strip.BackColor = Theme.Accent;
            strip.Dock = DockStyle.Top;
            strip.Height = 6;
            Controls.Add(strip);

            Label lblTitle = new Label();
            lblTitle.Text = "Set a new password";
            lblTitle.Font = Theme.Title;
            lblTitle.ForeColor = Theme.TextDark;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(30, 28);
            Controls.Add(lblTitle);

            Label lblSub = new Label();
            lblSub.Text = "You signed in with a temporary password. Choose a new one to continue.";
            lblSub.Font = Theme.Subtitle;
            lblSub.ForeColor = Theme.TextMuted;
            lblSub.AutoSize = false;
            lblSub.Size = new Size(fieldWidth, 44);
            lblSub.Location = new Point(33, 72);
            Controls.Add(lblSub);

            Controls.Add(Ui.FieldLabel("New password", 32, 130));
            txtNew = new TextBox();
            txtNew.UseSystemPasswordChar = true;
            txtNew.MaxLength = FormRules.MaxPasswordLength;
            Controls.Add(Ui.InputBox(txtNew, 32, 154, fieldWidth));

            Controls.Add(Ui.FieldLabel("Confirm new password", 32, 208));
            txtConfirm = new TextBox();
            txtConfirm.UseSystemPasswordChar = true;
            Controls.Add(Ui.InputBox(txtConfirm, 32, 232, fieldWidth));

            Label lblRules = new Label();
            lblRules.Text = FormRules.PasswordHint;
            lblRules.Font = Theme.Small;
            lblRules.ForeColor = Theme.TextMuted;
            lblRules.AutoSize = false;
            lblRules.Size = new Size(fieldWidth, 34);
            lblRules.Location = new Point(32, 280);
            Controls.Add(lblRules);

            lblError = Ui.ErrorLabel(32, 314, fieldWidth);
            Controls.Add(lblError);

            int buttonWidth = (fieldWidth - 12) / 2;

            Button btnCancel = Ui.SecondaryButton("Cancel", 32, 370, buttonWidth);
            btnCancel.DialogResult = DialogResult.Cancel; // closes the form
            Controls.Add(btnCancel);

            Button btnSave = Ui.PrimaryButton("Save", 32 + buttonWidth + 12, 370, buttonWidth);
            btnSave.Click += Save_Click;
            Controls.Add(btnSave);

            AcceptButton = btnSave;   // Enter = Save
            CancelButton = btnCancel; // Esc = Cancel
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            txtNew.Focus();
        }

        private bool saving;

        private async void Save_Click(object sender, EventArgs e)
        {
            if (saving) { return; }
            string newPassword = txtNew.Text;
            lblError.Text = "";

            if (newPassword != txtConfirm.Text)
            {
                lblError.Text = "The two passwords don't match.";
                return;
            }

            // The backend checks the password rules, that it differs from the current one,
            // and that the current one is right; its message is shown
            saving = true;
            UseWaitCursor = true;
            ServiceResult<bool> result;
            try
            {
                result = await Backend.Auth.ChangeOwnPasswordAsync(Session.Current, temporaryPassword, newPassword);
            }
            finally
            {
                saving = false;
                UseWaitCursor = false;
            }

            string problem = Backend.Problem(result);
            if (problem != null)
            {
                lblError.Text = problem;
                return;
            }

            DialogResult = DialogResult.OK; // closes the form
        }
    }
}
