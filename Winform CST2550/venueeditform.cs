using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using EventManagementSystem;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    // Add / edit a venue.
    // Active / inactive is NOT set here: it has its own Deactivate / Reactivate button
    // on the Venues page, like the backend (VenueService.DeactivateVenueAsync).
    internal class VenueEditForm : EditDialog
    {
        private readonly VenueItem existing;

        private TextBox txtName, txtLocation;
        private NumericUpDown numCapacity;

        public VenueEditForm(VenueItem existing)
            : base(existing == null ? "New venue" : "Edit venue",
                   "A place where events can be held.", false)
        {
            this.existing = existing;

            txtName = AddTextBox("Venue name");
            txtLocation = AddTextBox("Location");
            numCapacity = AddNumber("Capacity (maximum guests)", 1, 100000);
            AddNote("Confirmed events at this venue can't have more guests than this.");
            FinishLayout(existing == null ? "Add venue" : "Save");

            txtName.MaxLength = FormRules.MaxNameLength;
            txtLocation.MaxLength = FormRules.MaxNameLength;

            if (existing != null)
            {
                txtName.Text = existing.Name;
                txtLocation.Text = existing.Location;
                numCapacity.Value = existing.Capacity;
            }
            else
            {
                numCapacity.Value = 100;
            }
        }

        protected override async Task<string> ValidateAndSaveAsync()
        {
            // Quick checks for usability. Unique name + location, and not shrinking below a
            // Confirmed event's guests, are checked by the backend (its message is shown).
            string name = FormRules.NormaliseName(txtName.Text);
            string location = FormRules.NormaliseName(txtLocation.Text);
            int capacity = (int)numCapacity.Value;

            string problem = FormRules.RequiredText(name, "Venue name", FormRules.MaxNameLength);
            if (problem == null) { problem = FormRules.RequiredText(location, "Location", FormRules.MaxNameLength); }
            if (problem != null) { return problem; }

            if (existing == null)
            {
                ServiceResult<VenueModel> created = await Backend.Venues.CreateVenueAsync(Session.Current, name, location, capacity);
                return Backend.Problem(created);
            }

            ServiceResult<bool> updated = await Backend.Venues.UpdateVenueAsync(Session.Current, existing.VenueId, name, location, capacity);
            return Backend.Problem(updated);
        }
    }
}
