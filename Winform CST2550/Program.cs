using System;
using System.Windows.Forms;

namespace Winform_CST2550
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Any error not handled on a screen is shown, never hidden (and the app keeps running)
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += ShowError;

            // Company name, colour and light/dark mode from the settings file
            AppSettings.Load();

            // Login -> Dashboard -> (Log out) -> Login again ...
            while (true)
            {
                string name;
                string role;
                string username;
                AppSettings.ApplyFor(null); // login screen: company colour, light mode

                using (LoginForm login = new LoginForm())
                {
                    // User closed the login window: quit the app
                    if (login.ShowDialog() != DialogResult.OK)
                    {
                        return;
                    }

                    name = login.LoggedInName;
                    role = login.LoggedInRole;
                    username = login.LoggedInUsername;
                }

                string startPage = "Dashboard";
                while (true)
                {
                    AppSettings.ApplyFor(username); // this user's light or dark choice
                    using (DashboardForm dashboard = new DashboardForm(name, username, role, startPage))
                    {
                        dashboard.ShowDialog();

                        // Settings were saved: reopen the window with the new look, same user
                        if (dashboard.RestartRequested)
                        {
                            startPage = "Settings";
                            continue;
                        }

                        // Closed with the X instead of "Log out": end the session and quit the app
                        if (!dashboard.LoggedOut)
                        {
                            Session.End();
                            return;
                        }
                    }
                    break; // logged out: back to the login form
                }
            }
        }

        private static void ShowError(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            // Details for the developer (Visual Studio's Output window); a plain message for the user
            System.Diagnostics.Trace.WriteLine(e.Exception.ToString());
            MessageBox.Show("Something went wrong. Please try again.", "Event Management System",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
