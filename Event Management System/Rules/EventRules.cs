using System;
using EventManagementSystem.Services;

namespace EventManagementSystem.Rules
{
    // Event validation rules (no database access)
    // Covers status transitions cancellation , dates,
    // event fields and guest count and capacity 
    // Venue availability (another booking on the same date) needs the database,
    // so it is checked by EventService and finally by the unique index
    internal static class EventRules
    {
        // Event statuses (D13)
        public const string Enquiry = "Enquiry";
        public const string Confirmed = "Confirmed";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";

        // Column lengths from the database schema
        public const int MaxEventNameLength = 100;
        public const int MaxDescriptionLength = 500;
        public const int MaxCancellationReasonLength = 500;

        private static readonly ServiceResult<bool> Valid = ServiceResult<bool>.Success(true);

        //Statuses and transitions (D01) 

        public static bool IsValidStatus(string status)
        {
            return status == Enquiry || status == Confirmed || status == Completed || status == Cancelled;
        }

        // Completed and Cancelled are final
        public static bool IsTerminal(string status)
        {
            return status == Completed || status == Cancelled;
        }

        // Allowed: Enquiry TO Confirmed or Cancelled, Confirmed -> Completed or Cancelled
        // Everything else (including reopening and staying in the same status) is refused
        public static bool CanTransition(string fromStatus, string toStatus)
        {
            if (fromStatus == Enquiry)
            {
                return toStatus == Confirmed || toStatus == Cancelled;
            }

            if (fromStatus == Confirmed)
            {
                return toStatus == Completed || toStatus == Cancelled;
            }

            return false;
        }

        // Terminal events cannot be edited, rescheduled or have vendors or staff changed (D01)
        public static ServiceResult<bool> ValidateEditable(EventModel eventModel)
        {
            CheckNotNull(eventModel, nameof(eventModel));

            if (IsTerminal(eventModel.GetStatus()))
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.InvalidStatusTransition,
                    "Completed or Cancelled events cannot be changed.");
            }

            return Valid;
        }

        //Event fields (D13, D26) 

        // Fields entered for a new enquiry or an edit; new events always start as Enquiry (A1)
        public static ServiceResult<bool> ValidateEventDetails(string eventName, string eventType,
            string otherEventType, string eventDescription, int guestCount)
        {
            ServiceResult<bool> result = CommonRules.ValidateRequiredText(eventName, "Event name", MaxEventNameLength);
            if (!result.GetIsSuccess()) { return result; }

            if (!CommonRules.IsValidEventType(eventType))
            {
                return Invalid("Event type is not one of the standard event types.");
            }

            // OtherEventType is separate from the optional EventDescription (D26)
            result = CommonRules.ValidateOtherPairing(eventType, otherEventType, "Other event type");
            if (!result.GetIsSuccess()) { return result; }

            result = CommonRules.ValidateOptionalText(eventDescription, "Event description", MaxDescriptionLength);
            if (!result.GetIsSuccess()) { return result; }

            if (guestCount < 0)
            {
                return Invalid("Guest count cannot be negative.");
            }

            return Valid;
        }

        //Dates (D03, D08) 

        // New and rescheduled events must be today or later (Mauritius calendar date)
        public static ServiceResult<bool> ValidateNewOrRescheduledDate(DateTime eventDate, DateTime mauritiusToday)
        {
            if (eventDate.Date < mauritiusToday.Date)
            {
                return Invalid("The event date cannot be in the past.");
            }

            return Valid;
        }

        //Venue and guests (D20, D21, D28) 

        // A new booking, a venue change or a confirmation needs an existing, active venue (D20)
        public static ServiceResult<bool> ValidateVenueForBooking(VenueModel venue)
        {
            if (venue == null)
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.NotFound, "The venue does not exist.");
            }

            if (!venue.GetIsActive())
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.InactiveReference,
                    "The venue is inactive and cannot receive new bookings.");
            }

            return Valid;
        }

        // Guest count for a status (D28):
        //  Enquiry and Cancelled: 0 or more, and may exceed capacity
        //  Confirmed and Completed: at least 1 and at most the venue capacity
        public static ServiceResult<bool> ValidateGuestCountForStatus(string status, int guestCount, VenueModel venue)
        {
            if (guestCount < 0)
            {
                return Invalid("Guest count cannot be negative.");
            }

            if (status != Confirmed && status != Completed)
            {
                return Valid;
            }

            if (guestCount < 1)
            {
                return Invalid("Confirmed and Completed events need at least one guest.");
            }

            CheckNotNull(venue, nameof(venue));

            if (guestCount > venue.GetCapacity())
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.CapacityExceeded,
                    "The guest count exceeds the venue capacity.");
            }

            return Valid;
        }

        //Lifecycle operations 

        // Enquiry TO  Confirmed: active venue, date today or later, 1 to capacity guests (D01, D03, D28)
        // An expired enquiry must be rescheduled before it can be confirmed (D03)
        public static ServiceResult<bool> ValidateConfirm(EventModel eventModel, VenueModel venue, DateTime mauritiusToday)
        {
            CheckNotNull(eventModel, nameof(eventModel));

            ServiceResult<bool> result = ValidateTransition(eventModel.GetStatus(), Confirmed);
            if (!result.GetIsSuccess()) { return result; }

            result = ValidateVenueMatches(eventModel, venue);
            if (!result.GetIsSuccess()) { return result; }

            result = ValidateVenueForBooking(venue);
            if (!result.GetIsSuccess()) { return result; }

            if (eventModel.GetEventDate().Date < mauritiusToday.Date)
            {
                return Invalid("The event date has passed. Reschedule the enquiry before confirming it.");
            }

            return ValidateGuestCountForStatus(Confirmed, eventModel.GetGuestCount(), venue);
        }

        // Confirmed TO Completed: on or after the event date, 1 to capacity guests (D01, D03, D28)
        public static ServiceResult<bool> ValidateComplete(EventModel eventModel, VenueModel venue, DateTime mauritiusToday)
        {
            CheckNotNull(eventModel, nameof(eventModel));

            ServiceResult<bool> result = ValidateTransition(eventModel.GetStatus(), Completed);
            if (!result.GetIsSuccess()) { return result; }

            result = ValidateVenueMatches(eventModel, venue);
            if (!result.GetIsSuccess()) { return result; }

            if (eventModel.GetEventDate().Date > mauritiusToday.Date)
            {
                return Invalid("An event cannot be completed before its event date.");
            }

            return ValidateGuestCountForStatus(Completed, eventModel.GetGuestCount(), venue);
        }

        // Enquiry or Confirmed TO Cancelled with a reason (D01, D02)
        // The service sets the reason, the UTC time and the cancelling staff member together
        public static ServiceResult<bool> ValidateCancel(EventModel eventModel, string cancellationReason)
        {
            CheckNotNull(eventModel, nameof(eventModel));

            ServiceResult<bool> result = ValidateTransition(eventModel.GetStatus(), Cancelled);
            if (!result.GetIsSuccess()) { return result; }

            return CommonRules.ValidateRequiredText(cancellationReason, "Cancellation reason", MaxCancellationReasonLength);
        }

        // Editing an event that is not terminal (D01, D28)
        // A Confirmed event must still fit its venue; an Enquiry may exceed capacity
        // The event date is not re-checked here, so a past Confirmed event can still be edited
        // and completed; changing the date or venue uses ValidateReschedule
        public static ServiceResult<bool> ValidateEdit(EventModel editedEvent, VenueModel venue)
        {
            CheckNotNull(editedEvent, nameof(editedEvent));

            ServiceResult<bool> result = ValidateEditable(editedEvent);
            if (!result.GetIsSuccess()) { return result; }

            result = ValidateEventDetails(editedEvent.GetEventName(), editedEvent.GetEventType(),
                editedEvent.GetOtherEventType(), editedEvent.GetEventDescription(), editedEvent.GetGuestCount());
            if (!result.GetIsSuccess()) { return result; }

            if (editedEvent.GetStatus() == Confirmed)
            {
                result = ValidateVenueMatches(editedEvent, venue);
                if (!result.GetIsSuccess()) { return result; }
            }

            return ValidateGuestCountForStatus(editedEvent.GetStatus(), editedEvent.GetGuestCount(), venue);
        }

        // Changing the date or venue of an event that is not terminal (D03, D20, D28)
        // newVenue is the venue after the change (the same venue if only the date changes)
        public static ServiceResult<bool> ValidateReschedule(EventModel eventModel, DateTime newEventDate,
            VenueModel newVenue, DateTime mauritiusToday)
        {
            CheckNotNull(eventModel, nameof(eventModel));

            ServiceResult<bool> result = ValidateEditable(eventModel);
            if (!result.GetIsSuccess()) { return result; }

            result = ValidateNewOrRescheduledDate(newEventDate, mauritiusToday);
            if (!result.GetIsSuccess()) { return result; }

            result = ValidateVenueForBooking(newVenue);
            if (!result.GetIsSuccess()) { return result; }

            return ValidateGuestCountForStatus(eventModel.GetStatus(), eventModel.GetGuestCount(), newVenue);
        }

        //Helpers 

        private static ServiceResult<bool> ValidateTransition(string fromStatus, string toStatus)
        {
            if (!CanTransition(fromStatus, toStatus))
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.InvalidStatusTransition,
                    "This status change is not allowed.");
            }

            return Valid;
        }

        // The venue passed in must be the event's own venue
        private static ServiceResult<bool> ValidateVenueMatches(EventModel eventModel, VenueModel venue)
        {
            if (venue == null)
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.NotFound, "The venue does not exist.");
            }

            if (venue.GetVenueId() != eventModel.GetVenueId())
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ConcurrencyConflict,
                    "The event's venue has changed. Reload the event and try again.");
            }

            return Valid;
        }

        private static void CheckNotNull(object value, string parameterName)
        {
            if (value == null)
            {
                throw new ArgumentNullException(parameterName);
            }
        }

        private static ServiceResult<bool> Invalid(string message)
        {
            return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, message);
        }
    }
}
