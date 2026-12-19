using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Agent;
    using EventManagementSystem.Repositories;
    using EventManagementSystem.Services;

    // A pretend AI connection. It never goes on the internet.
    internal class FakeClaudeClient : ClaudeClient
    {
        private readonly Queue<object> replies = new Queue<object>();
        public readonly List<string> Requests = new List<string>();
        public bool Credentials = true;

        public override bool HasCredentials()
        {
            return Credentials;
        }

        // Queue a reply (a JSON string) or an error (an Exception) for the next call.
        public FakeClaudeClient Then(object replyOrError)
        {
            replies.Enqueue(replyOrError);
            return this;
        }

        public override Task<string> PostAsync(string requestJson)
        {
            Requests.Add(requestJson);
            if (replies.Count == 0)
            {
                throw new InvalidOperationException("The fake AI has no more replies.");
            }

            object next = replies.Dequeue();
            Exception error = next as Exception;
            if (error != null)
            {
                throw error;
            }
            return Task.FromResult((string)next);
        }
    }

    // Helpers for the v0.8 tests.
    internal static class V08TestHelpers
    {
        // Puts text safely inside JSON quotes.
        public static string Json(string text)
        {
            StringBuilder sb = new StringBuilder("\"");
            foreach (char c in text)
            {
                if (c == '"') { sb.Append("\\\""); }
                else if (c == '\\') { sb.Append("\\\\"); }
                else if (c == '\n') { sb.Append("\\n"); }
                else { sb.Append(c); }
            }
            return sb.Append('"').ToString();
        }

        // An AI reply that contains plain text, the way the real API sends it.
        public static string TextReply(string text, string stopReason = "end_turn")
        {
            return "{\"stop_reason\":" + Json(stopReason) + ",\"content\":[{\"type\":\"text\",\"text\":" + Json(text) + "}]}";
        }

        // An AI reply that asks the app to run one tool.
        public static string ToolReply(string id, string toolName, string inputJson)
        {
            return "{\"stop_reason\":\"tool_use\",\"content\":[{\"type\":\"tool_use\",\"id\":" + Json(id)
                + ",\"name\":" + Json(toolName) + ",\"input\":" + inputJson + "}]}";
        }

        // A venue that exists only in memory (no database).
        public static VenueModel Venue(int id, string name, int capacity, bool active = true)
        {
            return new VenueModel(id, name, "Port Louis", capacity, active);
        }

        // A venue's availability for 100 guests on a future day.
        public static VenueAvailability Free(int id, string name, int capacity)
        {
            return new VenueAvailability(Venue(id, name, capacity), new DateTime(2030, 1, 15), 100, false, false);
        }

        // A random day 2 to 20 years ahead, so database tests don't trip over each other.
        public static DateTime FutureDay()
        {
            return DateTime.Today.AddDays(730 + new Random(Guid.NewGuid().GetHashCode()).Next(0, 6000));
        }

        // Saves a new active venue in the database and returns its ID.
        public static int NewVenue(int capacity)
        {
            VenueModel venue = new VenueRepository().InsertVenue(
                new VenueModel(DbTestHelpers.Unique("Venue "), "Test Town", capacity));
            return venue.GetVenueId();
        }

        // Saves a new active staff member in the database and returns their ID.
        public static int NewStaff()
        {
            string username = DbTestHelpers.Unique("t");
            StaffModel staff = new StaffRepository().InsertStaff(
                new StaffModel("Test Coordinator", "Coordinator", username + "@ems.mu", username, "not-a-real-hash"));
            return staff.GetStaffId();
        }

        // Saves an event straight into the database with the status we want (client 1 is from the seed data).
        public static int NewEvent(int staffId, int venueId, DateTime date, string status)
        {
            EventModel ev = new EventModel(1, staffId, venueId, DbTestHelpers.Unique("Event "), "Birthday",
                null, null, date, 10);
            ev.SetStatus(status);
            return new EventRepository().InsertEvent(ev).GetEventId();
        }
    }
}
