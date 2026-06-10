// Services/AuthService.cs
using WorkeaseMAUI.Cdw.Models;
using WorkeaseMAUI.Cdw.Services;
using WorkEaseMaui.Services;

namespace Workease_CDW.Services
{
    public class AuthService
    {
        private readonly ApiService _api;
        private readonly SessionManager _session;
        private readonly LocalDatabase _localDb;
        private readonly InitialSyncService _initialSync;

        public AuthService(ApiService api,
                           SessionManager session,
                           LocalDatabase localDb,
                           InitialSyncService initialSync)
        {
            _api = api;
            _session = session;
            _localDb = localDb;
            _initialSync = initialSync;
        }

        public async Task<LoginResponse?> LoginAsync(string email, string password)
        {
            return await _api.LoginAsync(email, password);
        }
    }
}