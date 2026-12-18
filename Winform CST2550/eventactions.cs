using System.Threading.Tasks;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    // Event status changes, through the backend's EventService:
    //   Enquiry   -> Confirmed or Cancelled
    //   Confirmed -> Completed or Cancelled
    //   Completed and Cancelled are final (a cancelled event can be REBOOKED as a new enquiry)
    // The backend re-checks everything (active venue, date, capacity, no double booking,
    // who cancelled and when). Each method returns the backend's message, or null when it worked.
    // The caller reloads the records afterwards.
    internal static class EventActions
    {
        public static async Task<string> Confirm(EventItem ev)
        {
            ServiceResult<bool> result = await Backend.Events.ConfirmEventAsync(Session.Current, ev.EventId);
            return Backend.Problem(result);
        }

        public static async Task<string> Complete(EventItem ev)
        {
            ServiceResult<bool> result = await Backend.Events.CompleteEventAsync(Session.Current, ev.EventId);
            return Backend.Problem(result);
        }

        // The backend saves the reason with the signed-in staff member and the time
        public static async Task<string> Cancel(EventItem ev, string reason)
        {
            string problem = FormRules.RequiredText(reason, "Cancellation reason", FormRules.MaxCancellationReasonLength);
            if (problem != null) { return problem; }

            ServiceResult<bool> result = await Backend.Events.CancelEventAsync(Session.Current, ev.EventId, reason);
            return Backend.Problem(result);
        }

        // "This event was cancelled by Priya Ramdin on 16 Dec 2026: Client changed plans"
        public static string CancelledText(EventItem ev)
        {
            string text = "This event was cancelled";
            if (ev.CancelledByStaffId.HasValue) { text += " by " + AppData.StaffName(ev.CancelledByStaffId.Value); }
            if (ev.CancelledAtUtc.HasValue) { text += " on " + Backend.Clock.ToMauritiusTime(ev.CancelledAtUtc.Value).ToString("dd MMM yyyy"); }
            if (!string.IsNullOrEmpty(ev.CancellationReason)) { text += ": " + ev.CancellationReason; }
            return text;
        }
    }
}
