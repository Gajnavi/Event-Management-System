using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace EventManagementSystem.Agent
{
   
    internal class ClaudeClient
    {
        public const string Endpoint = "https://api.anthropic.com/v1/messages";
        public const string ApiVersion = "2023-06-01";
        public const string DefaultModel = "claude-sonnet-5-5";

        // One HttpClient for the whole application 
        private static readonly HttpClient Http = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            HttpClient client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(120);
            return client;
        }

        // True when a credential is available 
        public virtual bool HasCredentials()
        {
            return IsConfigured();
        }

        public static bool IsConfigured()
        {
            return !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY"))
                || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("ANTHROPIC_AUTH_TOKEN"));
        }

        // EMS_AI_MODEL if set, otherwise the verified default model
        public static string GetModel()
        {
            string model = Environment.GetEnvironmentVariable("EMS_AI_MODEL");
            if (string.IsNullOrEmpty(model))
            {
                return DefaultModel;
            }
            return model.Trim();
        }

        // Sends one Messages API request and returns the response body.
        
        public virtual async Task<string> PostAsync(string requestJson)
        {
            string apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
            string authToken = Environment.GetEnvironmentVariable("ANTHROPIC_AUTH_TOKEN");
            if (string.IsNullOrEmpty(apiKey) && string.IsNullOrEmpty(authToken))
            {
                throw new InvalidOperationException("The AI assistant is not configured. Set ANTHROPIC_API_KEY before starting the application.");
            }

            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;

            using (HttpRequestMessage request = CreateRequest(requestJson, apiKey, authToken))
            using (HttpResponseMessage response = await Http.SendAsync(request).ConfigureAwait(false))
            {
                string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    // status code 
                    throw new HttpRequestException("HTTP " + (int)response.StatusCode);
                }
                return body;
            }
        }

        // Builds the HTTP request 
        internal static HttpRequestMessage CreateRequest(string requestJson, string apiKey, string authToken)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
            if (!string.IsNullOrEmpty(apiKey))
            {
                request.Headers.Add("x-api-key", apiKey);
            }
            else
            {
                request.Headers.Add("Authorization", "Bearer " + authToken);
            }
            request.Headers.Add("anthropic-version", ApiVersion);
            request.Content = new StringContent(requestJson, Encoding.UTF8, "application/json");
            return request;
        }
    }
}
