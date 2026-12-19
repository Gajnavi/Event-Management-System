using System.Threading.Tasks;
using System.Windows.Forms;
using EventManagementSystem;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    // Add / edit a vendor (caterer, photographer, DJ ...).
    // Active / inactive has its own Deactivate / Reactivate button on the Vendors page.
    internal class VendorEditForm : EditDialog
    {
        private readonly VendorItem existing;

        private TextBox txtCompany, txtOther, txtContact, txtPhone, txtEmail;
        private ComboBox cboService;

        public VendorEditForm(VendorItem existing)
            : base(existing == null ? "New vendor" : "Edit vendor",
                   "A supplier the company works with for events.", true)
        {
            this.existing = existing;

            txtCompany = AddTextBox("Company name");
            cboService = AddComboBox("Service type", AppData.ServiceTypes);
            txtOther = AddTextBox("If \"Other\", what service?");
            StartSecondColumn();
            txtContact = AddTextBox("Contact person (optional)");
            txtPhone = AddTextBox("Phone (optional)");
            txtEmail = AddTextBox("Email (optional)");
            FinishLayout(existing == null ? "Add vendor" : "Save");

            txtCompany.MaxLength = FormRules.MaxNameLength;
            txtOther.MaxLength = FormRules.MaxOtherLength;
            txtContact.MaxLength = FormRules.MaxNameLength;
            txtEmail.MaxLength = FormRules.MaxEmailLength;

            cboService.SelectedIndexChanged += (sender, e) => UpdateOtherBox();

            if (existing != null)
            {
                txtCompany.Text = existing.CompanyName;
                cboService.SelectedItem = existing.ServiceType;
                txtOther.Text = existing.ServiceDescription;
                txtContact.Text = existing.ContactName;
                txtPhone.Text = existing.Phone;
                txtEmail.Text = existing.Email;
            }
            else
            {
                cboService.SelectedIndex = 0;
            }
            UpdateOtherBox();
        }

        // The "Other" box is only usable when the service type is Other
        private void UpdateOtherBox()
        {
            bool isOther = (string)cboService.SelectedItem == "Other";
            txtOther.ReadOnly = !isOther; // read-only (not disabled) so it keeps our colours in dark mode
            txtOther.TabStop = isOther;
            txtOther.Parent.BackColor = isOther ? Theme.InputBack : Theme.PageBack;
            txtOther.BackColor = txtOther.Parent.BackColor;
        }

        protected override async Task<string> ValidateAndSaveAsync()
        {
            // Quick checks for usability; VendorService checks everything again
            // (including the unique vendor email) and its message is shown.
            string company = FormRules.NormaliseName(txtCompany.Text);
            string service = (string)cboService.SelectedItem;
            string problem = FormRules.RequiredText(company, "Company name", FormRules.MaxNameLength);
            if (problem == null && service == null) { problem = "Service type is not one of the standard service types."; }
            if (problem == null) { problem = FormRules.OtherPairing(service, txtOther.Text, "Service description"); }
            if (problem == null) { problem = FormRules.OptionalTextCheck(txtContact.Text, "Contact name", FormRules.MaxNameLength); }
            if (problem == null) { problem = FormRules.OptionalPhone(txtPhone.Text); }
            if (problem == null) { problem = FormRules.OptionalEmail(txtEmail.Text); }
            if (problem != null) { return problem; }

            // The description is only sent for "Other" (the backend refuses it otherwise)
            string description = service == "Other" ? txtOther.Text : null;

            if (existing == null)
            {
                ServiceResult<VendorModel> created = await Backend.Vendors.CreateVendorAsync(Session.Current, company, service,
                    description, txtContact.Text, txtPhone.Text, txtEmail.Text);
                return Backend.Problem(created);
            }

            ServiceResult<bool> updated = await Backend.Vendors.UpdateVendorAsync(Session.Current, existing.VendorId, company, service,
                description, txtContact.Text, txtPhone.Text, txtEmail.Text);
            return Backend.Problem(updated);
        }
    }
}
