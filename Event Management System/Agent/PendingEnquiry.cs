using System;
using System.Globalization;

namespace EventManagementSystem.Agent
{
    // An enquiry prepared by the AI agent; nothing is saved until the user confirms it
    internal class PendingEnquiry
    {
        private readonly int clientId;
        private readonly int venueId;
        private readonly int staffId;
        private readonly string eventName;
        private readonly string eventType;
        private readonly string otherEventType;
        private readonly string description;
        private readonly DateTime eventDate;
        private readonly int guestCount;

        public PendingEnquiry(int clientId, int venueId, int staffId, string eventName, string eventType,
            string otherEventType, string description, DateTime eventDate, int guestCount)
        {
            this.clientId = clientId;
            this.venueId = venueId;
            this.staffId = staffId;
            this.eventName = eventName;
            this.eventType = eventType;
            this.otherEventType = otherEventType;
            this.description = description;
            this.eventDate = eventDate.Date;
            this.guestCount = guestCount;
        }

        public int GetClientId() { return clientId; }
        public int GetVenueId() { return venueId; }
        public int GetStaffId() { return staffId; }
        public string GetEventName() { return eventName; }
        public string GetEventType() { return eventType; }
        public string GetOtherEventType() { return otherEventType; }
        public string GetDescription() { return description; }
        public DateTime GetEventDate() { return eventDate; }
        public int GetGuestCount() { return guestCount; }

        // Text shown to the user in the confirmation dialog
        public string Describe()
        {
            return eventName + " (" + eventType + ") on " + eventDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                + ", " + guestCount + " guests, client " + clientId + ", venue " + venueId + ", staff " + staffId;
        }
    }
}
