using System;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // A TextBox that shows grey hint text ("Search events...") while it is empty.
    // (.NET Framework's TextBox has no placeholder, so we make our own.)
    internal class SearchBox : TextBox
    {
        private readonly string hint;
        private bool showingHint;

        public SearchBox(string hint)
        {
            this.hint = hint;
            Font = Theme.Body;
            BackColor = Theme.InputBack;
            ShowHint();
        }

        // What the user typed, in lower case ("" while the hint is showing)
        public string Term
        {
            get { return showingHint ? "" : Text.Trim().ToLower(); }
        }

        protected override void OnEnter(EventArgs e)
        {
            if (showingHint)
            {
                showingHint = false;
                Text = "";
                ForeColor = Theme.TextDark;
            }
            base.OnEnter(e);
        }

        protected override void OnLeave(EventArgs e)
        {
            base.OnLeave(e);
            if (Text.Trim() == "") { ShowHint(); }
        }

        private void ShowHint()
        {
            showingHint = true;
            Text = hint;
            ForeColor = Theme.TextMuted;
        }
    }
}
