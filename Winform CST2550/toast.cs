using System.Drawing;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // Small message that slides up in the bottom-right corner, e.g. "Event saved",
    // then disappears by itself. Use instead of a MessageBox for good news.
    internal static class Toast
    {
        public static void Show(Control anyControlOnTheForm, string message)
        {
            Form form = anyControlOnTheForm as Form;
            if (form == null) { form = anyControlOnTheForm.FindForm(); }
            if (form == null) { return; }

            Label toast = new Label();
            toast.Text = "✓   " + message;
            toast.Font = Theme.BodyBold;
            toast.ForeColor = Color.White;
            toast.BackColor = Theme.Sidebar;
            toast.TextAlign = ContentAlignment.MiddleLeft;
            toast.Padding = new Padding(16, 0, 16, 0);
            toast.UseMnemonic = false;
            toast.AutoSize = false;
            toast.Size = new Size(TextRenderer.MeasureText(toast.Text, Theme.BodyBold).Width + 48, 46);

            // Start just below the bottom edge, then slide up
            int targetY = form.ClientSize.Height - toast.Height - 24;
            toast.Location = new Point(form.ClientSize.Width - toast.Width - 24, form.ClientSize.Height);
            form.Controls.Add(toast);
            toast.BringToFront();

            Timer slide = new Timer();
            slide.Interval = 15;
            slide.Tick += (sender, e) =>
            {
                toast.Top = toast.Top - 8;
                if (toast.Top <= targetY)
                {
                    toast.Top = targetY;
                    slide.Stop();
                    slide.Dispose();
                }
            };
            slide.Start();

            // Remove it after 2.5 seconds
            Timer hide = new Timer();
            hide.Interval = 2500;
            hide.Tick += (sender, e) =>
            {
                hide.Stop();
                hide.Dispose();
                form.Controls.Remove(toast);
                toast.Dispose();
            };
            hide.Start();
        }
    }
}
