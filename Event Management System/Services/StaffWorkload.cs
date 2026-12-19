namespace EventManagementSystem.Services
{
    // One staff member and their number of ongoing (Enquiry or Confirmed) events
    internal class StaffWorkload
    {
        private readonly StaffSummary staff;
        private readonly int enquiryEvents;
        private readonly int confirmedEvents;
        private readonly int ongoingEvents;

        // Original constructor (total only); kept for compatibility
        public StaffWorkload(StaffSummary staff, int ongoingEvents)
        {
            this.staff = staff;
            this.enquiryEvents = 0;
            this.confirmedEvents = 0;
            this.ongoingEvents = ongoingEvents;
        }

        // Separate counts
        public StaffWorkload(StaffSummary staff, int enquiryEvents, int confirmedEvents)
        {
            this.staff = staff;
            this.enquiryEvents = enquiryEvents;
            this.confirmedEvents = confirmedEvents;
            this.ongoingEvents = enquiryEvents + confirmedEvents;
        }

        public StaffSummary GetStaff()
        {
            return staff;
        }

        public int GetStaffId()
        {
            return staff.GetStaffId();
        }

        public string GetStaffName()
        {
            return staff.GetStaffName();
        }

        public int GetEnquiryEvents()
        {
            return enquiryEvents;
        }

        public int GetConfirmedEvents()
        {
            return confirmedEvents;
        }

        public int GetOngoingEvents()
        {
            return ongoingEvents;
        }
    }
}
