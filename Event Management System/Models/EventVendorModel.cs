using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem
{
    public class EventVendorModel
    {
        private readonly int eventId;
        private readonly int vendorId;

        public EventVendorModel(int eventId, int vendorId)
        {
            if (eventId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(eventId), "ID must be greater than 0");
            } 
            
            if (vendorId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(vendorId), "ID must be greater than 0");
            }

            this.eventId = eventId;
            this.vendorId = vendorId;
        }

        public int GetEventId()
        {
            return eventId;
        }

        public int GetVendorId()
        {
            return vendorId;
        }
    }
}
