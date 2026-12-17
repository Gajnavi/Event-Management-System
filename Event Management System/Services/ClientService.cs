using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventManagementSystem.AsyncRepositories;
using EventManagementSystem.Rules;
using EventManagementSystem.Security;

namespace EventManagementSystem.Services
{
    // Client management (D10, D11, D19); reuses the v0.5 AsyncClientRepository
    internal class ClientService
    {
        private readonly AsyncClientRepository clientRepository;
        private readonly AuthorisationService authorisation;

        public ClientService(AsyncClientRepository clientRepository, AuthorisationService authorisation)
        {
            this.clientRepository = clientRepository;
            this.authorisation = authorisation;
        }

        public async Task<ServiceResult<HashTable<int, ClientModel>>> GetAllClientsAsync(UserSession session)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.ManageClients).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return Fail<HashTable<int, ClientModel>>(allowed); }

            try
            {
                HashTable<int, ClientModel> clients = await clientRepository.GetAllClientsAsync().ConfigureAwait(false);
                return ServiceResult<HashTable<int, ClientModel>>.Success(clients);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<HashTable<int, ClientModel>>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<HashTable<int, ClientModel>>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // Search by name, phone or email (case-insensitive, part of the text is enough)
        // Linear scan of the clients loaded into the hash table: O(n)
        public async Task<ServiceResult<LinkedList<ClientModel>>> SearchClientsAsync(UserSession session, string text)
        {
            ServiceResult<HashTable<int, ClientModel>> all = await GetAllClientsAsync(session).ConfigureAwait(false);
            if (!all.GetIsSuccess()) { return ServiceResult<LinkedList<ClientModel>>.Failure(all.GetErrorCode(), all.GetMessage()); }

            string search = CommonRules.NormaliseOptionalText(text);
            ClientModel[] clients = all.GetValue().GetAllValues();
            LinkedList<ClientModel> matches = new LinkedList<ClientModel>();

            for (int i = 0; i < clients.Length; i++)
            {
                if (search == null || Contains(clients[i].GetFullName(), search)
                    || Contains(clients[i].GetPhone(), search) || Contains(clients[i].GetEmail(), search))
                {
                    matches.Insert(clients[i]);
                }
            }

            return ServiceResult<LinkedList<ClientModel>>.Success(matches);
        }

        public async Task<ServiceResult<ClientModel>> CreateClientAsync(UserSession session, string fullName,
            string phone, string email, string address, string clientType)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.ManageClients).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return Fail<ClientModel>(allowed); }

            fullName = CommonRules.NormaliseName(fullName);
            phone = CommonRules.NormalisePhone(phone);
            email = CommonRules.NormaliseOptionalText(email);
            address = CommonRules.NormaliseOptionalText(address);

            ServiceResult<bool> check = CommonRules.ValidateClientDetails(fullName, phone, email, address, clientType);
            if (!check.GetIsSuccess()) { return Fail<ClientModel>(check); }

            try
            {
                ClientModel created = await clientRepository.InsertClientAsync(
                    new ClientModel(fullName, phone, email, address, clientType)).ConfigureAwait(false);
                return ServiceResult<ClientModel>.Success(created);
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<ClientModel>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<ClientModel>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        public async Task<ServiceResult<bool>> UpdateClientAsync(UserSession session, int clientId, string fullName,
            string phone, string email, string address, string clientType)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.ManageClients).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            fullName = CommonRules.NormaliseName(fullName);
            phone = CommonRules.NormalisePhone(phone);
            email = CommonRules.NormaliseOptionalText(email);
            address = CommonRules.NormaliseOptionalText(address);

            ServiceResult<bool> check = CommonRules.ValidateClientDetails(fullName, phone, email, address, clientType);
            if (!check.GetIsSuccess()) { return check; }

            try
            {
                bool updated = await clientRepository.UpdateClientAsync(
                    new ClientModel(clientId, fullName, phone, email, address, clientType)).ConfigureAwait(false);
                return Found(updated, "The client does not exist.");
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, false);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        // A client with events cannot be deleted (the foreign key refuses it: InUse) (D19)
        public async Task<ServiceResult<bool>> DeleteClientAsync(UserSession session, int clientId)
        {
            ServiceResult<bool> allowed = await authorisation.ValidateAsync(session,
                AuthorisationService.ManageClients).ConfigureAwait(false);
            if (!allowed.GetIsSuccess()) { return allowed; }

            try
            {
                // The v0.5 repository deletes only when the client has no events,
                // so a refused delete is told apart from a missing client here
                bool deleted = await clientRepository.DeleteClientAsync(clientId).ConfigureAwait(false);
                if (!deleted && await clientRepository.GetClientByIdAsync(clientId).ConfigureAwait(false) != null)
                {
                    return ServiceResult<bool>.Failure(ServiceErrorCodes.InUse,
                        "This client has events and cannot be deleted.");
                }

                return Found(deleted, "The client does not exist.");
            }
            catch (SqlException ex)
            {
                return SqlErrorTranslator.Translate<bool>(ex, true);
            }
            catch (ArgumentException)
            {
                // An invalid ID or value rejected by a model or repository check
                return ServiceResult<bool>.Failure(ServiceErrorCodes.ValidationFailed, "The details entered are not valid.");
            }
        }

        private static bool Contains(string value, string search)
        {
            return value != null && value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static ServiceResult<bool> Found(bool changed, string message)
        {
            if (!changed)
            {
                return ServiceResult<bool>.Failure(ServiceErrorCodes.NotFound, message);
            }

            return ServiceResult<bool>.Success(true);
        }

        private static ServiceResult<T> Fail<T>(ServiceResult<bool> result)
        {
            return ServiceResult<T>.Failure(result.GetErrorCode(), result.GetMessage());
        }
    }
}
