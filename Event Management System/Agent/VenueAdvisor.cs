using System;
using System.Collections;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using EventManagementSystem.Services;
using JsonObject = System.Collections.Generic.Dictionary<string, object>;

namespace EventManagementSystem.Agent
{
    
    internal interface IVenueRecommendationService
    {
        Task<ServiceResult<VenueRecommendation[]>> RecommendAsync(VenueAvailability[] suitableVenues,
            string eventType, string preferences);
    }

    internal class ClaudeVenueAdvisor : IVenueRecommendationService
    {
        private const int MaxRecommendations = 5;     
        private const int MaxVenuesSent = 20;         // keeps each request small
        private const int MaxPreferencesLength = 300;
        private const int MaxReasonLength = 300;

        private const string SystemPrompt =
            "You are a venue recommendation assistant for an event management system in Mauritius.\n"
            + "Recommend venues ONLY from the provided list. Do NOT invent venues.\n"
            + "Use only the facts given (name, location, capacity, other enquiries on the date); do not invent facilities.\n"
            + "Every listed venue is already confirmed to be active, free on the date and large enough.\n"
            + "Return a JSON object with a \"recommendations\" array of objects, each with \"venue_id\", \"VenueName\" and \"Reason\" (at most 25 words).\n"
            + "Example: {\"recommendations\":[{\"venue_id\":3,\"VenueName\":\"Example Hall\",\"Reason\":\"Fits 120 guests with little unused space.\"}]}\n"
            + "Rank by suitability. Max 5 results. Pure JSON only.";

        private readonly ClaudeClient client;
        private readonly JavaScriptSerializer json = new JavaScriptSerializer();

        public ClaudeVenueAdvisor(ClaudeClient client)
        {
            this.client = client;
            json.MaxJsonLength = int.MaxValue;
        }

        public bool IsConfigured()
        {
            return client.HasCredentials();
        }

        public async Task<ServiceResult<VenueRecommendation[]>> RecommendAsync(VenueAvailability[] suitableVenues,
            string eventType, string preferences)
        {
            if (suitableVenues == null)
            {
                return ServiceResult<VenueRecommendation[]>.Failure(ServiceErrorCodes.ValidationFailed, "There are no venues to advise on.");
            }

            // if there's nothing to rank then no request is sent
            if (suitableVenues.Length == 0)
            {
                return ServiceResult<VenueRecommendation[]>.Success(new VenueRecommendation[0]);
            }

            if (!client.HasCredentials())
            {
                return ServiceResult<VenueRecommendation[]>.Failure(ServiceErrorCodes.ValidationFailed,
                    "The AI advisor is not configured. Set ANTHROPIC_API_KEY before starting the application.");
            }

            string prefs = CleanPreferences(preferences);
            string responseText;
            try
            {
                responseText = await client.PostAsync(json.Serialize(BuildRequest(suitableVenues, eventType, prefs))).ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                return ServiceResult<VenueRecommendation[]>.Failure(ServiceErrorCodes.DatabaseError, "The AI service could not be reached: " + ex.Message);
            }
            catch (TaskCanceledException)
            {
                return ServiceResult<VenueRecommendation[]>.Failure(ServiceErrorCodes.DatabaseError, "The AI service did not answer in time.");
            }
            catch (InvalidOperationException ex)
            {
                return ServiceResult<VenueRecommendation[]>.Failure(ServiceErrorCodes.ValidationFailed, ex.Message);
            }

            IDictionary response;
            try
            {
                response = json.DeserializeObject(responseText) as IDictionary;
            }
            catch (ArgumentException)
            {
                response = null;
            }
            catch (InvalidOperationException)
            {
                response = null;
            }
            if (response == null)
            {
                return ServiceResult<VenueRecommendation[]>.Failure(ServiceErrorCodes.DatabaseError, "The AI advisor returned an unreadable reply.");
            }

            // An explicit refusal is respected 
            if ((response["stop_reason"] as string) == "refusal")
            {
                return ServiceResult<VenueRecommendation[]>.Failure(ServiceErrorCodes.ValidationFailed,
                    "The AI advisor declined this request. The best-fit list is still shown.");
            }

            object[] picks = ParseAiPicks(ExtractText(response["content"]));
            if (picks.Length == 0)
            {
                return ServiceResult<VenueRecommendation[]>.Failure(ServiceErrorCodes.DatabaseError,
                    "The AI advisor returned an unreadable reply. The best-fit list is still shown.");
            }

            return ServiceResult<VenueRecommendation[]>.Success(Merge(suitableVenues, picks));
        }

        //  Request 

        private JsonObject BuildRequest(VenueAvailability[] venues, string eventType, string preferences)
        {
            StringBuilder prompt = new StringBuilder();
            VenueAvailability first = venues[0];
            prompt.Append("Event type: ").Append(string.IsNullOrWhiteSpace(eventType) ? "Not given" : eventType.Trim()).Append('\n');
            prompt.Append("Date: ").Append(first.GetDate().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                  .Append(" | Guests: ").Append(first.GetGuestCount()).Append('\n');
            if (preferences.Length > 0)
            {
                prompt.Append("Preferences: ").Append(preferences).Append('\n');
            }
            prompt.Append("\nAvailable venues:\n");

            int count = Math.Min(venues.Length, MaxVenuesSent);
            for (int i = 0; i < count; i++)
            {
                VenueModel venue = venues[i].GetVenue();
                prompt.Append(i + 1).Append(". [venue_id ").Append(venue.GetVenueId()).Append("] ")
                      .Append(venue.GetName()).Append(" | ").Append(venue.GetLocation())
                      .Append(" | Capacity: ").Append(venue.GetCapacity());
                if (venues[i].GetHasEnquiry())
                {
                    prompt.Append(" | Another enquiry exists on this date (not a booking)");
                }
                prompt.Append('\n');
            }

            JsonObject message = new JsonObject();
            message["role"] = "user";
            message["content"] = prompt.ToString();

            // Low effort keeps the request economical
            JsonObject outputConfig = new JsonObject();
            outputConfig["effort"] = "low";

            JsonObject request = new JsonObject();
            request["model"] = ClaudeClient.GetModel();
            request["max_tokens"] = 4000;
            request["system"] = SystemPrompt;
            request["messages"] = new object[] { message };
            request["output_config"] = outputConfig;
            return request;
        }

        // Preferences are free text typed by staff
        private static string CleanPreferences(string preferences)
        {
            if (string.IsNullOrWhiteSpace(preferences))
            {
                return "";
            }
            string cleaned = Regex.Replace(preferences.Trim(), @"\s+", " ");
            if (cleaned.Length > MaxPreferencesLength)
            {
                cleaned = cleaned.Substring(0, MaxPreferencesLength);
            }
            return cleaned;
        }

        

        // The text blocks of the reply 
        private static string ExtractText(object content)
        {
            object[] blocks = ToArray(content);
            StringBuilder text = new StringBuilder();
            for (int i = 0; i < blocks.Length; i++)
            {
                IDictionary block = blocks[i] as IDictionary;
                if (block != null && (block["type"] as string) == "text")
                {
                    text.Append(block["text"] as string);
                }
            }
            return text.ToString().Trim();
        }

        
        private object[] ParseAiPicks(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText))
            {
                return new object[0];
            }

            string cleaned = Regex.Replace(rawText.Trim(), @"^```(?:json)?\s*|\s*```$", "", RegexOptions.IgnoreCase).Trim();

            object parsed;
            try
            {
                parsed = json.DeserializeObject(cleaned);
            }
            catch (ArgumentException)
            {
                return new object[0];
            }
            catch (InvalidOperationException)
            {
                return new object[0];
            }

            IDictionary dict = parsed as IDictionary;
            if (dict != null)
            {
                object recommendations;
                if (TryGetIgnoreCase(dict, "recommendations", out recommendations) && ToArray(recommendations).Length > 0)
                {
                    return ToArray(recommendations);
                }
                foreach (DictionaryEntry entry in dict)
                {
                    object[] array = ToArray(entry.Value);
                    if (array.Length > 0)
                    {
                        return array;
                    }
                }
                return new object[] { dict };
            }
            return ToArray(parsed);
        }

        
        private static VenueRecommendation[] Merge(VenueAvailability[] venues, object[] picks)
        {
            int[] ranks = new int[venues.Length];
            string[] reasons = new string[venues.Length];
            int nextRank = 1;

            for (int p = 0; p < picks.Length && nextRank <= MaxRecommendations; p++)
            {
                IDictionary pick = picks[p] as IDictionary;
                if (pick == null)
                {
                    continue;
                }

                int index = FindMatchingVenue(venues, pick);
                if (index < 0 || ranks[index] != 0)
                {
                    continue;   // invented venue or the same venue twice
                }

                ranks[index] = nextRank;
                nextRank++;
                object reason;
                reasons[index] = TryGetIgnoreCase(pick, "Reason", out reason) ? CleanReason(reason as string) : "";
            }

            VenueRecommendation[] result = new VenueRecommendation[venues.Length];
            for (int i = 0; i < venues.Length; i++)
            {
                result[i] = new VenueRecommendation(venues[i], i == 0, ranks[i], reasons[i]);
            }
            return result;
        }

        // Match by venue_id first, then by name 
        private static int FindMatchingVenue(VenueAvailability[] venues, IDictionary pick)
        {
            object idValue;
            if (TryGetIgnoreCase(pick, "venue_id", out idValue) || TryGetIgnoreCase(pick, "VenueId", out idValue))
            {
                int id;
                if (idValue != null && int.TryParse(Convert.ToString(idValue, CultureInfo.InvariantCulture), out id))
                {
                    for (int i = 0; i < venues.Length; i++)
                    {
                        if (venues[i].GetVenue().GetVenueId() == id)
                        {
                            return i;
                        }
                    }
                    return -1;   // an ID that is not in the list is never accepted
                }
            }

            object nameValue;
            string rawName = (TryGetIgnoreCase(pick, "VenueName", out nameValue) || TryGetIgnoreCase(pick, "venue_name", out nameValue))
                ? nameValue as string : null;
            if (string.IsNullOrWhiteSpace(rawName))
            {
                return -1;
            }

            string candidate = rawName.Trim();
            string unnumbered = Regex.Replace(candidate, @"^\d+[\.\)]\s*", "").Trim();
            string beforePipe = unnumbered.Split(new char[] { '|' }, 2)[0].Trim();
            for (int i = 0; i < venues.Length; i++)
            {
                string name = venues[i].GetVenue().GetName();
                if (string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, unnumbered, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, beforePipe, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        private static string CleanReason(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                return "";
            }
            string cleaned = Regex.Replace(reason.Trim(), @"\s+", " ");
            if (cleaned.Length > MaxReasonLength)
            {
                cleaned = cleaned.Substring(0, MaxReasonLength).TrimEnd() + "...";
            }
            return cleaned;
        }

        private static bool TryGetIgnoreCase(IDictionary dict, string key, out object value)
        {
            foreach (DictionaryEntry entry in dict)
            {
                if (string.Equals(entry.Key as string, key, StringComparison.OrdinalIgnoreCase))
                {
                    value = entry.Value;
                    return true;
                }
            }
            value = null;
            return false;
        }

        // JavaScriptSerializer returns arrays as objects
        private static object[] ToArray(object value)
        {
            object[] array = value as object[];
            if (array != null)
            {
                return array;
            }
            ArrayList list = value as ArrayList;
            if (list != null)
            {
                return list.ToArray();
            }
            return new object[0];
        }
    }
}
