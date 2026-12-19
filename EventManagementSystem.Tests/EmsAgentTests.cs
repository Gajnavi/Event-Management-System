using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace EventManagementSystem.Tests
{
    using EventManagementSystem.Agent;
    using EventManagementSystem.Services;
    using static EventManagementSystem.Tests.V08TestHelpers;

    // AI Assistant (chat) tests (13). No database, no internet: a fake AI gives the replies.
    // The assistant sends the question, runs any tools the AI asks for, and returns the final answer.
    [TestClass]
    public class EmsAgentTests
    {
        private const string Enquiry = "{\"client_id\":1,\"venue_id\":2,\"staff_id\":3,\"event_name\":\"Party\","
            + "\"event_type\":\"Birthday\",\"date\":\"2030-06-20\",\"guest_count\":40}";

        private static EmsAgent NewAgent(FakeClaudeClient ai)
        {
            return new EmsAgent(new AgentTools(null, null, null), ai);
        }

        // How many chat messages a request carries
        private static int Messages(string request)
        {
            return (request.Length - request.Replace("\"role\":", "").Length) / "\"role\":".Length;
        }

        // AG01: empty question -> "Please type a question", nothing sent
        [TestMethod]
        public async Task AG01_EmptyQuestion_NothingSent()
        {
            FakeClaudeClient ai = new FakeClaudeClient();

            ServiceResult<string> result = await NewAgent(ai).AskAsync("   ");

            Assert.AreEqual(ServiceErrorCodes.ValidationFailed, result.GetErrorCode());
            Assert.AreEqual(0, ai.Requests.Count);
        }

        // AG02: 1,001 characters -> too long, nothing sent (boundary)
        [TestMethod]
        public async Task AG02_QuestionTooLong_Refused()
        {
            FakeClaudeClient ai = new FakeClaudeClient();

            ServiceResult<string> result = await NewAgent(ai).AskAsync(new string('a', 1001));

            Assert.AreEqual(ServiceErrorCodes.ValidationFailed, result.GetErrorCode());
            Assert.AreEqual(0, ai.Requests.Count);
        }

        // AG03: exactly 1,000 characters -> accepted (boundary)
        [TestMethod]
        public async Task AG03_Question1000_Accepted()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(TextReply("ok"));

            ServiceResult<string> result = await NewAgent(ai).AskAsync(new string('a', 1000));

            Assert.IsTrue(result.GetIsSuccess());
        }

        // AG04: a normal answer -> returned to the user
        [TestMethod]
        public async Task AG04_PlainAnswer_Returned()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(TextReply("You have 3 events next week."));

            ServiceResult<string> result = await NewAgent(ai).AskAsync("What's on next week?");

            Assert.AreEqual("You have 3 events next week.", result.GetValue());
        }

        // AG05: AI asks to prepare an enquiry -> tool runs, result goes back to the AI,enquiry waits for Confirm, final answer returned
        [TestMethod]
        public async Task AG05_ToolRound_EnquiryPrepared()
        {
            FakeClaudeClient ai = new FakeClaudeClient()
                .Then(ToolReply("t1", AgentTools.CreateEventEnquiry, Enquiry))
                .Then(TextReply("I prepared it. Please press Confirm."));
            EmsAgent agent = NewAgent(ai);

            ServiceResult<string> result = await agent.AskAsync("Book a birthday for client 1");

            Assert.IsTrue(result.GetIsSuccess());
            Assert.AreEqual(2, ai.Requests.Count);
            StringAssert.Contains(ai.Requests[1], "tool_result");
            StringAssert.Contains(ai.Requests[1], "awaiting_user_confirmation");
            Assert.IsNotNull(agent.GetTools().GetPendingEnquiry());
        }

        // AG06: a tool fails -> the AI is told it is an error (is_error), so it can explain
        [TestMethod]
        public async Task AG06_ToolError_MarkedAsError()
        {
            FakeClaudeClient ai = new FakeClaudeClient()
                .Then(ToolReply("t1", AgentTools.CreateEventEnquiry, Enquiry.Replace("Birthday", "Rave")))
                .Then(TextReply("That event type is not allowed."));

            await NewAgent(ai).AskAsync("Book a rave");

            StringAssert.Contains(ai.Requests[1], "\"is_error\":true");
        }

        // AG07: the AI keeps asking for tools forever -> stops after 8 rounds with a clear message
        [TestMethod]
        public async Task AG07_TooManyRounds_Stops()
        {
            FakeClaudeClient ai = new FakeClaudeClient();
            for (int i = 0; i < 9; i++) { ai.Then(ToolReply("t" + i, "NoSuchTool", "{}")); }

            ServiceResult<string> result = await NewAgent(ai).AskAsync("Loop forever");

            Assert.AreEqual(8, ai.Requests.Count);
            StringAssert.Contains(result.GetMessage(), "too many steps");
        }

        // AG08: AI refuses -> failure, and the refused question is forgotten
        [TestMethod]
        public async Task AG08_Refusal_QuestionForgotten()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(TextReply("", "refusal")).Then(TextReply("Hi"));
            EmsAgent agent = NewAgent(ai);

            ServiceResult<string> refused = await agent.AskAsync("Something not allowed");
            await agent.AskAsync("Hello");

            StringAssert.Contains(refused.GetMessage(), "declined");
            Assert.AreEqual(1, Messages(ai.Requests[1]));    // only "Hello" was sent the second time
        }

        // AG09: the assistant remembers the conversation (question 2 carries question 1 and its answer)
        [TestMethod]
        public async Task AG09_RemembersConversation()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(TextReply("A")).Then(TextReply("B"));
            EmsAgent agent = NewAgent(ai);

            await agent.AskAsync("First");
            await agent.AskAsync("Second");

            Assert.AreEqual(3, Messages(ai.Requests[1]));
        }

        // AG10: New chat (Reset) -> conversation and prepared enquiry are cleared
        [TestMethod]
        public async Task AG10_Reset_ClearsEverything()
        {
            FakeClaudeClient ai = new FakeClaudeClient()
                .Then(ToolReply("t1", AgentTools.CreateEventEnquiry, Enquiry))
                .Then(TextReply("Press Confirm."))
                .Then(TextReply("Hi"));
            EmsAgent agent = NewAgent(ai);
            await agent.AskAsync("Book it");

            agent.Reset();
            await agent.AskAsync("Hello");

            Assert.IsNull(agent.GetTools().GetPendingEnquiry());
            Assert.AreEqual(1, Messages(ai.Requests[2]));
        }

        // AG11: no internet -> "could not be reached", no crash
        [TestMethod]
        public async Task AG11_NetworkError_Handled()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(new HttpRequestException("HTTP 401"));

            ServiceResult<string> result = await NewAgent(ai).AskAsync("Hello");

            StringAssert.Contains(result.GetMessage(), "could not be reached");
        }

        // AG12: the AI sends back an empty answer -> asks the user to try again
        [TestMethod]
        public async Task AG12_EmptyAnswer_Handled()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(TextReply("   "));

            ServiceResult<string> result = await NewAgent(ai).AskAsync("Hello");

            StringAssert.Contains(result.GetMessage(), "did not produce an answer");
        }

        // AG13: the AI takes too long -> the assistant itself does NOT catch it (the error escapes).
        // The chat screen catches it, so the app doesn't crash, but the Venue Advisor handles this and the assistant doesn't.
        [TestMethod]
        public async Task AG13_Timeout_NotHandledInsideAgent()
        {
            FakeClaudeClient ai = new FakeClaudeClient().Then(new TaskCanceledException());

            await AsyncTestHelpers.AssertThrowsAsync<TaskCanceledException>(() => NewAgent(ai).AskAsync("Hello"));
        }
    }
}
