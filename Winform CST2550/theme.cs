using System.Drawing;

namespace Winform_CST2550
{
    // All colours and fonts in one place, so every screen looks the same.
    // The colours are not fixed: Apply() switches between light and dark mode
    // and sets the company's accent colour (see Settings page / AppSettings).
    internal static class Theme
    {
        // Colours (changed by Apply)
        public static Color Sidebar;      // dark navy menu
        public static Color SidebarHover;
        public static Color SidebarText;
        public static Color Accent;       // company colour (teal by default)
        public static Color AccentDark;   // accent when hovered
        public static Color AccentSoft;   // very light accent, e.g. selected row
        public static Color PageBack;     // page background
        public static Color CardBack;     // cards, tables, dialogs
        public static Color InputBack;    // text boxes
        public static Color Border;
        public static Color TextDark;     // main text
        public static Color TextMuted;    // secondary text
        public static Color Hero;         // the dark "next event" card
        public static bool IsDark;

        // Colours for the numbers on the stat cards
        public static Color NumberDark;
        public static Color NumberGreen;
        public static Color NumberOrange;
        public static Color NumberBlue;
        public static Color NumberRed;

        // Fonts
        public static readonly Font Title    = new Font("Segoe UI", 20F, FontStyle.Bold);
        public static readonly Font Subtitle = new Font("Segoe UI", 10.5F);
        public static readonly Font Heading  = new Font("Segoe UI", 13F, FontStyle.Bold);
        public static readonly Font Body     = new Font("Segoe UI", 10F);
        public static readonly Font BodyBold = new Font("Segoe UI", 10F, FontStyle.Bold);
        public static readonly Font Small    = new Font("Segoe UI", 8.5F);
        public static readonly Font SmallBold = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        public static readonly Font Number   = new Font("Segoe UI", 24F, FontStyle.Bold);
        public static readonly Font Nav      = new Font("Segoe UI", 11F, FontStyle.Bold);

        static Theme()
        {
            Apply(false, Color.FromArgb(17, 128, 128));
        }

        // Sets every colour for light or dark mode, with the given accent colour
        public static void Apply(bool dark, Color accent)
        {
            IsDark = dark;
            Accent = accent;
            AccentDark = Shade(accent, 0.85);
            AccentSoft = dark ? Mix(accent, Color.FromArgb(20, 29, 54), 0.25) : Mix(accent, Color.White, 0.10);

            if (dark)
            {
                Sidebar = Color.FromArgb(6, 11, 26);
                SidebarHover = Color.FromArgb(24, 33, 60);
                SidebarText = Color.FromArgb(203, 213, 225);
                PageBack = Color.FromArgb(11, 18, 38);
                CardBack = Color.FromArgb(20, 29, 54);
                InputBack = Color.FromArgb(28, 39, 70);
                Border = Color.FromArgb(40, 52, 84);
                TextDark = Color.FromArgb(226, 232, 240);
                TextMuted = Color.FromArgb(148, 163, 184);
                Hero = Color.FromArgb(28, 39, 70);
                NumberDark = Color.FromArgb(226, 232, 240);
                NumberGreen = Color.FromArgb(94, 234, 212);
                NumberOrange = Color.FromArgb(251, 191, 36);
                NumberBlue = Color.FromArgb(147, 197, 253);
                NumberRed = Color.FromArgb(252, 165, 165);
            }
            else
            {
                Sidebar = Color.FromArgb(15, 27, 76);
                SidebarHover = Color.FromArgb(30, 45, 105);
                SidebarText = Color.FromArgb(203, 213, 225);
                PageBack = Color.FromArgb(243, 245, 248);
                CardBack = Color.White;
                InputBack = Color.White;
                Border = Color.FromArgb(226, 232, 240);
                TextDark = Color.FromArgb(30, 41, 59);
                TextMuted = Color.FromArgb(100, 116, 139);
                Hero = Color.FromArgb(15, 27, 76);
                NumberDark = Color.FromArgb(30, 41, 59);
                NumberGreen = Color.FromArgb(15, 118, 110);
                NumberOrange = Color.FromArgb(217, 119, 6);
                NumberBlue = Color.FromArgb(29, 78, 216);
                NumberRed = Color.FromArgb(185, 28, 28);
            }
        }

        // Darker version of a colour (amount 0.85 = 15% darker)
        public static Color Shade(Color c, double amount)
        {
            return Color.FromArgb((int)(c.R * amount), (int)(c.G * amount), (int)(c.B * amount));
        }

        // Blend: amount of colour a, the rest colour b
        public static Color Mix(Color a, Color b, double amount)
        {
            return Color.FromArgb(
                (int)(a.R * amount + b.R * (1 - amount)),
                (int)(a.G * amount + b.G * (1 - amount)),
                (int)(a.B * amount + b.B * (1 - amount)));
        }
    }
}
