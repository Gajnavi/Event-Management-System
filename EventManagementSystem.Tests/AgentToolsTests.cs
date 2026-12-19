using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Agent;
    using EventManagementSystem.Services;

    // AI Assistant tool tests (10)

    [TestClass]
    public class AgentToolsTests
    {
        // Tools with no services: fine for every test here, because none of them reach the database
        private static AgentTools NewTools()
        {
            return new AgentTools(null, null, null);
        }

        private static Dictionary<string, object> GoodEnquiry()
        {
            return new Dictionary<string, object>
            {
                { "client_id", 1 }, { "venue_id", 2 }, { "staff_id", 3 },
                { "event_name", "  Anjali's   Birthday " }, { "event_type", "Birthday" },
                { "date", "2030-06-20" }, { "guest_count", 40 }
            };
        }

        // AT01: exactly 5 tools are offered to the AI, with the expected names
        [TestMethod]
        public void AT01_Definitions_FiveTools()
        {
            object[] tools = NewTools().GetDefinitions();
            string names = "";
            foreach (object t in tools) { names += ((Dictionary<string, object>)t)["name"] + ";"; }

            Assert.AreEqual(5, tools.Length);
            Assert.AreEqual("SearchEvents;CheckVenueAvailability;FindSuitableVenues;RecommendStaff;CreateEventEnquiry;", names);
        }

        // AT02: there is no tool to change or delete records
        [TestMethod]
        public void AT02_Definitions_NoEditOrDeleteTool()
        {
            foreach (object t in NewTools().GetDefinitions())
            {
                string name = (string)((Dictionary<string, object>)t)["name"];
                Assert.IsFalse(name.Contains("Delete") || name.Contains("Update") || name.Contains("Cancel"), name);
            }
        }

        // AT03: the AI asks for a tool that doesn't exist -> error message, no crash
        [TestMethod]
        public async Task AT03_UnknownTool_Error()
        {
            Dictionary<string, object> output = await NewTools().ExecuteAsync("DeleteEverything", new Dictionary<string, object>());

            Assert.AreEqual("Unknown tool.", output["error"]);
        }

        // AT04: a valid enquiry -> waiting for the user's Confirm, and the name is tidied
        [TestMethod]
        public async Task AT04_PrepareEnquiry_WaitsForConfirm()
        {
            AgentTools tools = NewTools();

            Dictionary<string, object> output = await tools.ExecuteAsync(AgentTools.CreateEventEnquiry, GoodEnquiry());

            Assert.AreEqual("awaiting_user_confirmation", output["status"]);
            Assert.IsNotNull(tools.GetPendingEnquiry());
            Assert.AreEqual("Anjali's Birthday", tools.GetPendingEnquiry().GetEventName());
            StringAssert.Contains((string)output["note"], "Nothing has been saved");
        }

        // AT05: event type not on the list -> error, nothing prepared
        [TestMethod]
        public async Task AT05_PrepareEnquiry_BadType_Refused()
        {
            AgentTools tools = NewTools();
            Dictionary<string, object> input = GoodEnquiry();
            input["event_type"] = "Rave";

            Dictionary<string, object> output = await tools.ExecuteAsync(AgentTools.CreateEventEnquiry, input);

            Assert.IsTrue(output.ContainsKey("error"));
            Assert.IsNull(tools.GetPendingEnquiry());
        }

        // AT06: negative guests -> error, nothing prepared
        [TestMethod]
        public async Task AT06_PrepareEnquiry_NegativeGuests_Refused()
        {
            AgentTools tools = NewTools();
            Dictionary<string, object> input = GoodEnquiry();
            input["guest_count"] = -5;

            Dictionary<string, object> output = await tools.ExecuteAsync(AgentTools.CreateEventEnquiry, input);

            Assert.IsTrue(output.ContainsKey("error"));
            Assert.IsNull(tools.GetPendingEnquiry());
        }

        // AT07: a required detail missing (no client) -> "wrong format" error, no crash
        [TestMethod]
        public async Task AT07_PrepareEnquiry_MissingField_Error()
        {
            Dictionary<string, object> input = GoodEnquiry();
            input.Remove("client_id");

            Dictionary<string, object> output = await NewTools().ExecuteAsync(AgentTools.CreateEventEnquiry, input);

            Assert.AreEqual("A tool input has the wrong format.", output["error"]);
        }

        // AT08: date not written as yyyy-MM-dd (e.g. 20/06/2030) -> error, no crash
        [TestMethod]
        public async Task AT08_PrepareEnquiry_BadDateFormat_Error()
        {
            Dictionary<string, object> input = GoodEnquiry();
            input["date"] = "20/06/2030";

            Dictionary<string, object> output = await NewTools().ExecuteAsync(AgentTools.CreateEventEnquiry, input);

            Assert.IsTrue(output.ContainsKey("error"));
        }

        // AT09: pressing Confirm when nothing is waiting -> ValidationFailed
        [TestMethod]
        public async Task AT09_Confirm_NothingPending_Refused()
        {
            ServiceResult<int> result = await NewTools().ConfirmPendingEnquiryAsync();

            Assert.AreEqual(ServiceErrorCodes.ValidationFailed, result.GetErrorCode());
        }

        // AT10: Discard -> the prepared enquiry is thrown away
        [TestMethod]
        public async Task AT10_Cancel_ClearsPending()
        {
            AgentTools tools = NewTools();
            await tools.ExecuteAsync(AgentTools.CreateEventEnquiry, GoodEnquiry());

            tools.CancelPendingEnquiry();

            Assert.IsNull(tools.GetPendingEnquiry());
        }
    }
}

