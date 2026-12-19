using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EventManagementSystem.Security;

namespace Winform_CST2550
{
    // The main window after login, for both roles.
    //   Left:  sidebar menu (pages depend on the role)
    //   Top:   search bar + notifications, on every page
    //   Right: the page that is open
    // Every role sees: Dashboard, Events, Clients, Venues, Vendors, Staff, Settings
    internal class DashboardForm : Form
    {
        private const int SidebarWidth = 240;

        private readonly string userName;   // display name, e.g. "Jane Morel"
        private readonly string username;   // login name, e.g. "jane"
        private readonly string role;       // Administrator, Manager or Coordinator
        private readonly bool isAdmin;      // only Administrators manage staff accounts and branding

        private Panel sidebar;
        private NavButton[] navButtons;
        private Panel topBar;
        private Panel contentHost;      // holds whichever page is showing
        private Control currentPage;
        private Panel lblBellCount;   // the round number on the bell (drawn smoothly in Paint)

        // Pages are created the first time they are opened
        private DashboardHome homePage;
        private EventsPage eventsPage;
        private ClientsPage clientsPage;
        private VenuesPage venuesPage;
        private VendorsPage vendorsPage;
        private StaffPage staffPage;
        private SettingsPage settingsPage;
        private BookingStudioPage studioPage;     // v0.8 Interactive Booking Studio + Intelligent Staff Allocation
        private AiAssistantPage assistantPage;    // v0.8 AI Arm

        // Program.cs checks these when the window closes
        public bool LoggedOut { get; private set; }
        public bool RestartRequested { get; private set; } // after Settings change the colours

        public DashboardForm(string userName, string username, string role, string startPage)
        {
            this.userName = userName;
            this.username = username;
            this.role = role;
            this.isAdmin = FormRules.IsAdministrator(role);

            Text = AppSettings.CompanyName + " · Event Management System";
            ClientSize = new Size(1320, 820);
            MinimumSize = new Size(1150, 720);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.PageBack;
            Font = Theme.Body;
            DoubleBuffered = true;
            KeyPreview = true;

            BuildSidebar();
            BuildRightSide();
            ShowPage(startPage);

            // After every reload: the open page, the bell and the Events badge show the new records
            AppData.DataChanged += DataReloaded;
            // The backend ended the session (30 minutes idle, password changed, account deactivated)
            Backend.SessionEnded += SessionEnded;

            // Signs out after the backend's idle limit even if the user does nothing.
            // Only reads the session's last-activity time, so it never calls the backend
            // and never keeps the session alive.
            idleTimer = new Timer();
            idleTimer.Interval = 30000;
            idleTimer.Tick += IdleTimer_Tick;
            idleTimer.Start();
        }

        private readonly Timer idleTimer;

        private void IdleTimer_Tick(object sender, EventArgs e)
        {
            UserSession current = Session.Current;
            if (current == null || endingSession) { return; }

            TimeSpan idle = Backend.Clock.GetUtcNow() - current.GetLastActivityUtc();
            if (current.GetIsEnded() || idle > AuthorisationService.IdleTimeout)
            {
                idleTimer.Stop();
                SessionEnded();
            }
        }

        // Loads every record from the backend once the window is on screen
        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UseWaitCursor = true;
            string error = await AppData.ReloadAsync();
            UseWaitCursor = false;
            if (error != null && !endingSession)
            {
                MessageBox.Show(error, "Could not load the data", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            idleTimer.Stop();
            idleTimer.Dispose();
            AppData.DataChanged -= DataReloaded;
            Backend.SessionEnded -= SessionEnded;
            base.OnFormClosed(e);
        }

        private void DataReloaded()
        {
            if (IsDisposed) { return; }
            RefreshCurrentPage();
        }

        private bool endingSession;

        // Back to the login screen: close any open pop-ups first, then this window
        private void SessionEnded()
        {
            if (endingSession || IsDisposed) { return; }
            endingSession = true;
            BeginInvoke(new MethodInvoker(CloseForExpiredSession));
        }

        private void CloseForExpiredSession()
        {
            List<Form> popups = new List<Form>();
            foreach (Form form in Application.OpenForms)
            {
                if (form != this && !(form is LoginForm)) { popups.Add(form); }
            }
            for (int i = 0; i < popups.Count; i++) { popups[i].Close(); }

            MessageBox.Show("Your session has ended. Please sign in again.", "Signed out",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            Session.End();
            LoggedOut = true; // Program.cs sends the user back to the login form
            Close();
        }

        // 
        // Sidebar
        // 
        private void BuildSidebar()
        {
            sidebar = new Panel();
            sidebar.Dock = DockStyle.Left;
            sidebar.Width = SidebarWidth;
            sidebar.BackColor = Theme.Sidebar;
            Controls.Add(sidebar);

            // App logo (calendar + sparkle) + company name, from Settings
            Panel logo = new Panel();
            logo.Size = new Size(46, 46);
            logo.Location = new Point(20, 22);
            logo.BackColor = Theme.Sidebar;
            logo.Paint += (sender, e) => Icons.DrawLogo(e.Graphics, new Rectangle(0, 0, 45, 45));
            sidebar.Controls.Add(logo);

            Label appName = new Label();
            appName.Text = AppSettings.CompanyName;
            appName.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            appName.ForeColor = Color.White;
            appName.AutoSize = false;
            appName.AutoEllipsis = true;
            appName.UseMnemonic = false;
            appName.Size = new Size(160, 28);
            appName.Location = new Point(74, 20);
            sidebar.Controls.Add(appName);

            Label appSub = new Label();
            appSub.Text = "Event Management";
            appSub.Font = Theme.Small;
            appSub.ForeColor = Theme.SidebarText;
            appSub.AutoSize = true;
            appSub.Location = new Point(76, 48);
            sidebar.Controls.Add(appSub);

            Label workspace = new Label();
            workspace.Text = "WORKSPACE";
            workspace.Font = Theme.SmallBold;
            workspace.ForeColor = Color.FromArgb(148, 163, 184);
            workspace.AutoSize = true;
            workspace.Location = new Point(24, 96);
            sidebar.Controls.Add(workspace);

            // Page name + icon name. Every role sees every page (the backend lets all roles
            // view the staff list); only Administrators can change staff accounts.
            string[,] pages = new string[,] { { "Dashboard", "dashboard" }, { "Events", "calendar" },
                                              { "Booking Studio", "star" }, { "AI Assistant", "chat" }, { "Clients", "clients" },
                                              { "Venues", "venues" }, { "Vendors", "vendors" },
                                              { "Staff", "staff" }, { "Settings", "settings" } };

            navButtons = new NavButton[pages.GetLength(0)];
            for (int i = 0; i < navButtons.Length; i++)
            {
                NavButton btn = new NavButton(pages[i, 0], pages[i, 1]);
                btn.Location = new Point(14, 122 + i * 48);
                btn.Click += (sender, e) => ShowPage(((NavButton)sender).PageName);
                sidebar.Controls.Add(btn);
                navButtons[i] = btn;
            }

            BuildUserBox();
        }

        // Avatar + name + role + "Log out" at the bottom of the sidebar
        private void BuildUserBox()
        {
            Panel userBox = new Panel();
            userBox.Dock = DockStyle.Bottom;
            userBox.Height = 78;
            userBox.BackColor = Theme.Sidebar;
            userBox.Paint += (sender, e) =>
            {
                using (Pen pen = new Pen(Theme.SidebarHover))
                {
                    e.Graphics.DrawLine(pen, 16, 0, userBox.Width - 16, 0);
                }
            };
            sidebar.Controls.Add(userBox);

            Panel avatar = new Panel();
            avatar.Size = new Size(40, 40);
            avatar.Location = new Point(20, 20);
            avatar.Paint += Avatar_Paint;
            userBox.Controls.Add(avatar);

            Label lblName = new Label();
            lblName.Text = userName;
            lblName.Font = Theme.BodyBold;
            lblName.ForeColor = Color.White;
            lblName.AutoSize = true;
            lblName.UseMnemonic = false;
            lblName.Location = new Point(70, 17);
            userBox.Controls.Add(lblName);

            LinkLabel lnkLogout = new LinkLabel();
            lnkLogout.Text = role + "  ·  Log out";
            lnkLogout.LinkArea = new LinkArea(lnkLogout.Text.Length - 7, 7);
            lnkLogout.Font = Theme.Small;
            lnkLogout.ForeColor = Theme.SidebarText;
            lnkLogout.LinkColor = Theme.SidebarText;
            lnkLogout.ActiveLinkColor = Color.White;
            lnkLogout.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkLogout.AutoSize = true;
            lnkLogout.Location = new Point(71, 41);
            lnkLogout.LinkClicked += Logout_Clicked;
            userBox.Controls.Add(lnkLogout);
        }

        private void Avatar_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Panel p = (Panel)sender;
            using (SolidBrush brush = new SolidBrush(Theme.SidebarHover))
            {
                e.Graphics.FillEllipse(brush, 0, 0, p.Width - 1, p.Height - 1);
            }
            string initial = userName.Length > 0 ? userName.Substring(0, 1).ToUpper() : "?";
            TextRenderer.DrawText(e.Graphics, initial, Theme.BodyBold, p.ClientRectangle,
                Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        // 
        // Top bar (search + bell) and the page area
        // 
        private void BuildRightSide()
        {
            Panel right = new Panel();
            right.Dock = DockStyle.Fill;
            right.BackColor = Theme.PageBack;
            Controls.Add(right);
            right.BringToFront(); // fills the space next to the sidebar

            topBar = new Panel();
            topBar.Dock = DockStyle.Top;
            topBar.Height = 70;
            topBar.BackColor = Theme.PageBack;
            topBar.Paint += (sender, e) =>
            {
                using (Pen pen = new Pen(Theme.Border))
                {
                    e.Graphics.DrawLine(pen, 32, topBar.Height - 1, topBar.Width - 32, topBar.Height - 1);
                }
            };

            SearchLauncher search = new SearchLauncher();
            search.Location = new Point(32, 14);
            search.Click += (sender, e) => OpenSearch();
            topBar.Controls.Add(search);

            // Bell: number of "needs attention" items; click to go to the dashboard
            Button bell = new CleanButton();
            bell.Size = new Size(44, 44);
            bell.FlatStyle = FlatStyle.Flat;
            bell.FlatAppearance.BorderSize = 0;   // rounded outline drawn below instead
            bell.FlatAppearance.MouseOverBackColor = Theme.CardBack;
            bell.BackColor = Theme.InputBack;
            bell.Cursor = Cursors.Hand;
            bell.AccessibleName = "Notifications";
            bell.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            bell.Paint += (sender, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = Ui.RoundedRect(new Rectangle(0, 0, bell.Width - 1, bell.Height - 1), 10))
                using (Pen pen = new Pen(Theme.Border, 1.5f))
                {
                    e.Graphics.DrawPath(pen, path);
                }
                Icons.Draw(e.Graphics, "bell", new Rectangle(12, 12, 20, 20), Theme.TextDark);
            };
            bell.Click += (sender, e) => { ShowPage("Dashboard"); homePage.FlashAttention(); };
            Ui.RoundCorners(bell, 10);
            topBar.Controls.Add(bell);

            // Smooth circle with the number in it (a clipped Label looks jagged)
            lblBellCount = new Panel();
            lblBellCount.Size = new Size(20, 20);
            lblBellCount.BackColor = Theme.PageBack;
            lblBellCount.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblBellCount.Paint += (sender, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color blue = Theme.IsDark ? Color.FromArgb(29, 78, 216) : Color.FromArgb(15, 27, 76);
                using (SolidBrush brush = new SolidBrush(blue))
                {
                    e.Graphics.FillEllipse(brush, 0, 0, lblBellCount.Width - 1, lblBellCount.Height - 1);
                }
                TextRenderer.DrawText(e.Graphics, lblBellCount.Text, Theme.SmallBold, lblBellCount.ClientRectangle, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            topBar.Controls.Add(lblBellCount);
            lblBellCount.BringToFront();

            topBar.Resize += (sender, e) =>
            {
                bell.Location = new Point(topBar.Width - 32 - bell.Width, 13);
                lblBellCount.Location = new Point(bell.Right - 14, 6);
            };

            contentHost = new Panel();
            contentHost.Dock = DockStyle.Fill;
            contentHost.BackColor = Theme.PageBack;
            right.Controls.Add(contentHost);
            right.Controls.Add(topBar);
        }

        // Ctrl+K opens the search from anywhere
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.K))
            {
                OpenSearch();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Opens the quick search, then whatever was picked
        private void OpenSearch()
        {
            SearchResult picked = QuickSearchForm.Open(this);
            if (picked == null) { return; }

            if (picked.Kind == "Event")
            {
                using (EventDetailsForm form = new EventDetailsForm(AppData.FindEvent(picked.Id)))
                {
                    form.ShowDialog(this);
                }
                RefreshCurrentPage();
            }
            else if (picked.Kind == "Client") { ShowPage("Clients"); }
            else if (picked.Kind == "Venue") { ShowPage("Venues"); }
            else if (picked.Kind == "Vendor") { ShowPage("Vendors"); }
        }

        // 
        // Switching pages
        // 
        public void ShowPage(string pageName)
        {
            // Pages this role can't see fall back to the dashboard
            bool allowed = false;
            foreach (NavButton btn in navButtons) { if (btn.PageName == pageName) { allowed = true; } }
            if (!allowed) { pageName = "Dashboard"; }

            foreach (NavButton btn in navButtons)
            {
                btn.Active = btn.PageName == pageName;
                btn.Invalidate();
            }

            Control page = GetPage(pageName);
            if (page != currentPage)
            {
                if (currentPage != null) { currentPage.Visible = false; }
                page.Visible = true;          // list pages reload themselves when shown
                currentPage = page;
            }
            RefreshCurrentPage();
        }

        private void RefreshCurrentPage()
        {
            if (currentPage == homePage && homePage != null) { homePage.RefreshData(); }
            else if (currentPage is ListPage) { ((ListPage)currentPage).RefreshList(); }
            else if (currentPage == studioPage && studioPage != null) { studioPage.RefreshData(); }
            UpdateBadges();
        }

        // Bell = number of events that need attention; "Events" badge = number of enquiries
        private void UpdateBadges()
        {
            int attention = AttentionCard.CountNeeded(AppData.EventsByDate());
            lblBellCount.Text = attention.ToString();
            lblBellCount.Invalidate();
            lblBellCount.Visible = attention > 0;

            int enquiries = AppData.CountByStatus("Enquiry");
            foreach (NavButton btn in navButtons)
            {
                if (btn.PageName == "Events")
                {
                    btn.Badge = enquiries > 0 ? enquiries.ToString() : null;
                    btn.Invalidate();
                }
            }
        }

        // Returns the page for a sidebar name, creating it the first time
        private Control GetPage(string pageName)
        {
            Size size = contentHost.ClientSize;
            Control page;

            switch (pageName)
            {
                case "Events":
                    if (eventsPage == null) { eventsPage = new EventsPage(isAdmin, size); }
                    page = eventsPage; break;
                case "Booking Studio":
                    if (studioPage == null) { studioPage = new BookingStudioPage(); }
                    page = studioPage; break;
                case "AI Assistant":
                    if (assistantPage == null) { assistantPage = new AiAssistantPage(); }
                    page = assistantPage; break;
                case "Clients":
                    if (clientsPage == null) { clientsPage = new ClientsPage(isAdmin, size); }
                    page = clientsPage; break;
                case "Venues":
                    if (venuesPage == null) { venuesPage = new VenuesPage(isAdmin, size); }
                    page = venuesPage; break;
                case "Vendors":
                    if (vendorsPage == null) { vendorsPage = new VendorsPage(isAdmin, size); }
                    page = vendorsPage; break;
                case "Staff":
                    if (staffPage == null) { staffPage = new StaffPage(isAdmin, size, Session.StaffId); }
                    page = staffPage; break;
                case "Settings":
                    if (settingsPage == null)
                    {
                        settingsPage = new SettingsPage(size, userName, username, isAdmin);
                        settingsPage.Saved += () => { RestartRequested = true; Close(); };
                    }
                    page = settingsPage; break;
                default:
                    if (homePage == null) { homePage = new DashboardHome(userName, ShowEventsFiltered); }
                    page = homePage; break;
            }

            if (page.Parent == null)
            {
                page.Visible = false;
                page.Dock = DockStyle.Fill;
                contentHost.Controls.Add(page);
            }
            return page;
        }

        // Opens the Events list with one status selected ("All", "Confirmed", ...)
        private void ShowEventsFiltered(string status)
        {
            ShowPage("Events");
            eventsPage.ShowStatus(status);
        }

        private void Logout_Clicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            if (endingSession) { return; }
            DialogResult answer = MessageBox.Show("Are you sure you want to log out?", "Log out",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            // The session may have ended while the question was open; that path already signed out
            if (answer == DialogResult.Yes && !endingSession && !IsDisposed)
            {
                endingSession = true;
                idleTimer.Stop();
                LoggedOut = true; // Program.cs sends the user back to the login form
                Session.End();
                Close();
            }
        }
    }
}
