using System.Drawing;
using System.Threading.Tasks;
using EventManagementSystem.Services;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // Staff accounts. Every role can VIEW the list (backend permission ViewStaffList);
    // only Administrators can add, edit, deactivate, reset passwords and unlock.
    // Accounts are deactivated rather than deleted, so old events still show who handled them.
    internal class StaffPage : ListPage
    {
        private readonly int currentStaffId; // the person who is signed in
        private Button btnActive;
        private Button btnReset;
        private Button btnUnlock;

        public StaffPage(bool isAdmin, Size size, int currentStaffId)
            : base("Staff", isAdmin ? "Who can sign in to the system." : "Who can sign in to the system (view only).",
                   "+ Add Staff", "Search staff...", isAdmin, size)
        {
            this.currentStaffId = currentStaffId;
            btnDelete.Visible = false; // staff are never deleted
            btnAdd.Visible = isAdmin;
            btnEdit.Visible = isAdmin;
            btnActive = AddActionButton("Deactivate", ToggleActive);
            btnReset = AddActionButton("Reset password", ResetPassword);
            btnUnlock = AddActionButton("Unlock", Unlock);
            btnActive.Visible = isAdmin;
            btnReset.Visible = isAdmin;
            btnUnlock.Visible = isAdmin;
        }

        protected override void DefineColumns(DataGridView grid)
        {
            grid.Columns.Add("Name", "Name");
            grid.Columns.Add("Role", "Role");
            grid.Columns.Add("Username", "Username");
            grid.Columns.Add("Email", "Email");
            grid.Columns.Add("Events", "Open events");
            grid.Columns.Add("Status", "Status");
            grid.Columns["Events"].FillWeight = 60;
        }

        protected override void FillRows()
        {
            // Loaded from StaffService.GetStaffAsync (sorted by name; lockout details only for Administrators)
            foreach (StaffItem s in AppData.Staff)
            {
                string status;
                if (!s.IsActive) { status = "Inactive"; }
                else if (isAdmin && s.IsLocked) { status = "Locked"; }
                else if (s.MustChangePassword) { status = "Temp password"; }
                else { status = "Active"; }

                AddRow(s.StaffId, s.StaffName, s.Role, s.Username, s.Email,
                    AppData.CountOngoingForStaff(s.StaffId), status);
            }
        }

        protected override void UpdateButtons()
        {
            base.UpdateButtons();
            if (btnActive == null) { return; } // still being built

            StaffItem staff = AppData.FindStaff(SelectedId);
            bool isMe = staff != null && staff.StaffId == currentStaffId;
            Ui.SetUsable(btnActive, staff != null && !isMe);    // can't deactivate yourself
            Ui.SetUsable(btnReset, staff != null && !isMe);     // use Settings > Change password instead
            Ui.SetUsable(btnUnlock, staff != null && staff.IsLocked);
            btnActive.Text = staff != null && !staff.IsActive ? "Reactivate" : "Deactivate";
        }

        protected override void AddClicked()
        {
            string username, tempPassword;
            using (StaffEditForm form = new StaffEditForm(null))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
                username = form.NewUsername;
                tempPassword = form.NewTempPassword;
            }
            RefreshList();
            MessageBox.Show("Account created.\n\nUsername:  " + username + "\nTemporary password:  " + tempPassword +
                "\n\nGive these to the new staff member. They'll choose their own password when they first sign in.",
                "New staff account", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        protected override void EditItem(int id)
        {
            if (!isAdmin) { return; }
            using (StaffEditForm form = new StaffEditForm(AppData.FindStaff(id)))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            RefreshList();
            Toast.Show(this, "Staff member saved");
        }

        // The backend refuses: yourself, the last active Administrator, and anyone with
        // Enquiry or Confirmed events ("Reassign them first"). Its message is shown.
        private async void ToggleActive()
        {
            StaffItem staff = AppData.FindStaff(SelectedId);
            if (staff == null) { return; }

            btnActive.Enabled = false;
            try
            {
                ServiceResult<bool> result = staff.IsActive
                    ? await Backend.Staff.DeactivateStaffAsync(Session.Current, staff.StaffId)
                    : await Backend.Staff.ReactivateStaffAsync(Session.Current, staff.StaffId);
                if (await AfterBackendCall(result, "Staff"))
                {
                    Toast.Show(this, staff.StaffName + (staff.IsActive ? " deactivated" : " reactivated"));
                }
            }
            finally
            {
                btnActive.Enabled = true;
            }
        }

        private async void ResetPassword()
        {
            StaffItem staff = AppData.FindStaff(SelectedId);
            if (staff == null) { return; }

            DialogResult answer = MessageBox.Show("Give " + staff.StaffName + " a new temporary password?\n\n" +
                "They'll have to choose a new password when they next sign in.",
                "Reset password", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) { return; }

            string tempPassword = AppData.MakeTempPassword();
            btnReset.Enabled = false;
            try
            {
                ServiceResult<bool> result = await Backend.Auth.AdminResetPasswordAsync(Session.Current, staff.StaffId, tempPassword);
                if (await AfterBackendCall(result, "Reset password"))
                {
                    MessageBox.Show("New temporary password for " + staff.StaffName + ":  " + tempPassword,
                        "Reset password", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            finally
            {
                btnReset.Enabled = true;
            }
        }

        // An account is locked for 15 minutes after 3 wrong passwords; an Administrator can unlock it early
        private async void Unlock()
        {
            StaffItem staff = AppData.FindStaff(SelectedId);
            if (staff == null) { return; }

            btnUnlock.Enabled = false;
            try
            {
                ServiceResult<bool> result = await Backend.Auth.UnlockAccountAsync(Session.Current, staff.StaffId);
                if (await AfterBackendCall(result, "Unlock"))
                {
                    Toast.Show(this, staff.StaffName + " unlocked");
                }
            }
            finally
            {
                btnUnlock.Enabled = true;
            }
        }

        protected override Task<string> DeleteItemAsync(int id)
        {
            return Task.FromResult("Staff cannot be deleted. Deactivate the account instead.");
        }

        protected override string ItemName(int id)
        {
            return AppData.FindStaff(id).StaffName;
        }
    }
}
