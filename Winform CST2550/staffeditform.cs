using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    // Add / edit a staff account (Administrators only).
    // Matches the backend's StaffService:
    //   - the USERNAME is made by the system from the name (e.g. "priya.ramdin") and never changes
    //   - a new account gets a temporary password that must be changed at first sign-in
    //   - editing changes the name and email; a role change has its own rules
    internal class StaffEditForm : EditDialog
    {
        private readonly StaffItem existing;

        private TextBox txtName, txtEmail;
        private ComboBox cboRole;
        private Label lblUsername;

        // After adding, the Staff page shows these to the admin
        public string NewUsername { get; private set; }
        public string NewTempPassword { get; private set; }

        public StaffEditForm(StaffItem existing)
            : base(existing == null ? "New staff member" : "Edit staff member",
                   existing == null ? "They'll get a temporary password to sign in with."
                                    : "Change this person's details or role.", false)
        {
            this.existing = existing;

            txtName = AddTextBox("Full name");
            lblUsername = AddNote("");
            cboRole = AddComboBox("Role", AppData.Roles);
            AddNote("Only Administrators can manage staff accounts.");
            txtEmail = AddTextBox("Email");
            FinishLayout(existing == null ? "Create account" : "Save");

            txtName.MaxLength = FormRules.MaxNameLength;
            txtEmail.MaxLength = FormRules.MaxEmailLength;

            if (existing != null)
            {
                txtName.Text = existing.StaffName;
                cboRole.SelectedItem = existing.Role;
                txtEmail.Text = existing.Email;
                lblUsername.Text = "Username: " + existing.Username + "  (can't be changed)";

                // You can't change your own role (backend rule)
                if (existing.StaffId == Session.StaffId)
                {
                    cboRole.Enabled = false;
                }
            }
            else
            {
                cboRole.SelectedItem = "Coordinator";
                lblUsername.Text = "The system creates the username from the name.";
            }
        }

        protected override async Task<string> ValidateAndSaveAsync()
        {
            // Quick checks for usability; StaffService checks everything again (unique email,
            // your own role, the last Administrator ...) and its message is shown.
            string name = FormRules.NormaliseName(txtName.Text);
            string role = (string)cboRole.SelectedItem;
            string problem = FormRules.RequiredText(name, "Staff name", FormRules.MaxNameLength);
            if (problem == null) { problem = FormRules.Email(txtEmail.Text); }
            if (problem == null && role == null) { problem = "Role must be Administrator, Manager or Coordinator."; }
            if (problem != null) { return problem; }

            if (existing == null)
            {
                // A random temporary password that meets the password rules; the backend stores
                // only its PBKDF2 hash and makes the person change it at first sign-in.
                string tempPassword = AppData.MakeTempPassword();
                ServiceResult<StaffSummary> created = await Backend.Staff.CreateStaffAsync(Session.Current, name, role,
                    txtEmail.Text, tempPassword);
                problem = Backend.Problem(created);
                if (problem != null) { return problem; }
                NewUsername = created.GetValue().GetUsername();   // made by the backend
                NewTempPassword = tempPassword;
                return null;
            }

            ServiceResult<bool> updated = await Backend.Staff.UpdateStaffDetailsAsync(Session.Current, existing.StaffId, name, txtEmail.Text);
            problem = Backend.Problem(updated);
            if (problem != null) { return problem; }

            if (role != existing.Role)
            {
                ServiceResult<bool> roleChanged = await Backend.Staff.ChangeRoleAsync(Session.Current, existing.StaffId, role);
                problem = Backend.Problem(roleChanged);
                if (problem != null) { return "Details saved, but the role was not changed: " + problem; }
            }
            return null;
        }
    }
}
