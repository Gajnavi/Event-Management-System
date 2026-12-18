using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace Winform_CST2550
{
    // The company's own settings ("white-label"): name, colour and contact line,
    // plus each user's own choice of light or dark mode.
    // Saved in a small text file next to the .exe (one "key=value" per line),
    // so no database table is needed.
    internal static class AppSettings
    {
        public static string CompanyName = "EMS";
        public static Color AccentColour = Color.FromArgb(17, 128, 128);
        private static readonly Dictionary<string, bool> darkModeByUser = new Dictionary<string, bool>();
        public static string ContactLine = "";

        private static string FilePath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ems-settings.txt"); }
        }

        // First letter of the company name, used as the logo
        public static string Initial
        {
            get { return CompanyName.Length > 0 ? CompanyName.Substring(0, 1).ToUpper() : "E"; }
        }

        // Reads the file (if there is one) and applies the colours
        public static void Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    foreach (string line in File.ReadAllLines(FilePath))
                    {
                        int eq = line.IndexOf('=');
                        if (eq < 1) { continue; }
                        string key = line.Substring(0, eq).Trim();
                        string value = line.Substring(eq + 1).Trim();

                        if (key == "CompanyName" && value != "") { CompanyName = value; }
                        else if (key == "AccentColour") { AccentColour = ColorTranslator.FromHtml(value); }
                        else if (key.StartsWith("DarkMode.")) { darkModeByUser[key.Substring(9).ToLower()] = value == "true"; }
                        else if (key == "ContactLine") { ContactLine = value; }
                    }
                }
            }
            catch (Exception)
            {
                // A damaged settings file should never stop the app from starting:
                // just keep the default settings.
            }
            Theme.Apply(false, AccentColour); // the login screen is always light
        }

        // Light or dark for one user (light if they never chose)
        public static bool IsDarkFor(string username)
        {
            bool dark;
            return username != null && darkModeByUser.TryGetValue(username.ToLower(), out dark) && dark;
        }

        public static void SetDarkFor(string username, bool dark)
        {
            darkModeByUser[username.ToLower()] = dark;
        }

        // Applies the company colour with this user's light/dark choice
        public static void ApplyFor(string username)
        {
            Theme.Apply(username != null && IsDarkFor(username), AccentColour);
        }

        public static void Save()
        {
            List<string> lines = new List<string>
            {
                "CompanyName=" + CompanyName,
                "AccentColour=" + ColorTranslator.ToHtml(AccentColour),
                "ContactLine=" + ContactLine
            };
            foreach (KeyValuePair<string, bool> pair in darkModeByUser)
            {
                lines.Add("DarkMode." + pair.Key + "=" + (pair.Value ? "true" : "false"));
            }
            File.WriteAllLines(FilePath, lines);
        }
    }
}
