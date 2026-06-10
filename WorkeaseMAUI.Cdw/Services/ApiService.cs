using System.Net.Http.Headers;
using System.Net.Http.Json;
using WorkeaseMAUI.Cdw.Dtos;
using WorkeaseMAUI.Cdw.Models;

namespace WorkEaseMaui.Services
{
    public class ApiService
    {
        private readonly HttpClient _http;
        private readonly SessionManager _session;

        public ApiService(SessionManager session)
        {
            _session = session;

            // Use 10.0.2.2 for Android Emulator, or your Local IP for physical devices
            string baseUrl = DeviceInfo.Platform == DevicePlatform.Android
                ? "https://10.0.2.2:7113"
                : "https://localhost:7113";

            _http = new HttpClient(GetInsecureHandler()) // See Step 3 below for why this is needed
            {
                BaseAddress = new Uri(baseUrl),
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        private async Task AttachTokenAsync()
        {
            var token = await _session.GetTokenAsync();
            if (!string.IsNullOrEmpty(token))
                _http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
        }

        public async Task<LoginResponse?> LoginAsync(string email, string password)
        {
            var response = await _http.PostAsJsonAsync("/api/authentication/login",
                new LoginRequest
                {
                    LoginEmail = email,
                    LoginPassword = password
                });

            if (!response.IsSuccessStatusCode) return null;

            return await response.Content.ReadFromJsonAsync<LoginResponse>();
        }

        public async Task<InitialPackageDto?> GetInitialPackageAsync()
        {
            await AttachTokenAsync();
            try
            {
                return await _http.GetFromJsonAsync<InitialPackageDto>(
                    "/api/sync/initial-download");
            }
            catch { return null; }
        }

        public async Task<SyncResultDto?> UploadOfflineDataAsync(SyncPayloadDto payload)
        {
            await AttachTokenAsync();
            var response = await _http.PostAsJsonAsync("/api/sync/upload", payload);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<SyncResultDto>()
                : null;
        }

        public async Task<FeeDownloadResultDto?> DownloadNewFeesAsync()
        {
            await AttachTokenAsync();
            try
            {
                return await _http.GetFromJsonAsync<FeeDownloadResultDto>(
                    "/api/sync/download-fees");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[Api] DownloadNewFees error: {ex.Message}");
                return null;
            }
        }

        public HttpClientHandler GetInsecureHandler()
        {
            HttpClientHandler handler = new HttpClientHandler();
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
            {
                if (cert!.Issuer.Equals("CN=localhost")) return true;
                return errors == System.Net.Security.SslPolicyErrors.None;
            };
            return handler;
        }

        public async Task<byte[]?> DownloadReportAsync(int reportId)
        {
            await AttachTokenAsync();
            try
            {
                var response = await _http.GetAsync($"/api/reports/{reportId}/download");
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadAsByteArrayAsync();
                }
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ApiService] Report download failed: {ex.Message}");
                return null;
            }
        }

        public async Task<ReportListDto?> GenerateNarrativeAsync(GenerateNarrativeDto dto)
        {
            await AttachTokenAsync();
            try
            {
                var response = await _http.PostAsJsonAsync("/api/reports/narrative", dto);
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<ReportListDto>();
                }
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ApiService] Narrative generation failed: {ex.Message}");
                return null;
            }
        }
    }
}