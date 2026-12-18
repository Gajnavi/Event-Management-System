using System.Drawing;
using System.Threading.Tasks;
using EventManagementSystem.Services;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // List of clients (people and companies who book events)
    internal class ClientsPage : ListPage
    {
        public ClientsPage(bool isAdmin, Size size)
            : base("Clients", "People and companies who book events.", "+ Add Client",
                   "Search clients...", isAdmin, size)
        {
            // Every role can manage clients (backend permission ManageClients)
        }

        protected override void DefineColumns(DataGridView grid)
        {
            grid.Columns.Add("Name", "Name");
            grid.Columns.Add("Type", "Type");
            grid.Columns.Add("Phone", "Phone");
            grid.Columns.Add("Email", "Email");
            grid.Columns.Add("Address", "Address");
            grid.Columns.Add("Events", "Events");
            grid.Columns["Name"].FillWeight = 130;
            grid.Columns["Email"].FillWeight = 140;
            grid.Columns["Address"].FillWeight = 150;
            grid.Columns["Events"].FillWeight = 55;
        }

        protected override void FillRows()
        {
            // Loaded from ClientService (AppData.ReloadAsync)
            foreach (ClientItem c in AppData.Clients)
            {
                AddRow(c.ClientId, c.FullName, c.ClientType, c.Phone, c.Email, c.Address,
                    AppData.CountEventsForClient(c.ClientId));
            }
        }

        protected override void AddClicked()
        {
            using (ClientEditForm form = new ClientEditForm(null))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            RefreshList();
            Toast.Show(this, "Client added");
        }

        protected override void EditItem(int id)
        {
            using (ClientEditForm form = new ClientEditForm(AppData.FindClient(id)))
            {
                if (form.ShowDialog(this) != DialogResult.OK) { return; }
            }
            RefreshList();
            Toast.Show(this, "Client saved");
        }

        // The backend refuses to delete a client who has events (its message is shown)
        protected override async Task<string> DeleteItemAsync(int id)
        {
            ServiceResult<bool> result = await Backend.Clients.DeleteClientAsync(Session.Current, id);
            return Backend.Problem(result);
        }

        protected override string ItemName(int id)
        {
            return AppData.FindClient(id).FullName;
        }
    }
}
