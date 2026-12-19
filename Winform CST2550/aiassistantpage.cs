using System;
using System.Drawing;
using System.Windows.Forms;
using EventManagementSystem.Agent;
using EventManagementSystem.Security;
using EventManagementSystem.Services;

namespace Winform_CST2550
{
    
    internal class AiAssistantPage : Panel
    {
        private readonly RoundedPanel chatCard, pendingCard;
        private readonly TextBox txtTranscript, txtQuestion;
        private readonly Button btnSend, btnNew, btnConfirm, btnDiscard;
        private readonly Label lblStatus, lblPending, lblPendingWarning;

        private EmsAgent agent;
        private UserSession agentOwner;   
        private bool busy;

        public AiAssistantPage()
        {
            BackColor = Theme.PageBack;
            Ui.AddPageHeader(this, "AI Assistant",
                "Ask about events, venue availability and staff workload. It can prepare an enquiry; nothing is saved until you confirm it.");

            chatCard = Ui.Card(30, 104, 900, 520);
            Controls.Add(chatCard);

            txtTranscript = new TextBox();
            txtTranscript.Multiline = true;
            txtTranscript.ReadOnly = true;
            txtTranscript.ScrollBars = ScrollBars.Vertical;
            txtTranscript.BorderStyle = BorderStyle.None;
            txtTranscript.Font = new Font("Segoe UI", 10.5F);
            txtTranscript.BackColor = Theme.CardBack;
            txtTranscript.ForeColor = Theme.TextDark;
            chatCard.Controls.Add(txtTranscript);

            lblStatus = new Label();
            lblStatus.Font = Theme.Small;
            lblStatus.ForeColor = Theme.TextMuted;
            lblStatus.UseMnemonic = false;
            lblStatus.AutoSize = false;
            chatCard.Controls.Add(lblStatus);

            txtQuestion = new TextBox();
            txtQuestion.MaxLength = 1000;
            txtQuestion.Font = new Font("Segoe UI", 11F);
            txtQuestion.BackColor = Theme.InputBack;
            txtQuestion.ForeColor = Theme.TextDark;
            txtQuestion.KeyDown += Question_KeyDown;
            chatCard.Controls.Add(txtQuestion);

            btnSend = Ui.SmallButton("Send", true, 100);
            btnSend.Click += Send_Click;
            chatCard.Controls.Add(btnSend);

            btnNew = Ui.SmallButton("New conversation", false, 160);
            btnNew.Click += NewConversation_Click;
            chatCard.Controls.Add(btnNew);

            // The enquiry the assistant prepared, waiting for the user's decision
            pendingCard = Ui.Card(30, 640, 900, 130);
            pendingCard.Visible = false;
            Controls.Add(pendingCard);

            Label pendingTitle = new Label();
            pendingTitle.Text = "Enquiry prepared by the assistant - not saved";
            pendingTitle.Font = Theme.Heading;
            pendingTitle.ForeColor = Theme.TextDark;
            pendingTitle.AutoSize = true;
            pendingTitle.Location = new Point(18, 12);
            pendingCard.Controls.Add(pendingTitle);

            lblPending = new Label();
            lblPending.Font = Theme.Body;
            lblPending.ForeColor = Theme.TextDark;
            lblPending.UseMnemonic = false;
            lblPending.Location = new Point(20, 46);
            pendingCard.Controls.Add(lblPending);

            lblPendingWarning = new Label();
            lblPendingWarning.Font = Theme.Small;
            lblPendingWarning.ForeColor = Theme.NumberRed;
            lblPendingWarning.UseMnemonic = false;
            lblPendingWarning.Location = new Point(20, 92);
            pendingCard.Controls.Add(lblPendingWarning);

            btnConfirm = Ui.SmallButton("Confirm and create", true, 180);
            btnConfirm.Click += Confirm_Click;
            pendingCard.Controls.Add(btnConfirm);

            btnDiscard = Ui.SmallButton("Discard", false, 110);
            btnDiscard.Click += Discard_Click;
            pendingCard.Controls.Add(btnDiscard);

            Resize += (sender, e) => LayoutControls();
            LayoutControls();
            ShowWelcome();
        }

        private void LayoutControls()
        {
            int width = Math.Max(800, ClientSize.Width - 60);
            int pendingHeight = pendingCard.Visible ? 130 : 0;
            int chatHeight = Math.Max(360, ClientSize.Height - 104 - 24 - (pendingHeight > 0 ? pendingHeight + 16 : 0));
            chatCard.SetBounds(30, 104, width, chatHeight);
            pendingCard.SetBounds(30, chatCard.Bottom + 16, width, 130);

            txtTranscript.SetBounds(20, 18, chatCard.Width - 40, chatCard.Height - 120);
            lblStatus.SetBounds(20, chatCard.Height - 96, chatCard.Width - 40, 34);
            btnNew.Location = new Point(chatCard.Width - btnNew.Width - 20, chatCard.Height - 56);
            btnSend.Location = new Point(btnNew.Left - btnSend.Width - 10, chatCard.Height - 56);
            txtQuestion.SetBounds(20, chatCard.Height - 52, Math.Max(100, btnSend.Left - 34), 30);

            btnConfirm.Location = new Point(pendingCard.Width - btnConfirm.Width - 20, 20);
            btnDiscard.Location = new Point(pendingCard.Width - btnDiscard.Width - 20, 66);
            lblPending.Size = new Size(btnConfirm.Left - 40, 44);
            lblPendingWarning.Size = new Size(btnConfirm.Left - 40, 30);
        }

        private void ShowWelcome()
        {
            txtTranscript.Clear();
            bool configured = EmsAgent.IsConfigured();
            if (!configured)
            {
                AppendLine("The AI assistant is not configured. Set the ANTHROPIC_API_KEY environment variable "
                    + "(and optionally EMS_AI_MODEL) before starting the application.");
            }
            else
            {
                AppendLine("Ask, for example: \"Which venues are free for 80 guests on " + DateTime.Today.AddDays(30).ToString("yyyy-MM-dd")
                    + "?\", \"Who has the lowest workload?\" or \"Prepare an enquiry for client 2 ...\".");
            }
            lblStatus.Text = "Your questions, and the records the assistant looks up for you, are sent to Anthropic (Claude). "
                + "Don't type personal details that aren't needed.";
            txtQuestion.Enabled = configured;
            Ui.SetUsable(btnSend, configured);
        }

        private void AppendLine(string text)
        {
            if (txtTranscript.TextLength > 0) { txtTranscript.AppendText(Environment.NewLine + Environment.NewLine); }
            txtTranscript.AppendText(text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine));
        }

        // One conversation per signed-in session
        // a different session will start a new and  empty
        private EmsAgent EnsureAgent()
        {
            UserSession current = Session.Current;
            if (agent == null || agentOwner != current)
            {
                agent = new EmsAgent(new AgentTools(Backend.Events, Backend.Recommendations, current), Backend.Ai);
                agentOwner = current;
                pendingCard.Visible = false;
                LayoutControls();
            }
            return agent;
        }

        private void Question_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Send_Click(sender, EventArgs.Empty);
            }
        }

        private async void Send_Click(object sender, EventArgs e)
        {
            if (busy || !EmsAgent.IsConfigured()) { return; }
            string question = txtQuestion.Text.Trim();
            if (question.Length == 0) { return; }
            UserSession owner = Session.Current;
            if (owner == null) { return; }

            EmsAgent current = EnsureAgent();
            busy = true;
            UseWaitCursor = true;
            txtQuestion.Clear();
            AppendLine("You: " + question);
            lblStatus.Text = "The assistant is working...";
            try
            {
                ServiceResult<string> answer = await current.AskAsync(question);
                // Signed out, or someone else signed in, while waiting: the answer is discarded
                if (owner != Session.Current || agentOwner != owner || IsDisposed) { return; }

                AppendLine("Assistant: " + (answer.GetIsSuccess() ? answer.GetValue() : answer.GetMessage()));
                ShowPending();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine(ex.ToString());
                if (!IsDisposed) { AppendLine("Assistant: Something went wrong. " + Backend.UnreachableMessage(ex)); }
            }
            finally
            {
                busy = false;
                UseWaitCursor = false;
                if (!IsDisposed)
                {
                    lblStatus.Text = "Your questions, and the records the assistant looks up for you, are sent to Anthropic (Claude).";
                }
            }
        }

        // Shows the enquiry waiting for confirmation
        private void ShowPending()
        {
            PendingEnquiry pending = agent == null ? null : agent.GetTools().GetPendingEnquiry();
            pendingCard.Visible = pending != null;
            if (pending != null)
            {
                ClientItem client = AppData.FindClient(pending.GetClientId());
                VenueItem venue = AppData.FindVenue(pending.GetVenueId());
                StaffItem staff = AppData.FindStaff(pending.GetStaffId());
                string type = pending.GetEventType() == "Other" && !string.IsNullOrEmpty(pending.GetOtherEventType())
                    ? pending.GetOtherEventType() : pending.GetEventType();
                lblPending.Text = pending.GetEventName() + " (" + type + ") · " + pending.GetEventDate().ToString("ddd d MMM yyyy")
                    + " · " + pending.GetGuestCount() + " guests" + Environment.NewLine
                    + "Client: " + (client == null ? "#" + pending.GetClientId() : client.FullName)
                    + " · Venue: " + (venue == null ? "#" + pending.GetVenueId() : venue.Name + " (holds " + venue.Capacity + ")")
                    + " · Staff: " + (staff == null ? "#" + pending.GetStaffId() : staff.StaffName);

                string warning = "";
                if (client == null) { warning += "Client #" + pending.GetClientId() + " was not found. "; }
                if (venue == null) { warning += "Venue #" + pending.GetVenueId() + " was not found. "; }
                if (staff == null) { warning += "Staff #" + pending.GetStaffId() + " was not found. "; }
                lblPendingWarning.Text = warning.Length > 0 ? warning + "Saving will be refused; ask the assistant to correct it."
                    : "Check the details. The system still checks every rule when you confirm.";
                lblPendingWarning.ForeColor = warning.Length > 0 ? Theme.NumberRed : Theme.TextMuted;
            }
            LayoutControls();
        }

        // The enquiry is created only after confirmation
        private async void Confirm_Click(object sender, EventArgs e)
        {
            if (busy || agent == null) { return; }
            PendingEnquiry pending = agent.GetTools().GetPendingEnquiry();
            if (pending == null) { ShowPending(); return; }
            UserSession owner = Session.Current;
            if (owner == null || owner != agentOwner) { return; }

            if (MessageBox.Show("Create this enquiry?\n\n" + lblPending.Text + "\n\nIt is saved as an Enquiry: the venue is not reserved until the event is confirmed.",
                "Confirm enquiry prepared by the AI assistant", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            busy = true;
            UseWaitCursor = true;
            try
            {
                ServiceResult<int> created = await agent.GetTools().ConfirmPendingEnquiryAsync();
                if (IsDisposed) { return; }
                string problem = Backend.Problem(created);
                if (problem != null)
                {
                    if (created.GetErrorCode() == ServiceErrorCodes.DatabaseError)
                    {
                        await AppData.ReloadAsync();
                        AppendLine("System: The database stopped responding, so the enquiry may or may not have been created. "
                            + "Check the Events list before trying again.");
                    }
                    else
                    {
                        AppendLine("System: The enquiry was not created: " + problem);
                    }
                }
                else
                {
                    await AppData.ReloadAsync();
                    EventItem saved = AppData.FindEvent(created.GetValue());
                    string reference = saved != null ? saved.BookingRef : "#" + created.GetValue();
                    AppendLine("System: Enquiry " + reference + " was created.");
                    Toast.Show(this, "Enquiry " + reference + " created");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine(ex.ToString());
                AppendLine("System: " + Backend.UnreachableMessage(ex));
            }
            finally
            {
                busy = false;
                UseWaitCursor = false;
                if (!IsDisposed) { ShowPending(); }
            }
        }

        private void Discard_Click(object sender, EventArgs e)
        {
            if (busy || agent == null) { return; }
            agent.GetTools().CancelPendingEnquiry();
            AppendLine("System: The prepared enquiry was discarded. Nothing was saved.");
            ShowPending();
        }

        private void NewConversation_Click(object sender, EventArgs e)
        {
            if (busy) { return; }
            if (agent != null) { agent.Reset(); }
            pendingCard.Visible = false;
            ShowWelcome();
            LayoutControls();
        }
    }
}
