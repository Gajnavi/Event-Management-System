using System;

namespace EventManagementSystem.Services
{
    internal class VenueAvailability
    {
        private readonly VenueModel venue;
        private readonly DateTime date;
        private readonly int guestCount;
        private readonly bool isBooked;
        private readonly bool hasEnquiry;

        // Original constructor kept for compatibility 
        public VenueAvailability(VenueModel venue, DateTime date, int guestCount, bool isBooked)
            : this(venue, date, guestCount, isBooked, false)
        {
        }

        public VenueAvailability(VenueModel venue, DateTime date, int guestCount, bool isBooked, bool hasEnquiry)
        {
            this.venue = venue;
            this.date = date;
            this.guestCount = guestCount;
            this.isBooked = isBooked;
            this.hasEnquiry = hasEnquiry;
        }

        public VenueModel GetVenue()
        {
            return venue;
        }

        public DateTime GetDate()
        {
            return date;
        }

        public int GetGuestCount()
        {
            return guestCount;
        }

        public bool GetIsBooked()
        {
            return isBooked;
        }

        public bool GetHasEnquiry()
        {
            return hasEnquiry;
        }

        public bool GetHasCapacity()
        {
            return venue.GetCapacity() >= guestCount;
        }

        public bool GetIsAvailable()
        {
            return venue.GetIsActive() && !isBooked;
        }

        public bool GetIsSuitable()
        {
            return GetIsAvailable() && GetHasCapacity();
        }
    }
}
