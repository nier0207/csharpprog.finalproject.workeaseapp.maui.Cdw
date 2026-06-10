using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Networking;
using Workease.Services;
using WorkeaseMAUI.Cdw.Services;
using WorkEaseMaui.Services;

namespace WorkeaseMAUI.Cdw.Views
{
    public partial class DashboardView : ContentView
    {
        private SessionManager? _session;
        private LocalDatabase? _localDb;
        private OfflineSyncUploadService? _syncService;
        private FeeSyncDownloadService? _feeSyncDown;
        private bool _isProcessingTap = false;

        // Context object exposing our translation instance safely
        public LocalizationService Localize => LocalizationService.Instance;

        public DashboardView()
        {
            InitializeComponent();

            this.Loaded += OnDashboardViewLoaded;
            this.Unloaded += OnDashboardViewUnloaded;
        }

        private async void OnDashboardViewLoaded(object? sender, EventArgs e)
        {
            var services = Handler?.MauiContext?.Services ?? App.Services;

            if (services != null)
            {
                _session = services.GetService<SessionManager>();
                _localDb = services.GetService<LocalDatabase>();
                _syncService = services.GetService<OfflineSyncUploadService>();
                _feeSyncDown = services.GetService<FeeSyncDownloadService>();

                if (_syncService != null)
                {
                    _syncService.OnStatusChanged += SyncService_OnStatusChanged;
                }

                if (_feeSyncDown != null)
                {
                    _feeSyncDown.OnStatusChanged += OnFeeDownloadStatusChanged;
                }

                Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;

                this.BindingContext = this;

                // Sync the localized layout titles and headers early
                UpdateDashboardStrings();

                LoadDashboardData();
                await UpdateStatusIndicator();
                await CheckForUnsyncedRecordsAsync();

                // Check and sync fees silently on load without popping up the banner
                await TrySyncFeesFromServerAsync();

                if (_localDb != null)
                {
                    await _localDb.DebugCheckAttendanceSyncStatusAsync();
                }
            }
        }

        public void UpdateDashboardStrings()
        {
            WelcomeBackLabel.Text = LocalizationService.Instance.Translate("welcome_back");
            PrimaryAssignmentLabel.Text = LocalizationService.Instance.Translate("primary_assignment").ToUpper();
            CommunityMetricsLabel.Text = LocalizationService.Instance.Translate("community_metrics");

            TotalChildrenLabelHeader.Text = LocalizationService.Instance.Translate("total_children");
            MaleLabelHeader.Text = LocalizationService.Instance.Translate("male_header");
            FemaleLabelHeader.Text = LocalizationService.Instance.Translate("female_header");
            TotalAccumulatedFeesLabel.Text = LocalizationService.Instance.Translate("total_accumulated_fees").ToUpper();

            UnsyncedDataTitleLabel.Text = LocalizationService.Instance.Translate("unsynced_title");
            SyncToastDescriptionLabel.Text = LocalizationService.Instance.Translate("unsynced_desc");
        }

        private async void LoadDashboardData()
        {
            if (_session == null || _localDb == null) return;

            try
            {
                UserNameLabel.Text = _session.GetUserName();
                UserRoleLabel.Text = _session.GetRole();

                var center = await _localDb.GetCenterAsync();
                if (center != null)
                {
                    CenterNameLabel.Text = center.CdwCenterName;
                }
                else
                {
                    CenterNameLabel.Text = "No Center Assigned";
                }

                var allChildren = await _localDb.GetChildrenAsync();
                if (allChildren != null)
                {
                    int total = allChildren.Count;
                    int males = allChildren.Count(c => c.ChildGender == "Male");
                    int females = allChildren.Count(c => c.ChildGender == "Female");

                    TotalChildrenLabel.Text = total.ToString();
                    MaleCountLabel.Text = males.ToString();
                    FemaleCountLabel.Text = females.ToString();
                }

                int targetedMonth = DateTime.Now.Month;
                int targetedYear = DateTime.Now.Year;

                var feeSummary = await _localDb.GetFeeSummaryByCenterForMonthAsync(targetedMonth, targetedYear);

                if (feeSummary != null)
                {
                    TotalFeesLabel.Text = $"₱ {feeSummary.OverallTotalPaid:N2}";
                }
                else
                {
                    TotalFeesLabel.Text = "₱ 0.00";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Dashboard] Data Load Error: {ex.Message}");
                TotalFeesLabel.Text = "₱ 0.00";
            }
        }

        // ── Silent Try sync fees when online ──
        private async Task TrySyncFeesFromServerAsync()
        {
            if (_feeSyncDown is null) return;
            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet) return;

            try
            {
                bool needsSync = await _feeSyncDown.IsFeeResyncNeededAsync();

                if (!needsSync)
                {
                    System.Diagnostics.Debug.WriteLine("[Dashboard] Fee sync not needed yet.");
                    await CheckForUnsyncedRecordsAsync();
                    return;
                }

                System.Diagnostics.Debug.WriteLine("[Dashboard] Starting background fee sync from server...");
                var result = await _feeSyncDown.SyncFeesFromServerAsync();
                System.Diagnostics.Debug.WriteLine($"[Dashboard] Fee sync done — {result.Message}");

                if (result.Success && (result.NewCount > 0 || result.UpdatedCount > 0))
                {
                    LoadDashboardData();
                }

                await CheckForUnsyncedRecordsAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Dashboard] Fee sync error: {ex.Message}");
            }
        }

        private async Task CheckForUnsyncedRecordsAsync()
        {
            if (_localDb == null) return;

            try
            {
                var unsyncedHealth = await _localDb.GetUnsyncedHealthAsync();
                var unsyncedAttendance = await _localDb.GetUnsyncedAttendanceAsync();
                var unsyncedFees = await _localDb.GetUnsyncedFeesAsync();

                int totalUnsynced = (unsyncedHealth?.Count ?? 0) +
                                    (unsyncedAttendance?.Count ?? 0) +
                                    (unsyncedFees?.Count ?? 0);

                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    if (totalUnsynced > 0)
                    {
                        if (UnsyncedDataTitleLabel != null)
                            UnsyncedDataTitleLabel.Text = LocalizationService.Instance.Translate("unsynced_title") ?? "Unsynced Offline Changes";

                        if (SyncToastDescriptionLabel != null)
                        {
                            string localizedBase = LocalizationService.Instance.Translate("unsynced_desc_count");
                            if (string.IsNullOrEmpty(localizedBase))
                            {
                                localizedBase = "Tap here to synchronize {0} offline updates.";
                            }
                            SyncToastDescriptionLabel.Text = string.Format(localizedBase, totalUnsynced);
                        }

                        if (SyncToastBanner != null)
                            SyncToastBanner.IsVisible = true;
                    }
                    else
                    {
                        if (SyncToastDescriptionLabel != null && SyncToastDescriptionLabel.Text.Contains("🔄"))
                        {
                            SyncToastDescriptionLabel.Text = LocalizationService.Instance.Translate("sync_success_desc") ?? "✅ Database is fully synchronized.";
                            await Task.Delay(3000);
                        }

                        if (SyncToastBanner != null)
                            SyncToastBanner.IsVisible = false;
                    }
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Dashboard] Sync Check Error: {ex.Message}");
            }
        }

        private async void OnSyncToastTapped(object sender, EventArgs e)
        {
            if (_isProcessingTap || _syncService == null || _localDb == null || SyncToastBanner == null) return;
            if (SyncToastDescriptionLabel != null && SyncToastDescriptionLabel.Text.Contains("🔄")) return;

            _isProcessingTap = true;

            try
            {
                await SyncToastBanner.ScaleTo(0.95, 80, Easing.CubicOut);
                await SyncToastBanner.ScaleTo(1.0, 80, Easing.CubicIn);

                SyncUploadResult result = await _syncService.TrySyncAsync();

                if (result.Success)
                {
                    LoadDashboardData();
                    await Task.Delay(500);
                    await _localDb.DebugCheckAttendanceSyncStatusAsync();

                    var unsyncedHealth = await _localDb.GetUnsyncedHealthAsync();
                    var unsyncedAttendance = await _localDb.GetUnsyncedAttendanceAsync();
                    var unsyncedFees = await _localDb.GetUnsyncedFeesAsync();

                    int totalLeft = (unsyncedHealth?.Count ?? 0) +
                                    (unsyncedAttendance?.Count ?? 0) +
                                    (unsyncedFees?.Count ?? 0);

                    if (totalLeft == 0)
                    {
                        await Task.Delay(1000);
                        await SyncToastBanner.FadeTo(0, 250, Easing.CubicIn);
                        SyncToastBanner.IsVisible = false;
                        SyncToastBanner.Opacity = 1;
                    }
                    else if (SyncToastDescriptionLabel != null)
                    {
                        SyncToastDescriptionLabel.Text = $"⚠️ Verification note: {totalLeft} entries remain unsynced.";
                    }
                }
                else
                {
                    await Task.WhenAll(
                        SyncToastBanner.TranslateTo(-10, 0, 50, Easing.Linear),
                        SyncToastBanner.TranslateTo(10, 0, 50, Easing.Linear)
                    );
                    await Task.WhenAll(
                        SyncToastBanner.TranslateTo(-5, 0, 50, Easing.Linear),
                        SyncToastBanner.TranslateTo(0, 0, 50, Easing.Linear)
                    );
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Dashboard] Sync Upload Fault: {ex.Message}");
            }
            finally
            {
                _isProcessingTap = false;
            }
        }

        private void SyncService_OnStatusChanged(string currentStatusMessage)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (SyncToastDescriptionLabel != null)
                {
                    SyncToastDescriptionLabel.Text = currentStatusMessage;
                }
            });
        }

        private void OnFeeDownloadStatusChanged(string message)
        {
            System.Diagnostics.Debug.WriteLine($"[FeeSync Silent Trace Log] {message}");

            if (message.Contains("✅") || message.Contains("up to date"))
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    LoadDashboardData();
                });
            }
        }

        private async void OnConnectivityChanged(object sender, ConnectivityChangedEventArgs e)
        {
            await UpdateStatusIndicator();

            if (e.NetworkAccess == NetworkAccess.Internet)
            {
                System.Diagnostics.Debug.WriteLine("[Dashboard] Internet restored — checking background sync...");
                await TrySyncFeesFromServerAsync();
            }
        }

        private async Task UpdateStatusIndicator()
        {
            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            {
                StatusDot.Fill = Colors.Gray;
                return;
            }

            bool isApiUp = await CheckApiStatus();
            StatusDot.Fill = isApiUp ? Colors.LimeGreen : Colors.Orange;
        }

        private async Task<bool> CheckApiStatus()
        {
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
                var response = await client.GetAsync("https://your-api-url.com/health");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        private void OnDashboardViewUnloaded(object? sender, EventArgs e)
        {
            this.Loaded -= OnDashboardViewLoaded;
            this.Unloaded -= OnDashboardViewUnloaded;
            Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;

            if (_syncService != null)
            {
                _syncService.OnStatusChanged -= SyncService_OnStatusChanged;
            }

            if (_feeSyncDown != null)
            {
                _feeSyncDown.OnStatusChanged -= OnFeeDownloadStatusChanged;
            }
        }
    }
}