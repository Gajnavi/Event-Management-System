using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Agent;
    using EventManagementSystem.Services;
    using static EventManagementSystem.Tests.V08TestHelpers;

    // AI Venue Advisor tests (15). No database, no internet: a fake AI gives the replies.
    [TestClass]
    public class VenueAdvisorTests
    {
        // Three suitable venues, smallest first (the app's own best fit is Garden Hall)
        private static VenueAvailability[] ThreeVenues()
        {
            return new VenueAvailability[]
            {
                Free(2, "Garden Hall", 120),
                Free(3, "Conference Centre A", 150),
                Free(1, "Lagoon Pavilion", 200)
            };
        }

        private static string Picks(string json)
        {
            return TextReply("{\"recommendations\":[" + json + "]}");
        }

        // VA01: no venues to rank -> success with an empty list, and the AI is not called at all
        [TestMethod]
        public async Task VA01_NoVenues_NoAiCall()
        {
            FakeClaudeClient ai = new FakeClaudeClient();

            ServiceResult<VenueRecommendation[]> result =
                await new ClaudeVenueAdvisor(ai).RecommendAsync(new VenueAvailability[0], "Wedding", null);

            Assert.IsTrue(result.GetIsSuccess());
            Assert.AreEqual(0, result.GetValue().Length);
            Assert.AreEqual(0, ai.Requests.Count);
        }

        // VA02: null list -> ValidationFailed
        [TestMethod]
        public async Task VA02_NullList_ValidationFailed()
        {
            ServiceResult<VenueRecommendation[]> result =
                await new ClaudeVenueAdvisor(new FakeClaudeClient()).RecommendAsync(null, "Wedding", null);

            Assert.AreEqual(ServiceErrorCodes.ValidationFailed, result.GetErrorCode());
        }

        // VA03: no API key -> clear "not configured" message, and nothing is sent
        [TestMethod]
        public async Task VA03_NoKey_NotConfigured_NothingSent()
        {
            FakeClaudeClient ai = new FakeClaudeClient { Credentials = false };

            ServiceResult<VenueRecommendation[]> result =
                await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Wedding", null);

            Assert.IsFalse(result.GetIsSuccess());
            StringAssert.Contains(result.GetMessage(), "not configured");
            Assert.AreEqual(0, ai.Requests.Count);
        }

        // VA04: a good reply -> AI ranks and reasons are attached, every venue still listed
        [TestMethod]
        public async Task VA04_GoodReply_RanksAndReasons()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(Picks(
                "{\"venue_id\":1,\"VenueName\":\"Lagoon Pavilion\",\"Reason\":\"Sea view for a wedding.\"},"
                + "{\"venue_id\":2,\"VenueName\":\"Garden Hall\",\"Reason\":\"Right size.\"}"));

            VenueRecommendation[] list =
                (await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Wedding", null)).GetValue();

            Assert.AreEqual(3, list.Length);
            Assert.AreEqual(1, list[2].GetAiRank());          // Lagoon Pavilion was the AI's first pick
            Assert.AreEqual("Sea view for a wedding.", list[2].GetReason());
            Assert.AreEqual(2, list[0].GetAiRank());
            Assert.AreEqual(0, list[1].GetAiRank());          // not picked by the AI
        }

        // VA05: the app's best fit stays the smallest suitable venue, whatever the AI says
        [TestMethod]
        public async Task VA05_BestFit_NotChangedByAi()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(Picks("{\"venue_id\":1,\"Reason\":\"Nice.\"}"));

            VenueRecommendation[] list =
                (await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Wedding", null)).GetValue();

            Assert.IsTrue(list[0].GetIsBestFit());
            Assert.AreEqual(2, list[0].GetVenueId());
            Assert.IsFalse(list[2].GetIsBestFit());
        }

        // VA06: the AI makes up a venue ID that is not in the list -> ignored
        [TestMethod]
        public async Task VA06_MadeUpVenue_Ignored()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(Picks(
                "{\"venue_id\":99,\"VenueName\":\"Fake Palace\",\"Reason\":\"Huge.\"},"
                + "{\"venue_id\":3,\"Reason\":\"Good.\"}"));

            VenueRecommendation[] list =
                (await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Seminar", null)).GetValue();

            Assert.AreEqual(3, list.Length);                 // nothing was added
            Assert.AreEqual(1, list[1].GetAiRank());          // venue 3 gets rank 1, not 2
        }

        // VA07: the AI names the same venue twice -> counted once
        [TestMethod]
        public async Task VA07_SameVenueTwice_CountedOnce()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(Picks(
                "{\"venue_id\":2,\"Reason\":\"A\"},{\"venue_id\":2,\"Reason\":\"B\"},{\"venue_id\":3,\"Reason\":\"C\"}"));

            VenueRecommendation[] list =
                (await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Seminar", null)).GetValue();

            Assert.AreEqual(1, list[0].GetAiRank());
            Assert.AreEqual("A", list[0].GetReason());
            Assert.AreEqual(2, list[1].GetAiRank());
        }

        // VA08: no ID given -> matched by name, even written like "2. Garden Hall | Moka"
        [TestMethod]
        public async Task VA08_MatchByName()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(Picks(
                "{\"VenueName\":\"2. garden hall | Moka\",\"Reason\":\"Cosy.\"}"));

            VenueRecommendation[] list =
                (await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Birthday", null)).GetValue();

            Assert.AreEqual(1, list[0].GetAiRank());
        }

        // VA09: reply wrapped in ```json ... ``` -> still read correctly
        [TestMethod]
        public async Task VA09_CodeFencedReply_Read()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(TextReply(
                "```json\n{\"recommendations\":[{\"venue_id\":3,\"Reason\":\"Ok.\"}]}\n```"));

            VenueRecommendation[] list =
                (await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Seminar", null)).GetValue();

            Assert.AreEqual(1, list[1].GetAiRank());
        }

        // VA10: the AI refuses -> failure that says the best-fit list is still shown
        [TestMethod]
        public async Task VA10_Refusal_Respected()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(TextReply("", "refusal"));

            ServiceResult<VenueRecommendation[]> result =
                await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Wedding", null);

            Assert.AreEqual(ServiceErrorCodes.ValidationFailed, result.GetErrorCode());
            StringAssert.Contains(result.GetMessage(), "declined");
        }

        // VA11: the AI replies with nonsense -> "unreadable reply", no crash
        [TestMethod]
        public async Task VA11_JunkReply_Unreadable()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(TextReply("I think the garden one is nice!"));

            ServiceResult<VenueRecommendation[]> result =
                await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Wedding", null);

            Assert.IsFalse(result.GetIsSuccess());
            StringAssert.Contains(result.GetMessage(), "unreadable");
        }

        // VA12: no internet / server error -> "could not be reached", no crash
        [TestMethod]
        public async Task VA12_NetworkError_Handled()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(new HttpRequestException("HTTP 500"));

            ServiceResult<VenueRecommendation[]> result =
                await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Wedding", null);

            Assert.AreEqual(ServiceErrorCodes.DatabaseError, result.GetErrorCode());
            StringAssert.Contains(result.GetMessage(), "could not be reached");
        }

        // VA13: the AI takes too long -> "did not answer in time", no crash
        [TestMethod]
        public async Task VA13_Timeout_Handled()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(new TaskCanceledException());

            ServiceResult<VenueRecommendation[]> result =
                await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Wedding", null);

            StringAssert.Contains(result.GetMessage(), "did not answer in time");
        }

        // VA14: at most 5 venues get an AI rank, and a very long reason is cut to 300 characters + "..."
        [TestMethod]
        public async Task VA14_MaxFiveRanks_LongReasonCut()
        {
            VenueAvailability[] seven = new VenueAvailability[7];
            string picks = "";
            for (int i = 0; i < 7; i++)
            {
                seven[i] = Free(i + 1, "Hall " + (i + 1), 100 + i);
                picks += (i > 0 ? "," : "") + "{\"venue_id\":" + (i + 1) + ",\"Reason\":\"" + new string('x', 400) + "\"}";
            }
            FakeClaudeClient ai = new FakeClaudeClient().Then(Picks(picks));

            VenueRecommendation[] list = (await new ClaudeVenueAdvisor(ai).RecommendAsync(seven, "Seminar", null)).GetValue();

            Assert.AreEqual(5, list[4].GetAiRank());
            Assert.AreEqual(0, list[5].GetAiRank());
            Assert.AreEqual(303, list[0].GetReason().Length);
            Assert.IsTrue(list[0].GetReason().EndsWith("..."));
        }

        // VA15: what is sent to the AI -> only the real venue names, and the typed preferences tidied (extra spaces removed) and cut to 300 characters
        [TestMethod]
        public async Task VA15_Request_OnlyRealVenues_PreferencesCleaned()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(Picks("{\"venue_id\":2,\"Reason\":\"Ok.\"}"));

            await new ClaudeVenueAdvisor(ai).RecommendAsync(ThreeVenues(), "Wedding",
                "near   the    sea " + new string('z', 500));

            string sent = ai.Requests[0];
            StringAssert.Contains(sent, "Garden Hall");
            StringAssert.Contains(sent, "Lagoon Pavilion");
            StringAssert.Contains(sent, "near the sea");
            Assert.IsFalse(sent.Contains(new string('z', 290)), "Preferences were not cut to 300 characters.");
        }
    }
}

