using System;
using System.Drawing;
using System.Windows.Forms;
using EventManagementSystem.Security;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    // First screen of the app. Everyone uses the same form: the role
    // (Administrator, Manager or Coordinator) comes from the account in the database.
    internal class LoginForm : Form
    {
        private const int BrandWidth = 380;

        private TextBox txtUsername;
        private TextBox txtPassword;
        private CheckBox chkShowPassword;
        private Label lblError;
        private Button btnSignIn;

        // Program.cs reads these after a successful login
        // (the details are also kept in Session for the rest of the app)
        public string LoggedInName { get; private set; }
        public string LoggedInRole { get; private set; }
        public string LoggedInUsername { get; private set; }

        public LoginForm()
        {
            Text = "Event Management System — Login";
            ClientSize = new Size(900, 600);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.PageBack;
            Font = Theme.Body;

            BuildBrandPanel();
            BuildLoginCard();
        }

        // 
        // STEP 1: the navy panel on the left
        // 
        private void BuildBrandPanel()
        {
            Panel brand = new Panel();
            brand.Dock = DockStyle.Left;
            brand.Width = BrandWidth;
            brand.BackColor = Theme.Sidebar;
            Controls.Add(brand);

            Panel logo = new Panel();
            logo.Size = new Size(48, 48);
            logo.Location = new Point(40, 44);
            logo.BackColor = Theme.Sidebar;
            logo.Paint += (sender, e) => Icons.DrawLogo(e.Graphics, new Rectangle(0, 0, 47, 47));
            brand.Controls.Add(logo);

            Label appName = new Label();
            appName.Text = AppSettings.CompanyName;
            appName.UseMnemonic = false;
            appName.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            appName.ForeColor = Color.White;
            appName.AutoSize = true;
            appName.Location = new Point(98, 40);
            brand.Controls.Add(appName);

            Label appSub = new Label();
            appSub.Text = "Event Management";
            appSub.Font = Theme.Small;
            appSub.ForeColor = Theme.SidebarText;
            appSub.AutoSize = true;
            appSub.Location = new Point(100, 70);
            brand.Controls.Add(appSub);

            Label tagline = new Label();
            tagline.Text = "Plan every event\nin one place.";
            tagline.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
            tagline.ForeColor = Color.White;
            tagline.AutoSize = true;
            tagline.Location = new Point(36, 200);
            brand.Controls.Add(tagline);

            Label blurb = new Label();
            blurb.Text = "Clients, venues, staff and bookings, all in one system your whole team can use.";
            blurb.Font = Theme.Subtitle;
            blurb.ForeColor = Theme.SidebarText;
            blurb.AutoSize = false;
            blurb.Size = new Size(300, 60);
            blurb.Location = new Point(40, 300);
            brand.Controls.Add(blurb);

            Label footer = new Label();
            footer.Text = "Event Management System";
            footer.Font = Theme.Small;
            footer.ForeColor = Theme.SidebarText;
            footer.AutoSize = true;
            footer.Location = new Point(40, 550);
            brand.Controls.Add(footer);
        }

        // 
        // STEP 2: the white sign-in card on the right
        // 
        private void BuildLoginCard()
        {
            int cardWidth = 400;
            int cardX = BrandWidth + (ClientSize.Width - BrandWidth - cardWidth) / 2;

            RoundedPanel card = Ui.Card(cardX, 70, cardWidth, 420);
            card.Radius = 18;
            Controls.Add(card);
            card.BringToFront();

            Label lblTitle = new Label();
            lblTitle.Text = "Sign in";
            lblTitle.Font = Theme.Title;
            lblTitle.ForeColor = Theme.TextDark;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(30, 26);
            card.Controls.Add(lblTitle);

            Label lblSub = new Label();
            lblSub.Text = "Enter your username and password.";
            lblSub.Font = Theme.Subtitle;
            lblSub.ForeColor = Theme.TextMuted;
            lblSub.AutoSize = true;
            lblSub.Location = new Point(33, 70);
            card.Controls.Add(lblSub);

            int fieldWidth = cardWidth - 64;

            card.Controls.Add(Ui.FieldLabel("Username", 32, 116));
            txtUsername = new TextBox();
            card.Controls.Add(Ui.InputBox(txtUsername, 32, 140, fieldWidth));

            card.Controls.Add(Ui.FieldLabel("Password", 32, 194));
            txtPassword = new TextBox();
            txtPassword.UseSystemPasswordChar = true; // shows dots
            txtPassword.MaxLength = FormRules.MaxPasswordLength;
            card.Controls.Add(Ui.InputBox(txtPassword, 32, 218, fieldWidth));

            chkShowPassword = new CheckBox();
            chkShowPassword.Text = "Show password";
            chkShowPassword.Font = Theme.Body;
            chkShowPassword.ForeColor = Theme.TextMuted;
            chkShowPassword.AutoSize = true;
            chkShowPassword.Location = new Point(32, 266);
            chkShowPassword.CheckedChanged += ShowPassword_Changed;
            card.Controls.Add(chkShowPassword);

            lblError = Ui.ErrorLabel(32, 296, fieldWidth);
            card.Controls.Add(lblError);

            btnSignIn = Ui.PrimaryButton("Sign in", 32, 342, fieldWidth);
            btnSignIn.Click += SignIn_Click;
            card.Controls.Add(btnSignIn);

            AcceptButton = btnSignIn; // pressing Enter clicks "Sign in"

            Label hint = new Label();
            hint.Text = "New staff: sign in with your temporary password.\nAfter 3 wrong passwords the account is locked for 15 minutes.";
            hint.Font = Theme.Small;
            hint.ForeColor = Theme.TextMuted;
            hint.TextAlign = ContentAlignment.MiddleCenter;
            hint.AutoSize = false;
            hint.Size = new Size(cardWidth + 40, 40);
            hint.Location = new Point(cardX - 20, 506);
            Controls.Add(hint);
            hint.BringToFront();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            txtUsername.Focus(); // cursor starts in the username box
        }

        // 
        // STEP 3: what happens when you click "Sign in"
        // 
        private void ShowPassword_Changed(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;
        }

        // async void: a WinForms event handler. The button is off while the backend checks.
        private async void SignIn_Click(object sender, EventArgs e)
        {
            lblError.Text = "";

            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text; // passwords are never trimmed

            // 1. Both boxes must be filled in
            if (username == "" || password == "")
            {
                lblError.Text = "Please enter your username and password.";
                return;
            }

            // 2. The backend checks everything: wrong password, unknown user, inactive or locked
            //    account (3 wrong passwords = 15 minutes). It gives one message for all of them.
            btnSignIn.Enabled = false;
            UseWaitCursor = true;
            ServiceResult<UserSession> result;
            try
            {
                result = await Backend.Auth.LoginAsync(username, password);
            }
            catch (Exception ex)
            {
                // e.g. no EMSConnection string in App.config, or SQL Server is not running
                System.Diagnostics.Trace.WriteLine(ex.ToString());
                lblError.Text = Backend.UnreachableMessage(ex);
                return;
            }
            finally
            {
                btnSignIn.Enabled = true;
                UseWaitCursor = false;
            }

            if (!result.GetIsSuccess())
            {
                lblError.Text = result.GetMessage();
                txtPassword.Clear();
                txtPassword.Focus();
                return;
            }

            UserSession session = result.GetValue();
            Session.Start(session);

            // 3. Temporary password: the person must choose a new one before going on
            if (session.GetMustChangePassword())
            {
                using (ChangePasswordForm changeForm = new ChangePasswordForm(password))
                {
                    if (changeForm.ShowDialog(this) != DialogResult.OK)
                    {
                        Session.End();
                        lblError.Text = "You must change your password before continuing.";
                        txtPassword.Clear();
                        return;
                    }
                }
            }

            // 4. Success
            LoggedInName = session.GetStaffName();
            LoggedInRole = session.GetRole();
            LoggedInUsername = session.GetLoginUsername();
            DialogResult = DialogResult.OK;
        }
    }
}
