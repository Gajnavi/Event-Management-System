using EventManagementSystem.Services;

namespace EventManagementSystem.Agent
{
   
    internal class VenueRecommendation
    {
        private readonly VenueAvailability availability;
        private readonly bool isBestFit;
        private readonly int aiRank;
        private readonly string reason;

        public VenueRecommendation(VenueAvailability availability, bool isBestFit, int aiRank, string reason)
        {
            this.availability = availability;
            this.isBestFit = isBestFit;
            this.aiRank = aiRank;
            this.reason = reason ?? "";
        }

        public VenueAvailability GetAvailability()
        {
            return availability;
        }

        public int GetVenueId()
        {
            return availability.GetVenue().GetVenueId();
        }

        // best-fit recommendation 
        public bool GetIsBestFit()
        {
            return isBestFit;
        }

        public int GetAiRank()
        {
            return aiRank;
        }

        
        public string GetReason()
        {
            return reason;
        }

       
        public static VenueRecommendation[] FromSuitable(VenueAvailability[] suitable)
        {
            VenueRecommendation[] result = new VenueRecommendation[suitable.Length];
            for (int i = 0; i < suitable.Length; i++)
            {
                result[i] = new VenueRecommendation(suitable[i], i == 0, 0, "");
            }
            return result;
        }
    }
}
