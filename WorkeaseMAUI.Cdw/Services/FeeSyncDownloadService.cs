using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using WorkeaseMAUI.Cdw.Models;
using WorkeaseMAUI.Cdw.Services;

namespace WorkEaseMaui.Services
{
    public class FeeSyncDownloadService
    {
        private readonly ApiService _api;
        private readonly LocalDatabase _localDb;

        public event Action<string>? OnStatusChanged;

        public FeeSyncDownloadService(ApiService api, LocalDatabase localDb)
        {
            _api = api;
            _localDb = localDb;
        }

        // ── Main entry point ──────────────────────────────────────
        public async Task<FeeSyncDownloadResult> SyncFeesFromServerAsync()
        {
            var result = new FeeSyncDownloadResult();

            try
            {
                OnStatusChanged?.Invoke("📥 Checking for new fees...");

                // ── Step 1: Get all fees from server ──────────────
                var serverResult = await _api.DownloadNewFeesAsync();

                if (serverResult is null)
                {
                    result.Success = false;
                    result.Message = "Could not reach server.";
                    OnStatusChanged?.Invoke("🔴 Could not reach server.");
                    return result;
                }

                if (serverResult.Fees == null || !serverResult.Fees.Any())
                {
                    result.Success = true;
                    result.Message = "No fees to sync.";
                    OnStatusChanged?.Invoke("✅ Fees are up to date.");
                    return result;
                }

                System.Diagnostics.Debug.WriteLine($"[FeeSyncDown] Server returned {serverResult.Fees.Count} fee(s)");

                // ── Step 2: Get all local fees ────────────────────
                var localFees = await _localDb.GetAllFeeRecordsAsync() ?? new List<LocalFeeRecord>();

                // ✅ FIXED: Handled potential structural duplicate keys safely using a direct loop map assignment 
                // to prevent "Item with same key already added" crash exceptions.
                var localFeeDict = new Dictionary<int, LocalFeeRecord>();
                foreach (var fee in localFees.Where(f => f.ServerFeeRecordId.HasValue))
                {
                    localFeeDict[fee.ServerFeeRecordId!.Value] = fee;
                }

                int newCount = 0;
                int updatedCount = 0;
                int skippedCount = 0;

                foreach (var serverFee in serverResult.Fees)
                {
                    if (serverFee == null) continue;

                    // ── Check if exists locally ────────────────────
                    if (localFeeDict.TryGetValue(serverFee.FeeRecordId, out var localFee))
                    {
                        // ── Already exists locally ─────────────────
                        if (localFee.IsSynced && serverFee.FeeRecordUpdatedAt > localFee.UpdatedAt)
                        {
                            localFee.FeeMonth = serverFee.FeeRecordMonth;
                            localFee.FeeYear = serverFee.FeeRecordYear;
                            localFee.FeeMonthlyAmount = serverFee.FeeRecordTotalAmount;
                            localFee.IsPaid = serverFee.FeeRecordIsPaid;
                            localFee.PaidDate = serverFee.FeeRecordPaidDate;
                            localFee.DueDate = serverFee.FeeRecordDueDate;
                            localFee.IsOverdue = serverFee.FeeRecordIsOverdue;
                            localFee.FeeReceiptNo = serverFee.FeeRecordReceiptNo;
                            localFee.UpdatedAt = serverFee.FeeRecordUpdatedAt;
                            localFee.IsSynced = true;
                            localFee.SyncAction = "update";

                            await _localDb.UpdateFeeRecordAsync(localFee);
                            updatedCount++;

                            System.Diagnostics.Debug.WriteLine($"[FeeSyncDown] Updated local fee LocalId={localFee.LocalId}");
                        }
                        else if (!localFee.IsSynced)
                        {
                            // Local has pending changes — skip 
                            skippedCount++;
                            System.Diagnostics.Debug.WriteLine($"[FeeSyncDown] Skipped fee ServerId={serverFee.FeeRecordId} — local has pending changes");
                        }
                        else
                        {
                            skippedCount++;
                        }
                    }
                    else
                    {
                        // ── New fee not in local DB — insert it ────
                        var newLocalFee = new LocalFeeRecord
                        {
                            ServerFeeRecordId = serverFee.FeeRecordId,
                            ChildId = serverFee.ChildId,
                            FeeReceiptNo = serverFee.FeeRecordReceiptNo,
                            FeeMonth = serverFee.FeeRecordMonth,
                            FeeYear = serverFee.FeeRecordYear,
                            FeeMonthlyAmount = serverFee.FeeRecordTotalAmount,
                            IsPaid = serverFee.FeeRecordIsPaid,
                            PaidDate = serverFee.FeeRecordPaidDate,
                            DueDate = serverFee.FeeRecordDueDate,
                            IsOverdue = serverFee.FeeRecordIsOverdue,
                            IsSynced = true,
                            SyncAction = "update",
                            CreatedAt = serverFee.FeeRecordCreatedAt,
                            UpdatedAt = serverFee.FeeRecordUpdatedAt
                        };

                        await _localDb.InsertFeeRecordAsync(newLocalFee);
                        newCount++;

                        System.Diagnostics.Debug.WriteLine($"[FeeSyncDown] New fee inserted — ServerId={serverFee.FeeRecordId}");
                    }
                }

                // ── Step 3: Update last sync timestamp ────────────
                try
                {
                    await _localDb.SetMetaAsync("last_fee_sync", DateTime.UtcNow.ToString("O"));
                }
                catch (Exception metaEx)
                {
                    System.Diagnostics.Debug.WriteLine($"[FeeSyncDown] Non-blocking KeyValue metadata table sync crash: {metaEx.Message}");
                }

                result.Success = true;
                result.NewCount = newCount;
                result.UpdatedCount = updatedCount;
                result.SkippedCount = skippedCount;
                result.Message = $"✅ Fees synced — New: {newCount} | Updated: {updatedCount} | Skipped: {skippedCount}";

                OnStatusChanged?.Invoke(result.Message);
                return result;
            }
            catch (HttpRequestException)
            {
                result.Success = false;
                result.Message = "No internet connection.";
                OnStatusChanged?.Invoke("🔴 Offline — fees will sync when connected.");
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = $"Fee sync error: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"[FeeSyncDown] Global Service Failure Exception: {ex.Message}");
                OnStatusChanged?.Invoke("❌ Synchronize execution fault error.");
                return result;
            }
        }

        // ── Check if fee sync is needed ───────────────────────────
        // ✅ FIXED: Removed 24-hour time delay logic to force a fresh server check every single time
        public async Task<bool> IsFeeResyncNeededAsync()
        {
            System.Diagnostics.Debug.WriteLine("[FeeSyncDown] Bypassing time delays. Forcing immediate synchronization check...");
            return await Task.FromResult(true);
        }
    }

    public class FeeSyncDownloadResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int NewCount { get; set; }
        public int UpdatedCount { get; set; }
        public int SkippedCount { get; set; }
    }
}