using System.Collections.Generic;
using System.Threading.Tasks;
using EventManagementSystem.Security;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
  
    internal static class Recommendations
    {
        
        public static async Task<string> LoadStaffLoadsAsync(List<StaffLoadItem> into)
        {
            UserSession owner = Session.Current;
            into.Clear();
            if (owner == null) { return "You have been signed out."; }

            ServiceResult<StaffWorkload[]> result;
            try
            {
                result = await Backend.Recommendations.GetStaffWorkloadsAsync(owner);
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Trace.WriteLine(ex.ToString());
                return Backend.UnreachableMessage(ex);
            }

            if (owner != Session.Current) { return "You have been signed out."; }
            string problem = Backend.Problem(result);
            if (problem != null) { return problem; }

            StaffWorkload[] workloads = result.GetValue();
            for (int i = 0; i < workloads.Length; i++)
            {
                StaffLoadItem item = new StaffLoadItem();
                item.StaffId = workloads[i].GetStaffId();
                item.StaffName = workloads[i].GetStaffName();
                item.Role = workloads[i].GetStaff().GetRole();
                item.Enquiries = workloads[i].GetEnquiryEvents();
                item.Confirmed = workloads[i].GetConfirmedEvents();
                item.IsRecommended = i == 0;   
                into.Add(item);
            }
            return null;
        }

        //  recommended staff member 
        public static StaffLoadItem FindRecommended(List<StaffLoadItem> loads)
        {
            foreach (StaffLoadItem load in loads) { if (load.IsRecommended) { return load; } }
            return null;
        }

        public static StaffLoadItem Find(List<StaffLoadItem> loads, int staffId)
        {
            foreach (StaffLoadItem load in loads) { if (load.StaffId == staffId) { return load; } }
            return null;
        }
    }
}
