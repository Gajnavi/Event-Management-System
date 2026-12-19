using System;

namespace Winform_CST2550
{

    internal class EventItem
    {
        public int EventId { get; set; }
        public int ClientId { get; set; }
        public int VenueId { get; set; }
        public int StaffId { get; set; }
        public string EventName { get; set; }
        public string EventType { get; set; }
        public string OtherEventType { get; set; }   
        public string Description { get; set; }
        public DateTime EventDate { get; set; }
        public int GuestCount { get; set; }
        public string Status { get; set; }         
        public string CancellationReason { get; set; }
        public DateTime? CancelledAtUtc { get; set; }   
        public int? CancelledByStaffId { get; set; }     
        public int[] VendorIds { get; set; }       

        public EventItem()
        {
            Status = "Enquiry";
            VendorIds = new int[0];
        }

        // Booking reference shown to clients
        public string BookingRef
        {
            get { return "EMS-" + EventDate.Year + "-" + EventId.ToString("0000"); }
        }

        public string TypeText
        {
            get
            {
                if (EventType == "Other" && !string.IsNullOrEmpty(OtherEventType))
                {
                    return OtherEventType;
                }
                return EventType;
            }
        }
    }

    internal class ClientItem
    {
        public int ClientId { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string ClientType { get; set; }  // Individual or Corporate
    }

    internal class VenueItem
    {
        public int VenueId { get; set; }
        public string Name { get; set; }
        public string Location { get; set; }
        public int Capacity { get; set; }
        public bool IsActive { get; set; }
    }

    internal class VendorItem
    {
        public int VendorId { get; set; }
        public string CompanyName { get; set; }
        public string ServiceType { get; set; }
        public string ServiceDescription { get; set; } // only used when ServiceType is "Other"
        public string ContactName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; }
    }

    internal class StaffItem
    {
        public int StaffId { get; set; }
        public string StaffName { get; set; }
        public string Role { get; set; } // Administrator, Manager or Coordinator
        public string Email { get; set; }
        public string Username { get; set; }

        public bool IsActive { get; set; }
        public bool MustChangePassword { get; set; }

        // Login lockout: 3 wrong passwords lock the account for 15 minutes
        public int FailedLoginAttempts { get; set; }
        public DateTime? LockoutUntilUtc { get; set; }

        public bool IsLocked
        {
            get { return LockoutUntilUtc.HasValue && LockoutUntilUtc.Value > DateTime.UtcNow; }
        }
    }

    // Venue availability and staff workload

    internal class VenueDayCell
    {
        public int VenueId { get; set; }
        public DateTime Date { get; set; }
        public string State { get; set; }            // one of VenueDayStates
        public EventItem ReservedBy { get; set; }    // the Confirmed/Completed event holding the venue (Reserved only)
    }

    internal static class VenueDayStates
    {
        public const string Available = "Available"; // free and big enough -> green
        public const string Reserved = "Reserved";   // a Confirmed or Completed event holds it -> red
        public const string Enquiry = "Enquiry";     // only enquiries so far, still available -> orange
        public const string TooSmall = "TooSmall";   // too small to confirm (enquiry allowed) -> grey
    }

    // One active staff member's workload for display: Enquiry + Confirmed events only.
    // Filled from the backend's RecommendationService (v0.8 Intelligent Staff Allocation) by
    // Recommendations.LoadStaffLoadsAsync; renamed from StaffWorkload so it no longer clashes with
    // EventManagementSystem.Services.StaffWorkload.
    internal class StaffLoadItem
    {
        public int StaffId { get; set; }
        public string StaffName { get; set; }
        public string Role { get; set; }
        public int Enquiries { get; set; }
        public int Confirmed { get; set; }
        public int Total { get { return Enquiries + Confirmed; } }
        public bool IsRecommended { get; set; }      // lowest workload, lowest StaffID on a tie (backend rule)
    }
}
