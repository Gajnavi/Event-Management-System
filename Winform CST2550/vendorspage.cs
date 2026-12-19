using System.Drawing;
using System.Threading.Tasks;
using EventManagementSystem.Services;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // List of vendors (caterers, photographers, DJs ...). Every role can manage vendors.
    // Vendors are never deleted (a database trigger blocks it): they are deactivated instead,
    // which is refused while an Enquiry or Confirmed event still uses them.
    internal class VendorsPage : ListPage
    {
        private Button btnActive;

        public VendorsPage(bool isAdmin, Size size)
            : base("Vendors", "Suppliers you book for events.", "+ Add Vendor",
                   "Search vendors...", isAdmin, size)
        {
            btnDelete.Visible = false;
            btnActive = AddActionButton("Deactivate", ToggleActive);
        }

        protected override void UpdateButtons()
        {
            base.UpdateButtons();
            if (btnActive == null) { return; } // still being built
            VendorItem vendor = AppData.FindVendor(SelectedId);
            Ui.SetUsable(btnActive, vendor != null);
            btnActive.Text = vendor != null && !vendor.IsActive ? "Reactivate" : "Deactivate";
        }

        private async void ToggleActive()
        {
            VendorItem vendor = AppData.FindVendor(SelectedId);
            if (vendor == null) { return; }

            btnActive.Enabled = false;
            try
            {
                ServiceResult<bool> result = vendor.IsActive
                    ? await Backend.Vendors.DeactivateVendorAsync(Session.Current, vendor.VendorId)
                    : await Backend.Vendors.ReactivateVendorAsync(Session.Current, vendor.VendorId);
                if (await AfterBackendCall(result, "Vendors"))
                {
                    Toast.Show(this, vendor.CompanyName + (vendor.IsActive ? " deactivated" : " reactivated"));
                }
            }
            finally
            {
                btnActive.Enabled = true;
            }
        }

        protected override void DefineColumns(DataGridView grid)
        {
            grid.Columns.Add("Company", "Company");
            grid.Columns.Add("Service", "Service");
            grid.Columns.Add("Contact", "Contact");
            grid.Columns.Add("Phone", "Phone");
            grid.Columns.Add("Email", "Email");
            grid.Columns.Add("Status", "Status");
            grid.Columns["Company"].FillWeight = 130;
            grid.Columns["Email"].FillWeight = 140;
        }

        protected override void FillRows()
        {
            // Loaded from VendorService (AppData.ReloadAsync)
            foreach (VendorItem v in AppData.Vendors)
            {
                string service = v.ServiceType == "Other" && !string.IsNullOrEmpty(v.ServiceDescription)
                    ? v.ServiceDescription : v.ServiceType;
                AddRow(v.VendorId, v.CompanyName, service, v.ContactName, v.Phone, v.Email,
                    v.IsActive ? "Active" : "Inactive");
            }
        }

        protected override void AddClicked()
        {
            using (VendorEditForm form = new VendorEditForm(null))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            RefreshList();
            Toast.Show(this, "Vendor added");
        }

        protected override void EditItem(int id)
        {
            using (VendorEditForm form = new VendorEditForm(AppData.FindVendor(id)))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            RefreshList();
            Toast.Show(this, "Vendor saved");
        }

        protected override Task<string> DeleteItemAsync(int id)
        {
            return Task.FromResult("Vendors cannot be deleted. Deactivate the vendor instead.");
        }

        protected override string ItemName(int id)
        {
            return AppData.FindVendor(id).CompanyName;
        }
    }
}
