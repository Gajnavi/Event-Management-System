using System;
using System.Collections;
using System.Globalization;
using System.Threading.Tasks;
using EventManagementSystem.Rules;
using EventManagementSystem.Security;
using EventManagementSystem.Services;

// JSON objects used by AI provider are dictionaries
using JsonObject = System.Collections.Generic.Dictionary<string, object>;

namespace EventManagementSystem.Agent
{
    
    internal class AgentTools
    {
        public const string SearchEvents = "SearchEvents";
        public const string CheckVenueAvailability = "CheckVenueAvailability";
        public const string FindSuitableVenues = "FindSuitableVenues";
        public const string RecommendStaff = "RecommendStaff";
        public const string CreateEventEnquiry = "CreateEventEnquiry";

        private const int MaxEventsReturned = 25;

        private readonly EventService eventService;
        private readonly RecommendationService recommendations;
        private readonly UserSession session;
        private PendingEnquiry pending;

        public AgentTools(EventService eventService, RecommendationService recommendations, UserSession session)
        {
            this.eventService = eventService;
            this.recommendations = recommendations;
            this.session = session;
        }

        // The enquiry waiting for the user's confirmation (null if none)
        public PendingEnquiry GetPendingEnquiry()
        {
            return pending;
        }

        public void CancelPendingEnquiry()
        {
            pending = null;
        }

        // Responds to the user after clicking "Confirm"
        // Creates the enquiry through EventService 
        public async Task<ServiceResult<int>> ConfirmPendingEnquiryAsync()
        {
            if (pending == null)
            {
                return ServiceResult<int>.Failure(ServiceErrorCodes.ValidationFailed, "There is no enquiry waiting for confirmation.");
            }

            PendingEnquiry toCreate = pending;
            pending = null;

            return await eventService.CreateEnquiryAsync(session, toCreate.GetClientId(), toCreate.GetVenueId(),
                toCreate.GetStaffId(), toCreate.GetEventName(), toCreate.GetEventType(), toCreate.GetOtherEventType(),
                toCreate.GetDescription(), toCreate.GetEventDate(), toCreate.GetGuestCount(), null).ConfigureAwait(false);
        }

        //  deffinitions

        public object[] GetDefinitions()
        {
            return new object[]
            {
                Tool(SearchEvents, "Search real events. All filters are optional. Dates are yyyy-MM-dd.",
                    Properties(
                        "status", Text("Enquiry, Confirmed, Completed or Cancelled"),
                        "from_date", Text("Earliest event date, yyyy-MM-dd"),
                        "to_date", Text("Latest event date, yyyy-MM-dd")),
                    new string[0]),
                Tool(CheckVenueAvailability, "Check whether one venue is free and big enough on a date. Enquiries and cancelled events do not reserve a venue.",
                    Properties(
                        "venue_id", Number("Venue ID"),
                        "date", Text("Event date, yyyy-MM-dd"),
                        "guest_count", Number("Number of guests")),
                    new string[] { "venue_id", "date", "guest_count" }),
                Tool(FindSuitableVenues, "List active venues that are free on a date and have enough capacity, smallest first. The first one is the recommendation.",
                    Properties(
                        "date", Text("Event date, yyyy-MM-dd"),
                        "guest_count", Number("Number of guests")),
                    new string[] { "date", "guest_count" }),
                Tool(RecommendStaff, "List active staff by workload (ongoing Enquiry and Confirmed events). The first one is the recommendation.",
                    Properties(), new string[0]),
                Tool(CreateEventEnquiry, "Prepare a new event enquiry for the user to confirm. This does NOT save anything; the user must press Confirm in the application.",
                    Properties(
                        "client_id", Number("Existing client ID"),
                        "venue_id", Number("Venue ID"),
                        "staff_id", Number("Staff ID to assign"),
                        "event_name", Text("Event name"),
                        "event_type", Text("Wedding, Birthday, Corporate Event, Conference, Seminar or Other"),
                        "other_event_type", Text("Description when event_type is Other"),
                        "description", Text("Optional description"),
                        "date", Text("Event date, yyyy-MM-dd"),
                        "guest_count", Number("Number of guests")),
                    new string[] { "client_id", "venue_id", "staff_id", "event_name", "event_type", "date", "guest_count" })
            };
        }

        // Tool execution 

      
        public async Task<JsonObject> ExecuteAsync(string toolName, IDictionary input)
        {
            try
            {
                if (toolName == SearchEvents) { return await RunSearchEventsAsync(input).ConfigureAwait(false); }
                if (toolName == CheckVenueAvailability) { return await RunCheckVenueAsync(input).ConfigureAwait(false); }
                if (toolName == FindSuitableVenues) { return await RunFindVenuesAsync(input).ConfigureAwait(false); }
                if (toolName == RecommendStaff) { return await RunRecommendStaffAsync().ConfigureAwait(false); }
                if (toolName == CreateEventEnquiry) { return RunPrepareEnquiry(input); }
                return Error("Unknown tool.");
            }
            catch (FormatException)
            {
                return Error("A tool input has the wrong format.");
            }
            catch (InvalidCastException)
            {
                return Error("A tool input has the wrong type.");
            }
            catch (OverflowException)
            {
                return Error("A number in the tool input is too large.");
            }
        }

        private async Task<JsonObject> RunSearchEventsAsync(IDictionary input)
        {
            string status = OptionalText(input, "status");
            DateTime? from = OptionalDate(input, "from_date");
            DateTime? to = OptionalDate(input, "to_date");

            ServiceResult<LinkedList<EventModel>> result = await eventService.GetEventsAsync(session, status, from, to)
                .ConfigureAwait(false);
            if (!result.GetIsSuccess()) { return Error(result.GetMessage()); }

            EventCollector collector = new EventCollector(MaxEventsReturned);
            result.GetValue().ForEach(collector.Add);

            JsonObject output = new JsonObject();
            output["total_found"] = collector.GetTotal();
            output["events"] = collector.GetItems();
            if (collector.GetTotal() > MaxEventsReturned)
            {
                output["note"] = "Only the first " + MaxEventsReturned + " events are shown. Narrow the filters.";
            }
            return output;
        }

        private async Task<JsonObject> RunCheckVenueAsync(IDictionary input)
        {
            ServiceResult<VenueAvailability> result = await recommendations.CheckVenueAvailabilityAsync(session,
                RequiredInt(input, "venue_id"), RequiredDate(input, "date"), RequiredInt(input, "guest_count"))
                .ConfigureAwait(false);
            if (!result.GetIsSuccess()) { return Error(result.GetMessage()); }

            JsonObject output = new JsonObject();
            output["venue"] = DescribeVenue(result.GetValue());
            return output;
        }

        private async Task<JsonObject> RunFindVenuesAsync(IDictionary input)
        {
            ServiceResult<VenueAvailability[]> result = await recommendations.FindSuitableVenuesAsync(session,
                RequiredDate(input, "date"), RequiredInt(input, "guest_count")).ConfigureAwait(false);
            if (!result.GetIsSuccess()) { return Error(result.GetMessage()); }

            VenueAvailability[] venues = result.GetValue();
            object[] list = new object[venues.Length];
            for (int i = 0; i < venues.Length; i++)
            {
                list[i] = DescribeVenue(venues[i]);
            }

            JsonObject output = new JsonObject();
            output["suitable_venues"] = list;
            if (venues.Length == 0)
            {
                output["note"] = "No active venue is free with enough capacity on this date.";
            }
            return output;
        }

        private async Task<JsonObject> RunRecommendStaffAsync()
        {
            ServiceResult<StaffWorkload[]> result = await recommendations.GetStaffWorkloadsAsync(session).ConfigureAwait(false);
            if (!result.GetIsSuccess()) { return Error(result.GetMessage()); }

            StaffWorkload[] staff = result.GetValue();
            object[] list = new object[staff.Length];
            for (int i = 0; i < staff.Length; i++)
            {
                // Only ID, name, role and workload: no email, lockout or password data
                JsonObject item = new JsonObject();
                item["staff_id"] = staff[i].GetStaffId();
                item["name"] = staff[i].GetStaffName();
                item["role"] = staff[i].GetStaff().GetRole();
                item["ongoing_events"] = staff[i].GetOngoingEvents();
                item["enquiries"] = staff[i].GetEnquiryEvents();
                item["confirmed"] = staff[i].GetConfirmedEvents();
                list[i] = item;
            }

            JsonObject output = new JsonObject();
            output["staff_by_workload"] = list;
            return output;
        }

        // Compares the details with the business rules, then stores them as a pending 
        private JsonObject RunPrepareEnquiry(IDictionary input)
        {
            string eventType = OptionalText(input, "event_type");
            string otherType = CommonRules.NormaliseOtherDescription(eventType, OptionalText(input, "other_event_type"));
            string eventName = CommonRules.NormaliseName(OptionalText(input, "event_name"));
            string description = CommonRules.NormaliseOptionalText(OptionalText(input, "description"));
            int guests = RequiredInt(input, "guest_count");

            ServiceResult<bool> check = EventRules.ValidateEventDetails(eventName, eventType, otherType, description, guests);
            if (!check.GetIsSuccess()) { return Error(check.GetMessage()); }

            pending = new PendingEnquiry(RequiredInt(input, "client_id"), RequiredInt(input, "venue_id"),
                RequiredInt(input, "staff_id"), eventName, eventType, otherType, description,
                RequiredDate(input, "date"), guests);

            JsonObject output = new JsonObject();
            output["status"] = "awaiting_user_confirmation";
            output["summary"] = pending.Describe();
            output["note"] = "Nothing has been saved. Ask the user to press Confirm in the application to create it.";
            return output;
        }

        // Helpers 

        private static JsonObject DescribeVenue(VenueAvailability availability)
        {
            JsonObject item = new JsonObject();
            item["venue_id"] = availability.GetVenue().GetVenueId();
            item["name"] = availability.GetVenue().GetName();
            item["location"] = availability.GetVenue().GetLocation();
            item["capacity"] = availability.GetVenue().GetCapacity();
            item["date"] = availability.GetDate().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            item["booked"] = availability.GetIsBooked();
            item["has_enquiry"] = availability.GetHasEnquiry();
            item["available"] = availability.GetIsAvailable();
            item["enough_capacity"] = availability.GetHasCapacity();
            return item;
        }

        internal static JsonObject DescribeEvent(EventModel model)
        {
            JsonObject item = new JsonObject();
            item["event_id"] = model.GetEventId();
            item["name"] = model.GetEventName();
            item["type"] = model.GetEventType();
            item["date"] = model.GetEventDate().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            item["status"] = model.GetStatus();
            item["guests"] = model.GetGuestCount();
            item["venue_id"] = model.GetVenueId();
            item["client_id"] = model.GetClientId();
            item["staff_id"] = model.GetStaffId();
            return item;
        }

        private static JsonObject Tool(string name, string description, JsonObject properties, string[] required)
        {
            JsonObject schema = new JsonObject();
            schema["type"] = "object";
            schema["properties"] = properties;
            schema["required"] = required;

            JsonObject tool = new JsonObject();
            tool["name"] = name;
            tool["description"] = description;
            tool["input_schema"] = schema;
            return tool;
        }

        // Pairs of name, schema 
        private static JsonObject Properties(params object[] pairs)
        {
            JsonObject properties = new JsonObject();
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                properties[(string)pairs[i]] = pairs[i + 1];
            }
            return properties;
        }

        private static JsonObject Text(string description)
        {
            JsonObject schema = new JsonObject();
            schema["type"] = "string";
            schema["description"] = description;
            return schema;
        }

        private static JsonObject Number(string description)
        {
            JsonObject schema = new JsonObject();
            schema["type"] = "integer";
            schema["description"] = description;
            return schema;
        }

        internal static JsonObject Error(string message)
        {
            JsonObject output = new JsonObject();
            output["error"] = message;
            return output;
        }

        private static string OptionalText(IDictionary input, string key)
        {
            if (input == null || !input.Contains(key) || input[key] == null)
            {
                return null;
            }
            return Convert.ToString(input[key], CultureInfo.InvariantCulture);
        }

        private static int RequiredInt(IDictionary input, string key)
        {
            if (input == null || !input.Contains(key) || input[key] == null)
            {
                throw new FormatException(key);
            }
            return Convert.ToInt32(input[key], CultureInfo.InvariantCulture);
        }

        private static DateTime RequiredDate(IDictionary input, string key)
        {
            DateTime? date = OptionalDate(input, key);
            if (!date.HasValue)
            {
                throw new FormatException(key);
            }
            return date.Value;
        }

        private static DateTime? OptionalDate(IDictionary input, string key)
        {
            string text = OptionalText(input, key);
            if (text == null || text.Trim().Length == 0)
            {
                return null;
            }

            DateTime date;
            if (!DateTime.TryParseExact(text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                throw new FormatException(key);
            }
            return date;
        }

        // Collects up to a limit of events from a LinkedList 
        private class EventCollector
        {
            private readonly object[] items;
            private int total;
            private int stored;

            public EventCollector(int limit)
            {
                items = new object[limit];
            }

            public void Add(EventModel model)
            {
                total++;
                if (stored < items.Length)
                {
                    items[stored] = DescribeEvent(model);
                    stored++;
                }
            }

            public int GetTotal()
            {
                return total;
            }

            public object[] GetItems()
            {
                object[] result = new object[stored];
                for (int i = 0; i < stored; i++)
                {
                    result[i] = items[i];
                }
                return result;
            }
        }
    }
}
