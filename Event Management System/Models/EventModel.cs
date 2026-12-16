using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem
{
    public class EventModel
    {
        private readonly int eventId;
        private int clientId; //FK: PK of client table
        private int staffId; //FK: PK of staff table
        private int venueId; //FK: PK of venue table
        
        private string otherEventType; //Specifies the event type when EventType is Other
        private string eventName;
        private string eventType;
        private string eventDescription;
        private DateTime eventDate;
        private int guestCount;
        private string status;
        private string cancellationReason;
        private DateTime? cancelledAt;
        private int? cancelledByStaffId;


        //Constructors, making use of constructor chaining here
        //This is to avoid duplicating initialisation and validation logic
        //When reading a record from the table, the primary key will already be provided
        //However when creating a new record on the frontend, there will be no primary key provided yet by the table
        //Therefore we set it to a default value of 0
        //Initialise cancellation fields to null and status to "Enquiry"
        public EventModel(int clientId, int staffId, int venueId,string eventName, string eventType,string otherEventType, string eventDescription,DateTime eventDate, int guestCount)
        {
            //Initialise eventId to 0, representing an event that has not yet been written to the db
            eventId = 0;

            //Call the setters to assign values to the other variables
            SetClientId(clientId);
            SetStaffId(staffId);
            SetVenueId(venueId);
            SetEventName(eventName);
            SetEventType(eventType);
            SetOtherEventType(otherEventType);
            SetEventDescription(eventDescription);
            SetEventDate(eventDate);
            SetGuestCount(guestCount);
            SetStatus("Enquiry"); //Assign a default value of "Enquiry" to status
            cancellationReason = null;
            cancelledAt = null;
            cancelledByStaffId = null;
        }

        //Second constructor for exisiting event records
        //Here we override the default values with their actual values from the db
        public EventModel(int eventId, int clientId, int staffId, int venueId, string eventName, string eventType, string otherEventType, string eventDescription,  DateTime eventDate, int guestCount, string status,
        string cancellationReason, DateTime? cancelledAt, int? cancelledByStaffId)
         : this(clientId, staffId, venueId, eventName, eventType, otherEventType, eventDescription, eventDate, guestCount)
        {
            //check if eventId is greater than 0
            if (eventId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(eventId), "ID must be greater than 0");
            }

            //Else assign the eventId
            this.eventId = eventId;

            //Override the default values with their actual values from the db
            SetStatus(status);
            SetCancellationReason(cancellationReason);
            SetCancelledAt(cancelledAt);
            SetCancelledByStaffId(cancelledByStaffId);


        }

        //Getters
        public int GetEventId()
        {
            return eventId;
        }

        public int GetStaffId()
        {
            return staffId;
        }

        public int GetClientId()
        {
            return clientId;
        }

        public int GetVenueId()
        {
            return venueId;
        }

        public string GetOtherEventType()
        {
            return otherEventType;
        }



        public string GetEventName()
        {
            return eventName;
        }

        public string GetEventType()
        {
            return eventType;
        }

        public string GetEventDescription()
        {
            return eventDescription;
        }

        public DateTime GetEventDate()
        {
            return eventDate;
        }

        public int GetGuestCount()
        {
            return guestCount;
        }

        public string GetStatus()
        {
            return status;
        }

        public string GetCancellationReason()
        {
            return cancellationReason;
        }

        public DateTime? GetCancelledAt()
        {
            return cancelledAt;
        }

        public int? GetCancelledByStaffId()
        {
            return cancelledByStaffId;
        }


        //Setters with validation where possible
        //Additional validation pending (upon confirmation of business rules)
        public void SetClientId(int clientId)
        {
            //check if clientId greater than 0
            if (clientId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(clientId), "ID must be greater than 0");
            }

            this.clientId = clientId;
        }

        public void SetStaffId(int staffId)
        {
            //check if staffId greater than 0
            if (staffId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(staffId), "ID must be greater than 0");
            }

            this.staffId = staffId;
        }

        public void SetVenueId(int venueId)
        {
            //check if venueId greater than 0
            if (venueId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(venueId), "ID must be greater than 0");
            }

            this.venueId = venueId;
        }

        

        public void SetEventName(string eventName)
        {
            //check if eventName is null
            if (eventName == null)
            {
                throw new ArgumentNullException(nameof(eventName));
            }

            //Trim any leading and trailing whitspace
            eventName = eventName.Trim();

            //Check if eventName is empty string
            if (eventName.Length == 0)
            {
                throw new ArgumentException("Event name cannot be empty.", nameof(eventName));
            }

            //Check if eventName does not have more than 100 characters
            if (eventName.Length > 100)
            {
                throw new ArgumentException("Event name cannot be more than 100 characters", nameof(eventName));
            }

            this.eventName = eventName;
        }

        public void SetEventType(string eventType)

        {
            //check if eventType is null
            if (eventType == null)
            {
                throw new ArgumentNullException(nameof(eventType));
            }

            //Trim any leading and trailing whitspace
            eventType = eventType.Trim();

            //Check if eventType is empty string
            if (eventType.Length == 0)
            {
                throw new ArgumentException("Event type cannot be empty.", nameof(eventType));
            }

            //Check if eventType does not have more than 30 characters
            if (eventType.Length > 30)
            {
                throw new ArgumentException("Event type cannot be more than 30 characters", nameof(eventType));
            }

            this.eventType = eventType;
        }

        //Other event type is an optional field
        public void SetOtherEventType(string otherEventType)
        {
            if (string.IsNullOrWhiteSpace(otherEventType))
            {
                this.otherEventType = null;
                return;
            }

            otherEventType = otherEventType.Trim();

            if (otherEventType.Length > 100)
            {
                throw new ArgumentException(
                    "Other event type cannot exceed 100 characters", 
                    nameof(otherEventType));
            }

            this.otherEventType = otherEventType;
        }

        //EventDescription is optional, therefore it can be null
        public void SetEventDescription(string eventDescription)
        {
            //check if eventDescription is null
            if (string.IsNullOrWhiteSpace(eventDescription))
            {
                this.eventDescription = null;
                return;
            }

            //Trim any leading and trailing whitspace
            eventDescription = eventDescription.Trim();

            //Check if eventDescription does not have more than 500 characters
            if (eventDescription.Length > 500)
            {
                throw new ArgumentException("Event description cannot be more than 500 characters", nameof(eventDescription));
            }

            this.eventDescription = eventDescription;
        }

        public void SetEventDate(DateTime eventDate)
        {
            this.eventDate = eventDate.Date; //Since the SQL Server uses DATE we don't need to retain the time component
        }

        public void SetGuestCount(int guestCount)
        {
            //check if guestCount less than 0
            if (guestCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(guestCount), "Guest count cannot be negative");
            }

            this.guestCount = guestCount;
        }

        public void SetStatus(string status)
        {
            //check if status is null
            if (status == null)
            {
                throw new ArgumentNullException(nameof(status));
            }

            //Trim any leading and trailing whitspace
            status = status.Trim();

            //Check if status is empty string
            if (status.Length == 0)
            {
                throw new ArgumentException("Status cannot be empty.", nameof(status));
            }

            //Check if status does not have more than 20 characters
            if (status.Length > 20)
            {
                throw new ArgumentException("Status cannot be more than 20 characters", nameof(status));
            }

            this.status = status;
        }
        //Cancellation reason is nullable
        public void SetCancellationReason(string cancellationReason)
        {
            if (string.IsNullOrWhiteSpace(cancellationReason))
            {
                this.cancellationReason = null;
                return;
            }

            cancellationReason = cancellationReason.Trim();

            if (cancellationReason.Length > 500)
            {
                throw new ArgumentException(
                    "Cancellation reason cannot exceed 500 characters",
                    nameof(cancellationReason));
            }

            this.cancellationReason = cancellationReason;
        }
        //Cancellation timestamp is nullable
        public void SetCancelledAt(DateTime? cancelledAt)
        {
            this.cancelledAt = cancelledAt;
        }
        //Cancellation staff ID is nullable
        public void SetCancelledByStaffId(int? cancelledByStaffId)
        {
            if (cancelledByStaffId.HasValue &&
                cancelledByStaffId.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(cancelledByStaffId),
                    "Staff ID must be greater than 0");
            }

            this.cancelledByStaffId = cancelledByStaffId;
        }
    }
}
