using System;
using System.Threading.Tasks;
using EventManagementSystem.Services;
using System.Drawing;
using System.Windows.Forms;

namespace Winform_CST2550
{
    // Shared layout for the Events, Clients, Venues, Vendors and Staff pages:
    //   title + "Add" button, then a white card with a search box,
    //   action buttons (Edit, Delete ...) and a table.
    // Each page only has to say which columns it has and how to fill/add/edit/delete.
    internal abstract class ListPage : Panel
    {
        protected readonly bool isAdmin;

        protected DataGridView grid;
        protected Button btnAdd;
        protected Button btnEdit;
        protected Button btnDelete;
        protected FlowLayoutPanel filterBar;   // optional row of filter chips

        private Panel card;
        private SearchBox txtSearch;
        private FlowLayoutPanel actionBar;
        private Label lblCount;
        private Label lblEmpty;

        protected ListPage(string title, string subtitle, string addText, string searchHint,
            bool isAdmin, Size size)
        {
            this.isAdmin = isAdmin;
            Size = size;
            BackColor = Theme.PageBack;

            Ui.AddPageHeader(this, title, subtitle);

            btnAdd = Ui.PrimaryButton(addText, size.Width - 32 - 190, 30, 190);
            btnAdd.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnAdd.Click += (sender, e) => AddClicked();
            Controls.Add(btnAdd);

            card = Ui.Card(32, 110, size.Width - 64, size.Height - 110 - 32);
            card.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(card);

            txtSearch = new SearchBox(searchHint);
            txtSearch.TextChanged += (sender, e) => ApplySearch();
            card.Controls.Add(Ui.InputBox(txtSearch, 22, 18, 300)); // rounded frame, follows dark mode
            txtSearch.ForeColor = Theme.TextMuted;                  // grey while the hint is showing

            // Buttons on the right of the search box, filled right-to-left
            actionBar = new FlowLayoutPanel();
            actionBar.FlowDirection = FlowDirection.RightToLeft;
            actionBar.WrapContents = false;
            actionBar.Size = new Size(card.Width - 340, 40);
            actionBar.Location = new Point(card.Width - 22 - actionBar.Width, 18);
            actionBar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            card.Controls.Add(actionBar);

            btnDelete = AddActionButton("Delete", DeleteClicked);
            btnEdit = AddActionButton("Edit", EditClicked);

            filterBar = new FlowLayoutPanel();
            filterBar.Location = new Point(22, 66);
            filterBar.Size = new Size(card.Width - 44, 40);
            filterBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            filterBar.WrapContents = false;
            filterBar.Visible = false;
            card.Controls.Add(filterBar);

            grid = Ui.MakeGrid();
            grid.Location = new Point(22, 70);
            grid.Size = new Size(card.Width - 44, card.Height - 70 - 48);
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grid.CellDoubleClick += (sender, e) => { if (e.RowIndex >= 0) RowOpened(Ui.SelectedId(grid)); };
            grid.SelectionChanged += (sender, e) => UpdateButtons();
            card.Controls.Add(grid);

            lblEmpty = new Label();
            lblEmpty.Text = "Nothing to show here yet.";
            lblEmpty.Font = Theme.Subtitle;
            lblEmpty.ForeColor = Theme.TextMuted;
            lblEmpty.AutoSize = true;
            lblEmpty.Location = new Point(40, 140);
            lblEmpty.Visible = false;
            card.Controls.Add(lblEmpty);
            lblEmpty.BringToFront();

            lblCount = new Label();
            lblCount.Font = Theme.Body;
            lblCount.ForeColor = Theme.TextMuted;
            lblCount.AutoSize = true;
            lblCount.Location = new Point(22, card.Height - 34);
            lblCount.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            card.Controls.Add(lblCount);

            Ui.AddIdColumn(grid);
            DefineColumns(grid);
        }

        // What each page must provide
        protected abstract void DefineColumns(DataGridView grid);  // add the columns
        protected abstract void FillRows();                        // add one row per record
        protected abstract void AddClicked();
        protected abstract void EditItem(int id);
        protected abstract Task<string> DeleteItemAsync(int id);   // returns the backend's message, or null if deleted
        protected abstract string ItemName(int id);                // used in "Delete X?" message

        // Double-click on a row. Pages can change this (Events opens the details).
        protected virtual void RowOpened(int id)
        {
            if (btnEdit.Visible) { EditItem(id); }
        }

        // Tools for the pages
        // For page actions such as Deactivate: shows the backend's message when it refuses,
        // otherwise reloads the records and the table. Returns true when it worked.
        protected async Task<bool> AfterBackendCall<T>(ServiceResult<T> result, string title)
        {
            string problem = Backend.Problem(result);
            if (problem != null)
            {
                MessageBox.Show(problem, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            await AppData.ReloadAsync();
            RefreshList();
            return true;
        }

        // Adds a button next to Edit/Delete, e.g. "Reset password"
        protected Button AddActionButton(string text, Action onClick)
        {
            Button btn = Ui.SmallButton(text, false, TextRenderer.MeasureText(text, Theme.BodyBold).Width + 36);
            btn.Margin = new Padding(10, 0, 0, 0);
            btn.Click += (sender, e) => onClick();
            actionBar.Controls.Add(btn);
            return btn;
        }

        // Shows the chips row under the search box and moves the table down
        protected void ShowFilterBar()
        {
            filterBar.Visible = true;
            grid.Top = 114;
            grid.Height = card.Height - 114 - 48;
        }

        // Adds a row: the record's ID first, then the visible values
        protected void AddRow(int id, params object[] values)
        {
            object[] cells = new object[values.Length + 1];
            cells[0] = id;
            values.CopyTo(cells, 1);
            grid.Rows.Add(cells);
        }

        // The white card holding the search box and table (Events swaps it for Calendar/Board)
        protected Panel CardPanel
        {
            get { return card; }
        }

        protected int SelectedId
        {
            get { return Ui.SelectedId(grid); }
        }

        // Reloads the table (call after adding / editing / deleting)
        public void RefreshList()
        {
            int keepId = SelectedId;
            grid.Rows.Clear();
            FillRows();
            ApplySearch();

            grid.ClearSelection();
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.Visible && Convert.ToInt32(row.Cells["Id"].Value) == keepId)
                {
                    row.Selected = true;
                    break;
                }
            }
            UpdateButtons();
        }

        // Hides rows that don't contain the search text
        private void ApplySearch()
        {
            string term = txtSearch.Term;
            grid.CurrentCell = null;
            int visible = 0;

            foreach (DataGridViewRow row in grid.Rows)
            {
                bool match = term == "";
                foreach (DataGridViewCell cell in row.Cells)
                {
                    if (cell.OwningColumn.Name == "Id") { continue; }
                    if (Convert.ToString(cell.Value).ToLower().Contains(term))
                    {
                        match = true;
                        break;
                    }
                }
                row.Visible = match;
                if (match) { visible++; }
            }

            lblCount.Text = "Showing " + visible + " of " + grid.Rows.Count;
            lblEmpty.Visible = visible == 0;
            if (grid.Rows.Count == 0 && AppData.LoadError != null)
                lblEmpty.Text = AppData.LoadError;             // the database couldn't be reached: say so, show nothing
            else
                lblEmpty.Text = grid.Rows.Count == 0 ? "Nothing to show here yet." : "No results match your search.";
            UpdateButtons();
        }

        // Edit / Delete only work when a row is selected
        protected virtual void UpdateButtons()
        {
            bool hasSelection = SelectedId != -1;
            Ui.SetUsable(btnEdit, hasSelection);
            Ui.SetUsable(btnDelete, hasSelection);
        }

        private void EditClicked()
        {
            int id = SelectedId;
            if (id != -1) { EditItem(id); }
        }

        private async void DeleteClicked()
        {
            int id = SelectedId;
            if (id == -1) { return; }

            DialogResult answer = MessageBox.Show(
                "Delete \"" + ItemName(id) + "\"? This can't be undone.", "Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes) { return; }

            btnDelete.Enabled = false;   // no second click while the backend works
            string error;
            try
            {
                error = await DeleteItemAsync(id);
            }
            finally
            {
                btnDelete.Enabled = true;
            }
            if (error != null)
            {
                MessageBox.Show(error, "Can't delete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            await AppData.ReloadAsync();
            RefreshList();
            Toast.Show(this, "Deleted");
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) { RefreshList(); } // always show fresh data when the page opens
        }
    }
}
