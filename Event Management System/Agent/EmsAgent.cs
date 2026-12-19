using System;
using System.Collections;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using EventManagementSystem.Services;
using JsonObject = System.Collections.Generic.Dictionary<string, object>;

namespace EventManagementSystem.Agent
{
    
    internal class EmsAgent
    {
        private const int MaxToolRounds = 8;
        private const int MaxQuestionLength = 1000;

        private const string SystemPrompt =
            "You are the assistant inside an event management system in Mauritius. "
            + "Answer only from the results of your tools; never invent events, venues, staff or clients. "
            + "If a tool returns an error, explain it plainly. Dates use yyyy-MM-dd. "
            + "CreateEventEnquiry only prepares an enquiry: tell the user to review it and press Confirm, "
            + "and never claim it was saved. You cannot change or delete records.";

        private readonly AgentTools tools;
        private readonly ClaudeClient client;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();
        private object[] history = new object[0];

        public EmsAgent(AgentTools tools) : this(tools, new ClaudeClient())
        {
        }

        public EmsAgent(AgentTools tools, ClaudeClient client)
        {
            this.tools = tools;
            this.client = client;
            json.MaxJsonLength = int.MaxValue;
        }

        public AgentTools GetTools()
        {
            return tools;
        }

        // True when an API credential is available in the environment
        public static bool IsConfigured()
        {
            return ClaudeClient.IsConfigured();
        }

        // New conversation
        public void Reset()
        {
            history = new object[0];
            tools.CancelPendingEnquiry();
        }

        // Send one user message and return Claude's final text answer
        public async Task<ServiceResult<string>> AskAsync(string userMessage)
        {
            if (string.IsNullOrWhiteSpace(userMessage))
            {
                return ServiceResult<string>.Failure(ServiceErrorCodes.ValidationFailed, "Please type a question.");
            }
            if (userMessage.Trim().Length > MaxQuestionLength)
            {
                return ServiceResult<string>.Failure(ServiceErrorCodes.ValidationFailed,
                    "Please keep the question under " + MaxQuestionLength + " characters.");
            }

            int historyBefore = history.Length;
            history = Append(history, Message("user", userMessage.Trim()));

            for (int round = 0; round < MaxToolRounds; round++)
            {
                IDictionary response;
                try
                {
                    string responseText = await PostAsync(json.Serialize(BuildRequest())).ConfigureAwait(false);
                    response = (IDictionary)json.DeserializeObject(responseText);
                }
                catch (HttpRequestException ex)
                {
                    return ServiceResult<string>.Failure(ServiceErrorCodes.DatabaseError, "The AI service could not be reached: " + ex.Message);
                }
                catch (InvalidOperationException ex)
                {
                    return ServiceResult<string>.Failure(ServiceErrorCodes.ValidationFailed, ex.Message);
                }
                catch (ArgumentException)
                {
                    return ServiceResult<string>.Failure(ServiceErrorCodes.DatabaseError, "The AI service returned an unreadable reply.");
                }

                string stopReason = response["stop_reason"] as string;
                object[] content = ToArray(response["content"]);

                // Keep the assistant turn exactly as received 
                JsonObject assistant = new JsonObject();
                assistant["role"] = "assistant";
                assistant["content"] = content;
                history = Append(history, assistant);

               
                // The declined exchange is removed so the next question starts from the earlier conversation
                if (stopReason == "refusal")
                {
                    history = Truncate(history, historyBefore);
                    return ServiceResult<string>.Failure(ServiceErrorCodes.ValidationFailed,
                        "The AI assistant declined this request. Please rephrase it or use the normal screens.");
                }

                if (stopReason != "tool_use")
                {
                    string answer = ExtractText(content);
                    if (answer.Length == 0)
                    {
                        history = Truncate(history, historyBefore);
                        return ServiceResult<string>.Failure(ServiceErrorCodes.ValidationFailed,
                            "The assistant did not produce an answer. Please ask again more briefly.");
                    }
                    return ServiceResult<string>.Success(answer);
                }

                // Run every requested tool and return all results in one user message
                object[] results = new object[0];
                for (int i = 0; i < content.Length; i++)
                {
                    IDictionary block = content[i] as IDictionary;
                    if (block == null || (block["type"] as string) != "tool_use")
                    {
                        continue;
                    }

                    JsonObject output = await tools.ExecuteAsync(block["name"] as string, block["input"] as IDictionary)
                        .ConfigureAwait(false);

                    JsonObject result = new JsonObject();
                    result["type"] = "tool_result";
                    result["tool_use_id"] = block["id"];
                    result["content"] = json.Serialize(output);
                    if (output.ContainsKey("error"))
                    {
                        result["is_error"] = true;
                    }
                    results = Append(results, result);
                }

                JsonObject toolMessage = new JsonObject();
                toolMessage["role"] = "user";
                toolMessage["content"] = results;
                history = Append(history, toolMessage);
            }

            return ServiceResult<string>.Failure(ServiceErrorCodes.ValidationFailed,
                "The assistant needed too many steps. Please ask a more specific question.");
        }

        //  HTTP calls through the shared ClaudeClient
        protected virtual Task<string> PostAsync(string requestJson)
        {
            return client.PostAsync(requestJson);
        }

        private JsonObject BuildRequest()
        {
            JsonObject outputConfig = new JsonObject();
            outputConfig["effort"] = "medium";

            JsonObject request = new JsonObject();
            request["model"] = ClaudeClient.GetModel();
            request["max_tokens"] = 8000;
            request["system"] = SystemPrompt + " Today in Mauritius is "
                + new Clock().GetMauritiusToday().ToString("yyyy-MM-dd") + ".";
            request["tools"] = tools.GetDefinitions();
            request["messages"] = history;
            request["output_config"] = outputConfig;
            return request;
        }

        private static JsonObject Message(string role, string text)
        {
            JsonObject message = new JsonObject();
            message["role"] = role;
            message["content"] = text;
            return message;
        }

        private static string ExtractText(object[] content)
        {
            StringBuilder text = new StringBuilder();
            for (int i = 0; i < content.Length; i++)
            {
                IDictionary block = content[i] as IDictionary;
                if (block != null && (block["type"] as string) == "text")
                {
                    text.Append(block["text"] as string);
                }
            }
            return text.ToString().Trim();
        }

        private static object[] ToArray(object value)
        {
            ArrayList list = value as ArrayList;
            if (list != null)
            {
                return list.ToArray();
            }
            object[] array = value as object[];
            return array ?? new object[0];
        }

        // Keeps only the first 'length' entries
        private static object[] Truncate(object[] items, int length)
        {
            object[] shorter = new object[length];
            for (int i = 0; i < length; i++)
            {
                shorter[i] = items[i];
            }
            return shorter;
        }

        // Arrays are grown by copying 
        private static object[] Append(object[] items, object item)
        {
            object[] bigger = new object[items.Length + 1];
            for (int i = 0; i < items.Length; i++)
            {
                bigger[i] = items[i];
            }
            bigger[items.Length] = item;
            return bigger;
        }
    }
}
