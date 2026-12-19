using System.Drawing;
using System.Threading.Tasks;
using EventManagementSystem.Services;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // List of venues. Every role can manage venues (backend permission ManageVenues).
    //   Deactivate: the venue can't take new bookings (refused while Enquiry/Confirmed events use it)
    //   Delete:     only for a venue that has never been used
    internal class VenuesPage : ListPage
    {
        private Button btnActive;

        public VenuesPage(bool isAdmin, Size size)
            : base("Venues", "Places where events are held.", "+ Add Venue", "Search venues...", isAdmin, size)
        {
            btnActive = AddActionButton("Deactivate", ToggleActive);
        }

        protected override void DefineColumns(DataGridView grid)
        {
            grid.Columns.Add("Name", "Venue");
            grid.Columns.Add("Location", "Location");
            grid.Columns.Add("Capacity", "Capacity");
            grid.Columns.Add("Upcoming", "Upcoming bookings");
            grid.Columns.Add("Status", "Status");
        }

        protected override void FillRows()
        {
            // Loaded from VenueService (AppData.ReloadAsync)
            foreach (VenueItem v in AppData.Venues)
            {
                AddRow(v.VenueId, v.Name, v.Location, v.Capacity + " guests",
                    AppData.CountUpcomingForVenue(v.VenueId), v.IsActive ? "Active" : "Inactive");
            }
        }

        protected override void UpdateButtons()
        {
            base.UpdateButtons();
            if (btnActive == null) { return; } // still being built
            VenueItem venue = AppData.FindVenue(SelectedId);
            Ui.SetUsable(btnActive, venue != null);
            btnActive.Text = venue != null && !venue.IsActive ? "Reactivate" : "Deactivate";
        }

        protected override void AddClicked()
        {
            using (VenueEditForm form = new VenueEditForm(null))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            RefreshList();
            Toast.Show(this, "Venue added");
        }

        protected override void EditItem(int id)
        {
            using (VenueEditForm form = new VenueEditForm(AppData.FindVenue(id)))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            RefreshList();
            Toast.Show(this, "Venue saved");
        }

        // Deactivate / Reactivate. The backend refuses to deactivate a venue that Enquiry or
        // Confirmed events still use, and says why.
        private async void ToggleActive()
        {
            VenueItem venue = AppData.FindVenue(SelectedId);
            if (venue == null) { return; }

            btnActive.Enabled = false;
            try
            {
                ServiceResult<bool> result = venue.IsActive
                    ? await Backend.Venues.DeactivateVenueAsync(Session.Current, venue.VenueId)
                    : await Backend.Venues.ReactivateVenueAsync(Session.Current, venue.VenueId);
                if (await AfterBackendCall(result, "Venues"))
                {
                    Toast.Show(this, venue.Name + (venue.IsActive ? " deactivated" : " reactivated"));
                }
            }
            finally
            {
                btnActive.Enabled = true;
            }
        }

        // Only a venue that has never been used can be deleted (the backend checks)
        protected override async Task<string> DeleteItemAsync(int id)
        {
            ServiceResult<bool> result = await Backend.Venues.DeleteVenueAsync(Session.Current, id);
            return Backend.Problem(result);
        }

        protected override string ItemName(int id)
        {
            return AppData.FindVenue(id).Name;
        }
    }
}
