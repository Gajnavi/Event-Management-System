using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // Builds the document a client receives, as an HTML page with CSS:
    //   - Enquiry   -> a PROPOSAL (what we are offering)
    //   - Confirmed -> a BOOKING CONFIRMATION
    // Completed and cancelled events don't get one.
    // It is saved in Documents\EMS and opened in the browser, where it can be
    // printed or saved as PDF (Ctrl+P). Nothing is stored in the database: it is
    // made fresh from the event's data each time.
    internal static class DocumentBuilder
    {
        // Makes the file and opens it in the browser
        public static void OpenConfirmation(EventItem ev, IWin32Window owner)
        {
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "EMS");
                Directory.CreateDirectory(folder);
                string file = Path.Combine(folder, ev.BookingRef + (ev.Status == "Enquiry" ? " proposal.html" : " confirmation.html"));
                File.WriteAllText(file, BuildConfirmation(ev), Encoding.UTF8);
                Process.Start(file);
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, "The confirmation could not be created:\n" + ex.Message, "Booking confirmation",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // HTML-safe text (so names with & or < don't break the page)
        private static string H(string text)
        {
            return WebUtility.HtmlEncode(text ?? "");
        }

        // "a · b", skipping empty parts (email, address, contact and phone can be empty)
        private static string JoinParts(string first, string second)
        {
            if (string.IsNullOrEmpty(first)) { return second ?? ""; }
            if (string.IsNullOrEmpty(second)) { return first; }
            return first + " · " + second;
        }

        public static string BuildConfirmation(EventItem ev)
        {
            ClientItem client = AppData.FindClient(ev.ClientId);
            VenueItem venue = AppData.FindVenue(ev.VenueId);
            StaffItem staff = AppData.FindStaff(ev.StaffId);
            string accent = ColorTranslator.ToHtml(AppSettings.AccentColour);

            StringBuilder html = new StringBuilder();
            html.Append("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\">");
            string docTitle = ev.Status == "Enquiry" ? "PROPOSAL" : "BOOKING CONFIRMATION";
            html.Append("<title>" + H(ev.BookingRef) + " " + docTitle.ToLower() + "</title><style>");
            html.Append("body{margin:0;background:#E9EDF3;font-family:'Segoe UI',Arial,sans-serif;color:#1E293B}");
            html.Append(".page{max-width:820px;margin:24px auto;background:#fff;box-shadow:0 10px 30px rgba(15,27,76,.12)}");
            html.Append(".band{background:#0F1B4C;color:#fff;padding:32px 44px;display:flex;align-items:center;gap:16px}");
            html.Append(".logo{width:50px;height:50px;border-radius:12px;background:" + accent + ";display:flex;align-items:center;justify-content:center;font-weight:800;font-size:22px}");
            html.Append(".grow{flex:1}.muted{color:#CBD5E1;font-size:13px}.kicker{font-size:12px;letter-spacing:.1em;color:#99F6E4;font-weight:700}");
            html.Append(".ref{font-size:22px;font-weight:800;margin-top:4px}.body{padding:32px 44px 36px}");
            html.Append(".hero{background:#F3F5F8;border-radius:16px;padding:22px 24px;display:flex;align-items:center;gap:16px;margin:22px 0}");
            html.Append("h1{margin:0;font-size:32px}.pill{font-size:13px;font-weight:700;padding:6px 14px;border-radius:999px;background:#DCF5EC;color:#0F766E}");
            html.Append(".grid{display:grid;grid-template-columns:1fr 1fr;border:1px solid #E2E8F0;border-radius:14px;overflow:hidden}");
            html.Append(".cell{padding:14px 18px;border-bottom:1px solid #E2E8F0}.cell:nth-child(odd){border-right:1px solid #E2E8F0}");
            html.Append(".label{font-size:12px;font-weight:700;letter-spacing:.06em;color:#64748B}.value{font-size:16px;font-weight:700;margin-top:4px}");
            html.Append("table{width:100%;border-collapse:collapse;border:1px solid #E2E8F0;margin-top:10px}td{padding:11px 16px;border-bottom:1px solid #EEF2F6;font-size:14px}");
            html.Append(".boxes{display:flex;gap:16px;margin-top:22px}.box{flex:1;border:1px solid #E2E8F0;border-radius:14px;padding:16px 18px;font-size:14px;color:#475569;line-height:1.5}");
            html.Append(".box b.t{display:block;color:#1E293B;font-size:15px;margin-bottom:4px}.foot{border-top:1px solid #E2E8F0;margin-top:26px;padding-top:14px;font-size:12px;color:#64748B}");
            html.Append(".print{display:block;margin:0 auto 24px;padding:10px 22px;border:0;border-radius:9px;background:" + accent + ";color:#fff;font-weight:700;cursor:pointer}");
            html.Append("@media print{body{background:#fff}.page{margin:0;box-shadow:none}.print{display:none}}");
            html.Append("</style></head><body><div class=\"page\">");

            // Header band with the company branding
            html.Append("<div class=\"band\"><div class=\"logo\">" + H(AppSettings.Initial) + "</div>");
            html.Append("<div class=\"grow\"><div style=\"font-weight:800;font-size:20px\">" + H(AppSettings.CompanyName) + "</div>");
            html.Append("<div class=\"muted\">" + H(AppSettings.ContactLine) + "</div></div>");
            html.Append("<div style=\"text-align:right\"><div class=\"kicker\">" + docTitle + "</div>");
            html.Append("<div class=\"ref\">" + H(ev.BookingRef) + "</div>");
            html.Append("<div class=\"muted\">Issued " + DateTime.Today.ToString("d MMMM yyyy") + "</div></div></div>");

            html.Append("<div class=\"body\">");
            if (client != null)
            {
                html.Append("<div class=\"muted\" style=\"color:#64748B\">Prepared for</div>");
                html.Append("<div style=\"font-size:18px;font-weight:700\">" + H(client.FullName) + "</div>");
                html.Append("<div style=\"font-size:14px;color:#475569\">" + H(JoinParts(client.Address, client.Email)) + "</div>");
            }

            html.Append("<div class=\"hero\"><div class=\"grow\"><h1>" + H(ev.EventName) + "</h1>");
            html.Append("<div style=\"color:#475569;margin-top:6px\">" + ev.EventDate.ToString("dddd d MMMM yyyy") +
                        (venue == null ? "" : " · " + H(venue.Name) + ", " + H(venue.Location)) + "</div></div>");
            string pillStyle = ev.Status == "Enquiry" ? " style=\"background:#FEF3C7;color:#B45309\"" : "";
            html.Append("<span class=\"pill\"" + pillStyle + ">" + H(ev.Status) + "</span></div>");

            // Key details
            string[,] details =
            {
                { "EVENT TYPE", ev.TypeText }, { "GUESTS", ev.GuestCount + (venue == null ? "" : " (venue holds " + venue.Capacity + ")") },
                { "VENUE", venue == null ? "" : venue.Name }, { "LOCATION", venue == null ? "" : venue.Location },
                { "DATE", ev.EventDate.ToString("d MMMM yyyy") }, { "STATUS", ev.Status }
            };
            html.Append("<div class=\"grid\">");
            for (int i = 0; i < details.GetLength(0); i++)
            {
                html.Append("<div class=\"cell\"><div class=\"label\">" + details[i, 0] + "</div><div class=\"value\">" + H(details[i, 1]) + "</div></div>");
            }
            html.Append("</div>");

            // Suppliers
            if (ev.VendorIds.Length > 0)
            {
                html.Append("<div style=\"font-weight:800;font-size:15px;margin-top:24px\">Suppliers booked for you</div><table>");
                foreach (int id in ev.VendorIds)
                {
                    VendorItem v = AppData.FindVendor(id);
                    if (v == null) { continue; }
                    html.Append("<tr><td><b>" + H(v.CompanyName) + "</b></td><td>" + H(v.ServiceType) + "</td><td>" +
                                H(JoinParts(v.ContactName, v.Phone)) + "</td></tr>");
                }
                html.Append("</table>");
            }

            // Coordinator
            html.Append("<div class=\"boxes\">");
            if (staff != null)
            {
                html.Append("<div class=\"box\"><b class=\"t\">Your coordinator</b><b>" + H(staff.StaffName) + "</b> · " + H(staff.Email) +
                            "<br>Quote your booking reference when you get in touch.</div>");
            }
            html.Append("</div>");

            html.Append("<div class=\"foot\">Generated by the Event Management System.</div>");
            html.Append("</div></div><button class=\"print\" onclick=\"window.print()\">Print or save as PDF</button></body></html>");
            return html.ToString();
        }
    }
}
