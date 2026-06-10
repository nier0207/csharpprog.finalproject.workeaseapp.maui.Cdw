using WorkeaseMAUI.Cdw.Dtos;
using WorkEaseMaui.Services;

namespace WorkeaseMAUI.Cdw.Services
{
    public class OfflineSyncUploadService
    {
        private readonly ApiService _api;
        private readonly LocalDatabase _localDb;
        private bool _isSyncing = false;

        public event Action<string>? OnStatusChanged;

        public OfflineSyncUploadService(ApiService api, LocalDatabase localDb)
        {
            _api = api;
            _localDb = localDb;
        }

        // Services/OfflineSyncUploadService.cs
        public async Task<SyncUploadResult> TrySyncAsync()
        {
            if (_isSyncing)
                return new SyncUploadResult { Success = false, Message = "Sync in progress." };

            _isSyncing = true;
            var result = new SyncUploadResult();

            try
            {
                var unsyncedHealth = await _localDb.GetUnsyncedHealthAsync();
                var unsyncedAttendance = await _localDb.GetUnsyncedAttendanceAsync();
                var unsyncedFees = await _localDb.GetUnsyncedFeesAsync();

                int total = unsyncedHealth.Count + unsyncedAttendance.Count + unsyncedFees.Count;

                if (total == 0)
                {
                    result.Success = true;
                    result.Message = "Everything is already synced.";
                    OnStatusChanged?.Invoke("✅ Everything is synced.");
                    return result;
                }

                OnStatusChanged?.Invoke($"Syncing {total} record(s)...");

                var payload = new SyncPayloadDto
                {
                    HealthRecords = unsyncedHealth.Select(h => new SyncHealthDto
                    {
                        LocalId = h.LocalId,              // ✅ send local ID
                        ServerHealthRecordId = h.ServerHealthRecordId,
                        ChildId = h.ChildId,
                        HealthRecordDate = h.HealthRecordDate,
                        HealthRecordWeigtKg = h.HealthWeightKg,
                        HealthRecordHeightCm = h.HealthHeightCm,
                        HealthRecordNotes = h.HealthNotes,
                        UpdatedAt = h.UpdatedAt,
                        SyncAction = h.SyncAction
                    }).ToList(),

                    AttendanceRecords = unsyncedAttendance.Select(a => new SyncAttendanceDto
                    {
                        LocalId = a.LocalId,            // ✅ send local ID
                        ServerAttendanceId = a.ServerAttendanceId,
                        ChildId = a.ChildId,
                        AttendanceDate = a.AttendanceDate,
                        IsPresent = a.IsPresent,
                        UpdatedAt = a.UpdatedAt,
                        SyncAction = a.SyncAction
                    }).ToList(),

                    FeeRecords = unsyncedFees.Select(f => new SyncFeeDto
                    {
                        LocalId = f.LocalId,           // ✅ send local ID
                        ServerFeeRecordId = f.ServerFeeRecordId,
                        ChildId = f.ChildId,
                        FeeRecordMonth = f.FeeMonth,
                        FeeRecordYear = f.FeeYear,
                        FeeRecordIsPaid = f.IsPaid,
                        FeeRecordPaidDate = f.PaidDate,
                        UpdatedAt = f.UpdatedAt,
                        SyncAction = f.SyncAction
                    }).ToList()
                };

                var syncResult = await _api.UploadOfflineDataAsync(payload);

                if (syncResult is null)
                {
                    result.Success = false;
                    result.Message = "Server did not respond.";
                    return result;
                }

                System.Diagnostics.Debug.WriteLine(
                    $"[SYNC] API returned — " +
                    $"HealthMaps: {syncResult.HealthIdMaps.Count}, " +
                    $"AttendanceMaps: {syncResult.AttendanceIdMaps.Count}, " +
                    $"FeeMaps: {syncResult.FeeIdMaps.Count}");

                // ── Mark synced using returned ID maps ────────────────────
                foreach (var map in syncResult.HealthIdMaps)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[SYNC] Health LocalId={map.LocalId} → ServerId={map.ServerId}");
                    await _localDb.MarkHealthSyncedAsync(map.LocalId, map.ServerId);
                }

                foreach (var map in syncResult.AttendanceIdMaps)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[SYNC] Attendance LocalId={map.LocalId} → ServerId={map.ServerId}");
                    await _localDb.MarkAttendanceSyncedAsync(map.LocalId, map.ServerId);
                }

                foreach (var map in syncResult.FeeIdMaps)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[SYNC] Fee LocalId={map.LocalId} → ServerId={map.ServerId}");
                    await _localDb.MarkFeeSyncedAsync(map.LocalId, map.ServerId);
                }

                // ── Mark "update" and "delete" actions that have no ID map
                // These already have ServerIds so API just updated/deleted them
                // ─────────────────────────────────────────────────────────

                // Health updates/deletes
                var healthUpdates = unsyncedHealth
                    .Where(h => h.SyncAction != "create"
                             && !syncResult.HealthIdMaps.Any(m => m.LocalId == h.LocalId))
                    .ToList();

                foreach (var h in healthUpdates)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[SYNC] Health update/delete LocalId={h.LocalId} marked synced");
                    await _localDb.MarkHealthSyncedAsync(h.LocalId, h.ServerHealthRecordId ?? 0);
                }

                // Attendance updates/deletes
                var attendanceUpdates = unsyncedAttendance
                    .Where(a => a.SyncAction != "create"
                             && !syncResult.AttendanceIdMaps.Any(m => m.LocalId == a.LocalId))
                    .ToList();

                foreach (var a in attendanceUpdates)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[SYNC] Attendance update/delete LocalId={a.LocalId} marked synced");
                    await _localDb.MarkAttendanceSyncedAsync(a.LocalId, a.ServerAttendanceId ?? 0);
                }

                // Fee updates/deletes
                var feeUpdates = unsyncedFees
                    .Where(f => f.SyncAction != "create"
                             && !syncResult.FeeIdMaps.Any(m => m.LocalId == f.LocalId))
                    .ToList();

                foreach (var f in feeUpdates)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[SYNC] Fee update/delete LocalId={f.LocalId} marked synced");
                    await _localDb.MarkFeeSyncedAsync(f.LocalId, f.ServerFeeRecordId ?? 0);
                }

                result.Success = syncResult.FailedCount == 0;
                result.SyncedCount = syncResult.SyncedCount;
                result.FailedCount = syncResult.FailedCount;
                result.Errors = syncResult.Errors;
                result.Message = result.Success
                    ? $"✅ Synced {syncResult.SyncedCount} record(s)!"
                    : $"⚠️ Synced {syncResult.SyncedCount}, failed {syncResult.FailedCount}";

                OnStatusChanged?.Invoke(result.Message);
                return result;
            }
            catch (HttpRequestException)
            {
                result.Success = false;
                result.Message = "No internet connection.";
                OnStatusChanged?.Invoke("🔴 Offline — will retry when connected.");
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = $"Sync error: {ex.Message}";
                return result;
            }
            finally
            {
                _isSyncing = false;
            }
        }
    }

    public class SyncUploadResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int SyncedCount { get; set; }
        public int FailedCount { get; set; }
        public List<string> Errors { get; set; } = new();
    }
}