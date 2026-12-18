using System.Drawing;
using System.Drawing.Drawing2D;

namespace Winform_CST2550
{
    // Simple line icons drawn with code (no image files needed).
    // Each icon is designed on a 24 x 24 grid and scaled to the box you give it.
    internal static class Icons
    {
        public static void Draw(Graphics g, string name, Rectangle box, Color colour)
        {
            GraphicsState saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(box.X, box.Y);
            g.ScaleTransform(box.Width / 24f, box.Height / 24f);

            using (Pen p = new Pen(colour, 2f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                switch (name)
                {
                    case "dashboard":
                        g.DrawRectangle(p, 3, 3, 7, 9);
                        g.DrawRectangle(p, 14, 3, 7, 5);
                        g.DrawRectangle(p, 14, 12, 7, 9);
                        g.DrawRectangle(p, 3, 16, 7, 5);
                        break;
                    case "calendar":
                        g.DrawRectangle(p, 3, 5, 18, 16);
                        g.DrawLine(p, 3, 10, 21, 10);
                        g.DrawLine(p, 8, 3, 8, 7);
                        g.DrawLine(p, 16, 3, 16, 7);
                        break;
                    case "clients":
                        g.DrawEllipse(p, 5, 3, 8, 8);
                        g.DrawArc(p, 2, 14, 14, 14, 180, 180);
                        g.DrawArc(p, 14, 3, 6, 8, 270, 180);
                        g.DrawArc(p, 15, 14, 8, 14, 270, 90);
                        break;
                    case "venues":
                        g.DrawPolygon(p, new PointF[] { new PointF(3, 10), new PointF(12, 3), new PointF(21, 10), new PointF(21, 21), new PointF(3, 21) });
                        g.DrawRectangle(p, 9, 14, 6, 7);
                        break;
                    case "vendors":
                        g.DrawRectangle(p, 1, 5, 14, 11);
                        g.DrawLines(p, new PointF[] { new PointF(15, 9), new PointF(19, 9), new PointF(22, 12), new PointF(22, 16), new PointF(15, 16) });
                        g.DrawEllipse(p, 3.5f, 16, 4, 4);
                        g.DrawEllipse(p, 16.5f, 16, 4, 4);
                        break;
                    case "staff":
                        g.DrawEllipse(p, 7, 3, 8, 8);
                        g.DrawArc(p, 3, 14, 16, 14, 180, 180);
                        g.DrawLines(p, new PointF[] { new PointF(17, 9), new PointF(19, 11), new PointF(23, 7) });
                        break;
                    case "settings":
                        g.DrawLine(p, 4, 21, 4, 14); g.DrawLine(p, 4, 10, 4, 3);
                        g.DrawLine(p, 12, 21, 12, 12); g.DrawLine(p, 12, 8, 12, 3);
                        g.DrawLine(p, 20, 21, 20, 16); g.DrawLine(p, 20, 12, 20, 3);
                        g.DrawLine(p, 1, 14, 7, 14); g.DrawLine(p, 9, 8, 15, 8); g.DrawLine(p, 17, 16, 23, 16);
                        break;
                    case "search":
                        g.DrawEllipse(p, 4, 4, 13, 13);
                        g.DrawLine(p, 15.5f, 15.5f, 21, 21);
                        break;
                    case "bell":
                        g.DrawArc(p, 6, 3, 12, 12, 180, 180);
                        g.DrawLines(p, new PointF[] { new PointF(6, 9), new PointF(6, 15), new PointF(3, 18), new PointF(21, 18), new PointF(18, 15), new PointF(18, 9) });
                        g.DrawArc(p, 10, 18, 4, 4, 0, 180);
                        break;
                    case "check":
                        g.DrawLines(p, new PointF[] { new PointF(4, 12), new PointF(9, 17), new PointF(20, 6) });
                        break;
                    case "alert":
                        g.DrawPolygon(p, new PointF[] { new PointF(12, 3), new PointF(22, 20), new PointF(2, 20) });
                        g.DrawLine(p, 12, 9, 12, 13);
                        g.DrawLine(p, 12, 16.5f, 12, 16.6f);
                        break;
                    case "chat":
                        g.DrawLines(p, new PointF[] { new PointF(3, 4), new PointF(21, 4), new PointF(21, 17), new PointF(11, 17),
                            new PointF(6, 21), new PointF(6, 17), new PointF(3, 17), new PointF(3, 4) });
                        break;
                    case "star":
                        g.DrawPolygon(p, new PointF[] { new PointF(12, 2), new PointF(15, 9), new PointF(22, 9), new PointF(16.5f, 13.5f),
                            new PointF(18.5f, 21), new PointF(12, 17), new PointF(5.5f, 21), new PointF(7.5f, 13.5f), new PointF(2, 9), new PointF(9, 9) });
                        break;
                    case "print":
                        g.DrawRectangle(p, 6, 3, 12, 6);
                        g.DrawRectangle(p, 3, 9, 18, 8);
                        g.DrawRectangle(p, 6, 14, 12, 7);
                        break;
                    case "plus":
                        g.DrawLine(p, 12, 5, 12, 19);
                        g.DrawLine(p, 5, 12, 19, 12);
                        break;
                    case "logout":
                        g.DrawLines(p, new PointF[] { new PointF(10, 3), new PointF(4, 3), new PointF(4, 21), new PointF(10, 21) });
                        g.DrawLine(p, 9, 12, 21, 12);
                        g.DrawLines(p, new PointF[] { new PointF(17, 8), new PointF(21, 12), new PointF(17, 16) });
                        break;
                }
            }
            g.Restore(saved);
        }

        // The app logo: a rounded square in the company colour (light at the top-left,
        // darker at the bottom-right) with a white calendar and a gold sparkle.
        public static void DrawLogo(Graphics g, Rectangle r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int radius = r.Width * 27 / 100;

            using (GraphicsPath tile = Ui.RoundedRect(r, radius))
            using (LinearGradientBrush fill = new LinearGradientBrush(r,
                       Theme.Mix(Color.White, Theme.Accent, 0.12), Theme.Shade(Theme.Accent, 0.72), 45f))
            using (Pen edge = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
            {
                g.FillPath(fill, tile);
                g.DrawPath(edge, tile);   // thin light edge makes the square look crisp
            }

            // Soft shine on the top half
            Rectangle shine = new Rectangle(r.X + r.Width / 16, r.Y + r.Height / 20, r.Width * 7 / 8, r.Height * 2 / 5);
            using (GraphicsPath p = Ui.RoundedRect(shine, radius * 4 / 5))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(26, 255, 255, 255)))
            {
                g.FillPath(b, p);
            }

            // Calendar + sparkle, drawn on a 46 x 46 grid
            GraphicsState saved = g.Save();
            g.TranslateTransform(r.X, r.Y);
            g.ScaleTransform(r.Width / 46f, r.Height / 46f);
            using (Pen pen = new Pen(Color.White, 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                using (GraphicsPath cal = Ui.RoundedRect(new Rectangle(11, 13, 24, 22), 4)) g.DrawPath(pen, cal);
                g.DrawLine(pen, 11, 20, 35, 20);
                g.DrawLine(pen, 17, 10, 17, 15);
                g.DrawLine(pen, 29, 10, 29, 15);
            }
            using (GraphicsPath star = new GraphicsPath())
            using (SolidBrush gold = new SolidBrush(Color.FromArgb(251, 191, 36)))
            {
                float cx = 23f, cy = 27.5f, s = 5.5f;
                star.AddBezier(cx, cy - s, cx + 1, cy - 1, cx + 1, cy - 1, cx + s, cy);
                star.AddBezier(cx + s, cy, cx + 1, cy + 1, cx + 1, cy + 1, cx, cy + s);
                star.AddBezier(cx, cy + s, cx - 1, cy + 1, cx - 1, cy + 1, cx - s, cy);
                star.AddBezier(cx - s, cy, cx - 1, cy - 1, cx - 1, cy - 1, cx, cy - s);
                g.FillPath(gold, star);
            }
            g.Restore(saved);
        }
    }
}
