using SQLite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WorkeaseMAUI.Cdw.Dtos;
using WorkeaseMAUI.Cdw.Models;

namespace WorkeaseMAUI.Cdw.Services
{
    public class LocalDatabase
    {
        private SQLiteAsyncConnection? _db;
        private bool _initialized = false;

        // ── Initialize ────────────────────────────────────────────
        public async Task InitAsync()
        {
            if (_initialized) return;

            var dbPath = Path.Combine(
                FileSystem.AppDataDirectory, "workease.db");

            _db = new SQLiteAsyncConnection(dbPath,
                SQLiteOpenFlags.ReadWrite |
                SQLiteOpenFlags.Create |
                SQLiteOpenFlags.SharedCache);

            // Create all tables if they don't exist
            await _db.CreateTableAsync<LocalUserProfile>();
            await _db.CreateTableAsync<LocalCenter>();
            await _db.CreateTableAsync<LocalChild>();
            await _db.CreateTableAsync<LocalHealthRecord>();
            await _db.CreateTableAsync<LocalAttendanceRecord>();
            await _db.CreateTableAsync<LocalFeeRecord>();
            await _db.CreateTableAsync<LocalSyncMeta>();

            _initialized = true;
        }

        /// <summary>
        /// SECURITY CONTROLLER: Safely tears down the active SQLite workspace connection handle, 
        /// deletes the hardware engine binary file from path, and runs schema reconstruction.
        /// </summary>
        public async Task PurgeLocalDatabaseAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("[LocalDB] Initiating secure multi-table data layout purge block loop...");

                if (_db != null)
                {
                    // 1. Force close the inner raw physical connection handle to prevent app locking crashes
                    await _db.CloseAsync();
                    _db = null;
                }

                // 2. Clear out instance visibility runtime flags
                _initialized = false;

                // 3. Extract path details and explicitly purge the application disk canvas file
                var dbPath = Path.Combine(FileSystem.AppDataDirectory, "workease.db");
                if (File.Exists(dbPath))
                {
                    File.Delete(dbPath);
                    System.Diagnostics.Debug.WriteLine("[LocalDB] Database binary file discarded from path cache successfully.");
                }

                // 4. Force reconstruct an empty structure schema loop template instantly
                await InitAsync();
                System.Diagnostics.Debug.WriteLine("[LocalDB] Empty secure dataset structure reconstructed successfully.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[LocalDB] CRITICAL ERROR executing hard storage purge lifecycle: " + ex.Message);
                throw;
            }
        }

        // ── SYNC META — tracks download status ────────────────────

        public async Task SetMetaAsync(string key, string value)
        {
            await InitAsync();
            var existing = await _db!.Table<LocalSyncMeta>()
                                     .FirstOrDefaultAsync(m => m.Key == key);
            if (existing is null)
            {
                await _db.InsertAsync(new LocalSyncMeta
                {
                    Key = key,
                    Value = value,
                    LastUpdated = DateTime.UtcNow
                });
            }
            else
            {
                existing.Value = value;
                existing.LastUpdated = DateTime.UtcNow;
                await _db.UpdateAsync(existing);
            }
        }

        public async Task<string?> GetMetaAsync(string key)
        {
            await InitAsync();
            var meta = await _db!.Table<LocalSyncMeta>()
                                     .FirstOrDefaultAsync(m => m.Key == key);
            return meta?.Value;
        }

        public async Task<bool> IsInitialDownloadDoneAsync()
        {
            var value = await GetMetaAsync("initial_download_done");
            return value == "true";
        }

        public async Task MarkInitialDownloadDoneAsync()
        {
            await SetMetaAsync("initial_download_done", "true");
            await SetMetaAsync("initial_download_at",
                DateTime.UtcNow.ToString("O"));
        }

        public async Task<DateTime?> GetInitialDownloadDateAsync()
        {
            var value = await GetMetaAsync("initial_download_at");
            if (value is null) return null;
            return DateTime.Parse(value);
        }

        public async Task SaveUserProfileAsync(LocalUserProfile profile)
        {
            await InitAsync();
            await _db!.InsertOrReplaceAsync(profile);
        }

        public async Task<LocalUserProfile?> GetUserProfileAsync()
        {
            await InitAsync();
            return await _db!.Table<LocalUserProfile>()
                             .FirstOrDefaultAsync();
        }

        public async Task SaveCenterAsync(LocalCenter center)
        {
            await InitAsync();
            await _db!.InsertOrReplaceAsync(center);
        }

        public async Task<LocalCenter?> GetCenterAsync()
        {
            await InitAsync();
            return await _db!.Table<LocalCenter>().FirstOrDefaultAsync();
        }

        // ── CHILD METHODS ─────────────────────────────────────────

        public async Task SaveChildrenAsync(List<LocalChild> children)
        {
            await InitAsync();
            foreach (var c in children)
                await _db!.InsertOrReplaceAsync(c);
        }

        public async Task<List<LocalChild>> GetChildrenAsync()
        {
            await InitAsync();
            return await _db!.Table<LocalChild>()
                             .OrderBy(c => c.ChildFullName)
                             .ToListAsync();
        }

        public async Task<LocalChild?> GetChildByIdAsync(int childId)
        {
            await InitAsync();
            return await _db!.Table<LocalChild>()
                             .FirstOrDefaultAsync(c => c.ChildId == childId);
        }

        // ── ADDED METHOD FOR ADDHEALTH VIEW ──────────────────────────
        public async Task<List<ChildSummaryDto>> GetAllChildrenSummariesAsync()
        {
            await InitAsync();

            var localChildren = await _db!.Table<LocalChild>()
                                          .Where(c => c.ChildIsActive)
                                          .OrderBy(c => c.ChildFullName)
                                          .ToListAsync();

            return localChildren.Select(c => new ChildSummaryDto
            {
                ChildId = c.ChildId,
                ChildFullName = c.ChildFullName ?? string.Empty,
                ChildGender = c.ChildGender ?? string.Empty,
                ChildAddress = c.ChildAddress ?? string.Empty,
                ChildBirthDate = c.ChildBirthDate,
                CenterId = c.CenterId,
                CenterName = c.CenterName ?? string.Empty,
                ChildEnrolledDate = c.ChildEnrolledDate,
                ChildIsActive = c.ChildIsActive,
                ChildUpdatedDate = c.ChildUpdatedDate
            }).ToList();
        }

        // ── HEALTH RECORDS ────────────────────────────────────────

        public async Task SaveHealthRecordsFromServerAsync(List<LocalHealthRecord> records)
        {
            await InitAsync();
            foreach (var r in records)
            {
                var existing = await _db!.Table<LocalHealthRecord>()
                                         .FirstOrDefaultAsync(h => h.ServerHealthRecordId == r.ServerHealthRecordId);
                if (existing is null)
                    await _db.InsertAsync(r);
                else
                {
                    r.LocalId = existing.LocalId;
                    await _db.UpdateAsync(r);
                }
            }
        }

        public async Task<int> AddHealthRecordAsync(LocalHealthRecord record)
        {
            await InitAsync();
            record.IsSynced = false;
            record.SyncAction = "create";
            record.CreatedAt = DateTime.UtcNow;
            record.UpdatedAt = DateTime.UtcNow;
            await _db!.InsertAsync(record);
            return record.LocalId;
        }

        public async Task UpdateHealthRecordAsync(LocalHealthRecord record)
        {
            await InitAsync();
            record.IsSynced = false;
            record.SyncAction = record.ServerHealthRecordId.HasValue ? "update" : "create";
            record.UpdatedAt = DateTime.UtcNow;
            await _db!.UpdateAsync(record);
        }

        public async Task DeleteHealthRecordAsync(LocalHealthRecord record)
        {
            await InitAsync();
            if (record.ServerHealthRecordId.HasValue)
            {
                record.SyncAction = "delete";
                record.IsSynced = false;
                record.UpdatedAt = DateTime.UtcNow;
                await _db!.UpdateAsync(record);
            }
            else
            {
                await _db!.DeleteAsync(record);
            }
        }

        public async Task<List<LocalHealthRecord>> GetHealthByChildAsync(int childId)
        {
            await InitAsync();
            return await _db!.Table<LocalHealthRecord>()
                             .Where(h => h.ChildId == childId && h.SyncAction != "delete")
                             .OrderByDescending(h => h.HealthRecordDate)
                             .ToListAsync();
        }

        public async Task<List<LocalHealthRecord>> GetUnsyncedHealthAsync()
        {
            await InitAsync();
            return await _db!.Table<LocalHealthRecord>()
                             .Where(h => !h.IsSynced)
                             .ToListAsync();
        }

        // ── ATTENDANCE METHODS ────────────────────────────────────

        public async Task SaveAttendancesFromServerAsync(List<LocalAttendanceRecord> records)
        {
            await InitAsync();
            foreach (var r in records)
            {
                var existing = await _db!.Table<LocalAttendanceRecord>()
                                         .FirstOrDefaultAsync(a => a.ServerAttendanceId == r.ServerAttendanceId);
                if (existing is null)
                    await _db.InsertAsync(r);
                else
                {
                    r.LocalId = existing.LocalId;
                    await _db.UpdateAsync(r);
                }
            }
        }

        public async Task<int> AddAttendanceAsync(LocalAttendanceRecord record)
        {
            await InitAsync();

            var all = await _db!.Table<LocalAttendanceRecord>().ToListAsync();

            var existing = all.FirstOrDefault(a =>
                a.ChildId == record.ChildId &&
                a.AttendanceDate.Year == record.AttendanceDate.Year &&
                a.AttendanceDate.Month == record.AttendanceDate.Month &&
                a.AttendanceDate.Day == record.AttendanceDate.Day &&
                a.SyncAction != "delete");

            if (existing is not null)
            {
                existing.IsPresent = record.IsPresent;
                existing.IsSynced = false;
                existing.SyncAction = existing.ServerAttendanceId.HasValue ? "update" : "create";
                existing.UpdatedAt = DateTime.UtcNow;

                await _db.UpdateAsync(existing);
                return existing.LocalId;
            }

            record.IsSynced = false;
            record.SyncAction = "create";
            record.CreatedAt = DateTime.UtcNow;
            record.UpdatedAt = DateTime.UtcNow;
            await _db!.InsertAsync(record);

            return record.LocalId;
        }

        public async Task UpdateAttendanceAsync(LocalAttendanceRecord record)
        {
            await InitAsync();
            record.IsSynced = false;
            record.SyncAction = record.ServerAttendanceId.HasValue ? "update" : "create";
            record.UpdatedAt = DateTime.UtcNow;
            await _db!.UpdateAsync(record);
        }

        public async Task DeleteAttendanceAsync(LocalAttendanceRecord record)
        {
            await InitAsync();
            if (record.ServerAttendanceId.HasValue)
            {
                record.SyncAction = "delete";
                record.IsSynced = false;
                record.UpdatedAt = DateTime.UtcNow;
                await _db!.UpdateAsync(record);
            }
            else
            {
                await _db!.DeleteAsync(record);
            }
        }

        public async Task<List<LocalAttendanceRecord>> GetAttendanceByChildAsync(int childId)
        {
            await InitAsync();
            return await _db!.Table<LocalAttendanceRecord>()
                             .Where(a => a.ChildId == childId && a.SyncAction != "delete")
                             .OrderByDescending(a => a.AttendanceDate)
                             .ToListAsync();
        }

        public async Task<List<LocalAttendanceRecord>> GetUnsyncedAttendanceAsync()
        {
            await InitAsync();
            return await _db!.Table<LocalAttendanceRecord>()
                             .Where(a => !a.IsSynced)
                             .ToListAsync();
        }

        public async Task<List<LocalAttendanceRecord>> GetAllAttendanceAsync()
        {
            await InitAsync();
            return await _db!.Table<LocalAttendanceRecord>()
                             .OrderByDescending(a => a.AttendanceDate)
                             .ToListAsync();
        }

        // ── FEE RECORDS ───────────────────────────────────────────

        public async Task SaveFeeRecordsFromServerAsync(List<LocalFeeRecord> records)
        {
            await InitAsync();
            foreach (var r in records)
            {
                var existing = await _db!.Table<LocalFeeRecord>()
                                         .FirstOrDefaultAsync(f => f.ServerFeeRecordId == r.ServerFeeRecordId);
                if (existing is null)
                    await _db.InsertAsync(r);
                else
                {
                    r.LocalId = existing.LocalId;
                    await _db.UpdateAsync(r);
                }
            }
        }

        public async Task<List<LocalAttendanceRecord>> GetFilteredAttendanceAsync(int day, int month, int year, int? childId = null)
        {
            await InitAsync();

            if (day < 1 || day > 31)
                throw new Exception("Day must be between 1 and 31.");
            if (month < 1 || month > 12)
                throw new Exception("Month must be between 1 and 12.");
            if (year < 2000 || year > 2100)
                throw new Exception("Please enter a valid year.");

            var all = await _db!.Table<LocalAttendanceRecord>()
                                 .Where(a => a.SyncAction != "delete")
                                 .ToListAsync();

            var filtered = all.Where(a =>
                a.AttendanceDate.Day == day &&
                a.AttendanceDate.Month == month &&
                a.AttendanceDate.Year == year)
                .ToList();

            if (childId.HasValue)
            {
                return filtered
                       .Where(a => a.ChildId == childId.Value)
                       .OrderByDescending(a => a.AttendanceDate)
                       .ToList();
            }

            return filtered
                   .GroupBy(a => a.ChildId)
                   .Select(g => g.OrderByDescending(a => a.AttendanceDate).First())
                   .OrderBy(a => a.ChildId)
                   .ToList();
        }

        public async Task<List<ChildAttendanceStatusDto>> GetChildrenAttendanceStatusAsync(int day, int month, int year)
        {
            await InitAsync();

            var children = await _db!.Table<LocalChild>()
                                     .Where(c => c.ChildIsActive)
                                     .OrderBy(c => c.ChildFullName)
                                     .ToListAsync();

            var attendance = await GetFilteredAttendanceAsync(day, month, year);

            var attendanceDict = attendance.GroupBy(a => a.ChildId)
                                           .ToDictionary(g => g.Key, g => g.First());

            return children.Select(c =>
            {
                attendanceDict.TryGetValue(c.ChildId, out var att);

                return new ChildAttendanceStatusDto
                {
                    ChildId = c.ChildId,
                    ChildFullName = c.ChildFullName,
                    ChildGender = c.ChildGender ?? string.Empty,
                    ChildBirthDate = c.ChildBirthDate,
                    CenterName = c.CenterName ?? string.Empty,
                    AttendanceLocalId = att?.LocalId ?? 0,
                    ServerAttendanceId = att?.ServerAttendanceId ?? 0,
                    IsPresent = att?.IsPresent ?? false,
                    IsRecorded = att is not null,
                    IsSynced = att?.IsSynced ?? true,
                    AttendanceDate = att?.AttendanceDate ?? DateTime.Now
                };
            }).ToList();
        }

        public async Task<List<LocalHealthRecord>> GetFilteredHealthAsync(int month, int year, int? childId = null)
        {
            await InitAsync();

            if (month < 1 || month > 12)
                throw new Exception("Month must be between 1 and 12.");
            if (year < 2000 || year > 2100)
                throw new Exception("Please enter a valid year.");

            var all = await _db!.Table<LocalHealthRecord>()
                                .Where(h => h.SyncAction != "delete")
                                .ToListAsync();

            var filtered = all.Where(h =>
                h.HealthRecordDate.Month == month &&
                h.HealthRecordDate.Year == year)
                .ToList();

            if (childId.HasValue)
            {
                return filtered
                       .Where(h => h.ChildId == childId.Value)
                       .OrderByDescending(h => h.HealthRecordDate)
                       .ToList();
            }

            return filtered
                   .GroupBy(h => h.ChildId)
                   .Select(g => g.OrderByDescending(h => h.HealthRecordDate).First())
                   .OrderBy(h => h.ChildId)
                   .ToList();
        }

        public async Task<List<HealthWithChildDto>> GetFilteredHealthWithChildAsync(int month, int year, int? childId = null)
        {
            await InitAsync();

            var records = await GetFilteredHealthAsync(month, year, childId);
            var children = await _db!.Table<LocalChild>().ToListAsync();
            var childDict = children.ToDictionary(c => c.ChildId);

            return records.Select(h =>
            {
                childDict.TryGetValue(h.ChildId, out var child);

                var heightM = h.HealthHeightCm > 0 ? h.HealthHeightCm / 100m : 0;
                var bmi = heightM > 0 ? Math.Round(h.HealthWeightKg / (heightM * heightM), 2) : 0;
                var bmiStatus = bmi switch
                {
                    0 => "No Data",
                    < 18.5m => "Underweight",
                    < 25.0m => "Normal",
                    _ => "Overweight"
                };

                return new HealthWithChildDto
                {
                    LocalId = h.LocalId,
                    ServerHealthRecordId = h.ServerHealthRecordId,
                    ChildId = h.ChildId,
                    HealthRecordDate = h.HealthRecordDate,
                    HealthWeightKg = h.HealthWeightKg,
                    HealthHeightCm = h.HealthHeightCm,
                    HealthNotes = h.HealthNotes,
                    Bmi = bmi,
                    BmiStatus = bmiStatus,
                    IsSynced = h.IsSynced,
                    SyncAction = h.SyncAction,
                    UpdatedAt = h.UpdatedAt,
                    ChildFullName = child?.ChildFullName ?? $"Child {h.ChildId}",
                    ChildGender = child?.ChildGender ?? string.Empty,
                    ChildBirthDate = child?.ChildBirthDate ?? DateTime.MinValue,
                    ChildAddress = child?.ChildAddress ?? string.Empty,
                    CenterName = child?.CenterName ?? string.Empty,
                };
            })
            .OrderBy(h => h.ChildFullName)
            .ToList();
        }

        public async Task<List<LocalChild>> SearchChildrenByNameAsync(string name)
        {
            await InitAsync();
            var all = await _db!.Table<LocalChild>()
                                .Where(c => c.ChildIsActive)
                                .ToListAsync();

            return all.Where(c => c.ChildFullName.Contains(name, StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.ChildFullName)
                .ToList();
        }

        public async Task<List<HealthWithChildDto>> GetChildAllHealthAsync(int childId)
        {
            await InitAsync();

            var records = await _db!.Table<LocalHealthRecord>()
                                    .Where(h => h.ChildId == childId && h.SyncAction != "delete")
                                    .ToListAsync();

            records = records.OrderByDescending(h => h.HealthRecordDate).ToList();
            var child = await GetChildByIdAsync(childId);

            return records.Select(h =>
            {
                var heightM = h.HealthHeightCm > 0 ? h.HealthHeightCm / 100m : 0;
                var bmi = heightM > 0 ? Math.Round(h.HealthWeightKg / (heightM * heightM), 2) : 0;
                var bmiStatus = bmi switch
                {
                    0 => "No Data",
                    < 18.5m => "Underweight",
                    < 25.0m => "Normal",
                    _ => "Overweight"
                };

                return new HealthWithChildDto
                {
                    LocalId = h.LocalId,
                    ServerHealthRecordId = h.ServerHealthRecordId,
                    ChildId = h.ChildId,
                    HealthRecordDate = h.HealthRecordDate,
                    HealthWeightKg = h.HealthWeightKg,
                    HealthHeightCm = h.HealthHeightCm,
                    HealthNotes = h.HealthNotes,
                    Bmi = bmi,
                    BmiStatus = bmiStatus,
                    IsSynced = h.IsSynced,
                    SyncAction = h.SyncAction,
                    UpdatedAt = h.UpdatedAt,
                    ChildFullName = child?.ChildFullName ?? $"Child {h.ChildId}",
                    ChildGender = child?.ChildGender ?? string.Empty,
                    ChildBirthDate = child?.ChildBirthDate ?? DateTime.MinValue,
                    ChildAddress = child?.ChildAddress ?? string.Empty,
                    CenterName = child?.CenterName ?? string.Empty,
                };
            }).ToList();
        }

        public async Task MarkFeeAsPaidAsync(LocalFeeRecord record)
        {
            await InitAsync();

            record.IsPaid = true;
            record.PaidDate = DateTime.UtcNow;
            record.IsSynced = false;
            record.SyncAction = record.ServerFeeRecordId.HasValue ? "update" : "create";
            record.UpdatedAt = DateTime.UtcNow;

            await _db!.UpdateAsync(record);

            if (record.FeeMonthlyAmount > 100)
            {
                await MarkPreviousFeesAsPaidAsync(record.ChildId, record.FeeMonth, record.FeeYear);
            }
        }

        private async Task MarkPreviousFeesAsPaidAsync(int childId, int currentMonth, int currentYear)
        {
            await InitAsync();

            var allFees = await _db!.Table<LocalFeeRecord>()
                                    .Where(f => f.ChildId == childId)
                                    .ToListAsync();

            var previousUnpaid = allFees.Where(f =>
                !f.IsPaid &&
                (f.FeeYear < currentYear ||
                (f.FeeYear == currentYear && f.FeeMonth < currentMonth)))
                .ToList();

            if (!previousUnpaid.Any()) return;

            foreach (var prev in previousUnpaid)
            {
                prev.IsPaid = true;
                prev.PaidDate = DateTime.UtcNow;
                prev.IsOverdue = false;
                prev.IsSynced = false;
                prev.SyncAction = prev.ServerFeeRecordId.HasValue ? "update" : "create";
                prev.UpdatedAt = DateTime.UtcNow;

                await _db!.UpdateAsync(prev);
            }
        }

        public async Task<List<LocalFeeRecord>> GetFeesByChildAsync(int childId)
        {
            await InitAsync();
            return await _db!.Table<LocalFeeRecord>()
                             .Where(f => f.ChildId == childId)
                             .OrderByDescending(f => f.FeeYear)
                             .ThenByDescending(f => f.FeeMonth)
                             .ToListAsync();
        }

        public async Task<List<LocalFeeRecord>> GetFilteredFeesAsync(int? month = null, int? year = null, int? childId = null, string? receiptNo = null)
        {
            await InitAsync();
            var all = await _db!.Table<LocalFeeRecord>().ToListAsync();

            if (!string.IsNullOrWhiteSpace(receiptNo))
            {
                return all.Where(f => f.FeeReceiptNo.Contains(receiptNo.Trim(), StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(f => f.FeeYear)
                    .ThenByDescending(f => f.FeeMonth)
                    .ToList();
            }

            if (childId.HasValue)
            {
                var childRecords = all.Where(f => f.ChildId == childId.Value);

                if (month.HasValue) childRecords = childRecords.Where(f => f.FeeMonth == month.Value);
                if (year.HasValue) childRecords = childRecords.Where(f => f.FeeYear == year.Value);

                return childRecords.OrderByDescending(f => f.FeeYear).ThenByDescending(f => f.FeeMonth).ToList();
            }

            if (month.HasValue && year.HasValue)
            {
                return all.Where(f => f.FeeMonth == month.Value && f.FeeYear == year.Value)
                       .GroupBy(f => f.ChildId)
                       .Select(g => g.OrderByDescending(f => f.FeeYear).ThenByDescending(f => f.FeeMonth).First())
                       .OrderBy(f => f.ChildId)
                       .ToList();
            }

            if (year.HasValue)
            {
                return all.Where(f => f.FeeYear == year.Value)
                       .GroupBy(f => f.ChildId)
                       .Select(g => g.OrderByDescending(f => f.FeeYear).ThenByDescending(f => f.FeeMonth).First())
                       .OrderBy(f => f.ChildId)
                       .ToList();
            }

            return all.GroupBy(f => f.ChildId)
                   .Select(g => g.OrderByDescending(f => f.FeeYear).ThenByDescending(f => f.FeeMonth).First())
                   .OrderBy(f => f.ChildId)
                   .ToList();
        }

        public async Task<List<FeeWithChildDto>> GetFilteredFeesWithChildAsync(int? month = null, int? year = null, int? childId = null, string? receiptNo = null)
        {
            await InitAsync();

            var fees = await GetFilteredFeesAsync(month, year, childId, receiptNo);
            var children = await _db!.Table<LocalChild>().ToListAsync();
            var childDict = children.ToDictionary(c => c.ChildId);

            return fees.Select(f =>
            {
                childDict.TryGetValue(f.ChildId, out var child);

                return new FeeWithChildDto
                {
                    LocalId = f.LocalId,
                    ServerFeeRecordId = f.ServerFeeRecordId,
                    ChildId = f.ChildId,
                    FeeReceiptNo = f.FeeReceiptNo,
                    FeeMonth = f.FeeMonth,
                    FeeYear = f.FeeYear,
                    FeeMonthlyAmount = f.FeeMonthlyAmount,
                    IsPaid = f.IsPaid,
                    PaidDate = f.PaidDate,
                    DueDate = f.DueDate,
                    IsOverdue = f.IsOverdue,
                    IsSynced = f.IsSynced,
                    SyncAction = f.SyncAction,
                    UpdatedAt = f.UpdatedAt,
                    ChildFullName = child?.ChildFullName ?? $"Child {f.ChildId}",
                    ChildGender = child?.ChildGender ?? string.Empty,
                    ChildBirthDate = child?.ChildBirthDate ?? DateTime.MinValue,
                    ChildAddress = child?.ChildAddress ?? string.Empty,
                    CenterName = child?.CenterName ?? string.Empty
                };
            })
            .OrderBy(f => f.ChildFullName)
            .ToList();
        }

        public async Task<LocalFeeRecord?> GetFeeRecordByIdAsync(int id)
        {
            await InitAsync();
            return await _db!.Table<LocalFeeRecord>().FirstOrDefaultAsync(f => f.LocalId == id);
        }

        public async Task<List<FeeWithChildDto>> SearchFeesByChildNameAsync(string name, int? month = null, int? year = null)
        {
            await InitAsync();

            var children = await SearchChildrenByNameAsync(name);
            if (!children.Any()) return new List<FeeWithChildDto>();

            var topChild = children.First();

            return await GetFilteredFeesWithChildAsync(month: month, year: year, childId: topChild.ChildId);
        }

        public async Task<FeeCalculatedLocalDto> GetFeeCalculatedByChildAsync(int childId)
        {
            await InitAsync();

            var fees = await _db!.Table<LocalFeeRecord>()
                                 .Where(f => f.ChildId == childId)
                                 .ToListAsync();

            fees = fees.OrderBy(f => f.FeeYear).ThenBy(f => f.FeeMonth).ToList();

            decimal totalPaid = 0;
            decimal totalOverdue = 0;
            decimal totalRemaining = 0;

            for (int i = 0; i < fees.Count; i++)
            {
                var fee = fees[i];
                var nextFee = i + 1 < fees.Count ? fees[i + 1] : null;

                bool absorbedByNextMonth = nextFee is not null
                                        && nextFee.IsPaid
                                        && nextFee.FeeMonthlyAmount < nextFee.FeeMonthlyAmount * 2;

                if (fee.IsPaid) totalPaid += fee.FeeMonthlyAmount;
                else if (absorbedByNextMonth) totalPaid += fee.FeeMonthlyAmount;
                else
                {
                    totalRemaining += fee.FeeMonthlyAmount;
                    if (fee.IsOverdue) totalOverdue += fee.FeeMonthlyAmount;
                }
            }

            return new FeeCalculatedLocalDto
            {
                ChildId = childId,
                FeeTotalAmountPaid = totalPaid,
                FeeTotalAmountOverdue = totalOverdue,
                FeeTotalRemaining = totalRemaining
            };
        }

        public async Task<FeeCenterSummaryDto> GetFeeSummaryByCenterAsync()
        {
            await InitAsync();

            var children = await _db!.Table<LocalChild>()
                                     .Where(c => c.ChildIsActive)
                                     .ToListAsync();

            var allFees = await _db!.Table<LocalFeeRecord>().ToListAsync();
            var childSummaries = new List<FeeChildSummaryLocalDto>();

            foreach (var child in children)
            {
                var childFees = allFees.Where(f => f.ChildId == child.ChildId)
                                        .OrderBy(f => f.FeeYear)
                                        .ThenBy(f => f.FeeMonth)
                                        .ToList();

                decimal totalPaid = 0;
                decimal totalOverdue = 0;
                decimal totalRemaining = 0;

                for (int i = 0; i < childFees.Count; i++)
                {
                    var fee = childFees[i];
                    var nextFee = i + 1 < childFees.Count ? childFees[i + 1] : null;

                    bool absorbedByNextMonth = nextFee is not null
                                            && nextFee.IsPaid
                                            && nextFee.FeeMonthlyAmount < nextFee.FeeMonthlyAmount * 2;

                    if (fee.IsPaid) totalPaid += fee.FeeMonthlyAmount;
                    else if (absorbedByNextMonth) totalPaid += fee.FeeMonthlyAmount;
                    else
                    {
                        totalRemaining += fee.FeeMonthlyAmount;
                        if (fee.IsOverdue) totalOverdue += fee.FeeMonthlyAmount;
                    }
                }

                childSummaries.Add(new FeeChildSummaryLocalDto
                {
                    ChildId = child.ChildId,
                    ChildFullName = child.ChildFullName,
                    ChildGender = child.ChildGender,
                    TotalFeeRecords = childFees.Count,
                    PaidCount = childFees.Count(f => f.IsPaid),
                    UnpaidCount = childFees.Count(f => !f.IsPaid),
                    OverdueCount = childFees.Count(f => f.IsOverdue && !f.IsPaid),
                    FeeTotalAmountPaid = totalPaid,
                    FeeTotalAmountOverdue = totalOverdue,
                    FeeTotalRemaining = totalRemaining
                });
            }

            return new FeeCenterSummaryDto
            {
                TotalChildren = children.Count,
                TotalPaidChildren = childSummaries.Count(c => c.FeeTotalRemaining == 0 && c.TotalFeeRecords > 0),
                TotalUnpaidChildren = childSummaries.Count(c => c.FeeTotalRemaining > 0),
                TotalOverdueChildren = childSummaries.Count(c => c.OverdueCount > 0),
                OverallTotalPaid = childSummaries.Sum(c => c.FeeTotalAmountPaid),
                OverallTotalOverdue = childSummaries.Sum(c => c.FeeTotalAmountOverdue),
                OverallTotalRemaining = childSummaries.Sum(c => c.FeeTotalRemaining),
                ChildSummaries = childSummaries.OrderBy(c => c.ChildFullName).ToList()
            };
        }

        public async Task<FeeCenterSummaryDto> GetFeeSummaryByCenterForMonthAsync(int month, int year)
        {
            await InitAsync();

            var children = await _db!.Table<LocalChild>()
                                     .Where(c => c.ChildIsActive)
                                     .ToListAsync();

            var allFees = await _db!.Table<LocalFeeRecord>().ToListAsync();

            var monthFees = allFees.Where(f => f.FeeMonth == month && f.FeeYear == year).ToList();
            var childSummaries = new List<FeeChildSummaryLocalDto>();

            foreach (var child in children)
            {
                var childFees = monthFees.Where(f => f.ChildId == child.ChildId).ToList();
                if (!childFees.Any()) continue;

                var currentFee = childFees.OrderByDescending(f => f.FeeYear)
                                         .ThenByDescending(f => f.FeeMonth)
                                         .First();

                childSummaries.Add(new FeeChildSummaryLocalDto
                {
                    ChildId = child.ChildId,
                    ChildFullName = child.ChildFullName,
                    ChildGender = child.ChildGender,
                    TotalFeeRecords = childFees.Count,
                    PaidCount = childFees.Count(f => f.IsPaid),
                    UnpaidCount = childFees.Count(f => !f.IsPaid),
                    OverdueCount = childFees.Count(f => f.IsOverdue && !f.IsPaid),
                    FeeTotalAmountPaid = childFees.Where(f => f.IsPaid).Sum(f => f.FeeMonthlyAmount),
                    FeeTotalAmountOverdue = childFees.Where(f => f.IsOverdue && !f.IsPaid).Sum(f => f.FeeMonthlyAmount),
                    FeeTotalRemaining = childFees.Where(f => !f.IsPaid).Sum(f => f.FeeMonthlyAmount),
                    FeeRecordReceiptNo = !string.IsNullOrWhiteSpace(currentFee.FeeReceiptNo) ? currentFee.FeeReceiptNo : null,
                    CurrentFeeLocalId = currentFee.LocalId,
                    CurrentFeeIsPaid = currentFee.IsPaid
                });
            }

            return new FeeCenterSummaryDto
            {
                TotalChildren = children.Count,
                TotalPaidChildren = childSummaries.Count(c => c.UnpaidCount == 0 && c.TotalFeeRecords > 0),
                TotalUnpaidChildren = childSummaries.Count(c => c.UnpaidCount > 0),
                TotalOverdueChildren = childSummaries.Count(c => c.OverdueCount > 0),
                OverallTotalPaid = childSummaries.Sum(c => c.FeeTotalAmountPaid),
                OverallTotalOverdue = childSummaries.Sum(c => c.FeeTotalAmountOverdue),
                OverallTotalRemaining = childSummaries.Sum(c => c.FeeTotalRemaining),
                ChildSummaries = childSummaries.OrderBy(c => c.ChildFullName).ToList()
            };
        }

        public async Task<LocalFeeRecord?> GetFeeByLocalIdAsync(int localId)
        {
            await InitAsync();
            return await _db!.Table<LocalFeeRecord>().FirstOrDefaultAsync(f => f.LocalId == localId);
        }

        public async Task<List<LocalFeeRecord>> GetUnsyncedFeesAsync()
        {
            await InitAsync();
            return await _db!.Table<LocalFeeRecord>().Where(f => !f.IsSynced).ToListAsync();
        }

        public async Task MarkHealthSyncedAsync(int localId, int serverId)
        {
            await InitAsync();
            var record = await _db!.Table<LocalHealthRecord>().FirstOrDefaultAsync(h => h.LocalId == localId);
            if (record is null) return;

            if (record.SyncAction == "delete")
            {
                await _db.DeleteAsync(record);
                return;
            }

            record.IsSynced = true;
            record.ServerHealthRecordId = serverId;
            record.SyncAction = "update";
            await _db.UpdateAsync(record);
        }

        public async Task MarkAttendanceSyncedAsync(int localId, int serverId)
        {
            await InitAsync();
            var record = await _db!.Table<LocalAttendanceRecord>().FirstOrDefaultAsync(a => a.LocalId == localId);
            if (record is null) return;

            if (record.SyncAction == "delete")
            {
                await _db.DeleteAsync(record);
                return;
            }

            record.IsSynced = true;
            record.ServerAttendanceId = serverId;
            record.SyncAction = "update";
            await _db.UpdateAsync(record);
        }

        public async Task MarkFeeSyncedAsync(int localId, int serverId)
        {
            await InitAsync();
            var record = await _db!.Table<LocalFeeRecord>().FirstOrDefaultAsync(f => f.LocalId == localId);
            if (record is null) return;

            record.IsSynced = true;
            record.ServerFeeRecordId = serverId;
            record.SyncAction = "update";
            await _db.UpdateAsync(record);
        }

        public async Task ClearAllAsync()
        {
            await InitAsync();
            await _db!.DeleteAllAsync<LocalUserProfile>();
            await _db!.DeleteAllAsync<LocalCenter>();
            await _db!.DeleteAllAsync<LocalChild>();
            await _db!.DeleteAllAsync<LocalHealthRecord>();
            await _db!.DeleteAllAsync<LocalAttendanceRecord>();
            await _db!.DeleteAllAsync<LocalFeeRecord>();
            await _db!.DeleteAllAsync<LocalSyncMeta>();
        }

        public async Task DebugCheckAllTableCountsAsync()
        {
            await InitAsync();

            var counts = new Dictionary<string, int>
            {
                { "UserProfile", await _db!.Table<LocalUserProfile>().CountAsync() },
                { "Centers", await _db!.Table<LocalCenter>().CountAsync() },
                { "Children", await _db!.Table<LocalChild>().CountAsync() },
                { "HealthRecords", await _db!.Table<LocalHealthRecord>().CountAsync() },
                { "AttendanceRecords", await _db!.Table<LocalAttendanceRecord>().CountAsync() },
                { "FeeRecords", await _db!.Table<LocalFeeRecord>().CountAsync() },
                { "SyncMeta", await _db!.Table<LocalSyncMeta>().CountAsync() }
            };

            System.Diagnostics.Debug.WriteLine("=== DATABASE DATA CHECK ===");
            foreach (var count in counts)
            {
                System.Diagnostics.Debug.WriteLine($"{count.Key}: {count.Value} rows");
            }
            System.Diagnostics.Debug.WriteLine("===========================");
        }

        public async Task<Dictionary<string, int>> GetUnsyncedCountsAsync()
        {
            await InitAsync();

            var unsyncedBreakdown = new Dictionary<string, int>
            {
                { "HealthRecords", (await GetUnsyncedHealthAsync()).Count },
                { "AttendanceRecords", (await GetUnsyncedAttendanceAsync()).Count },
                { "FeeRecords", await _db!.Table<LocalFeeRecord>().Where(f => !f.IsSynced).CountAsync() }
            };

            return unsyncedBreakdown;
        }

        public async Task<AttendanceMonthlyStatsDto> GetMonthlyAttendanceStatsAsync(int month, int year)
        {
            await InitAsync();

            var children = await _db!.Table<LocalChild>()
                                     .Where(c => c.ChildIsActive)
                                     .ToListAsync();

            var all = await _db!.Table<LocalAttendanceRecord>().ToListAsync();

            var monthly = all.Where(a =>
                a.AttendanceDate.Month == month &&
                a.AttendanceDate.Year == year &&
                a.SyncAction != "delete")
                .ToList();

            int totalPresent = monthly.Count(a => a.IsPresent);
            int totalAbsent = monthly.Count(a => !a.IsPresent);
            int totalRecorded = monthly.Count;

            var today = DateTime.Today;
            var todayRecords = monthly.Where(a =>
                a.AttendanceDate.Day == today.Day &&
                a.AttendanceDate.Month == today.Month &&
                a.AttendanceDate.Year == today.Year)
                .ToList();

            int todayPresent = todayRecords.Count(a => a.IsPresent);
            int todayTotal = children.Count;

            double percentage = todayTotal > 0
                ? Math.Round((double)todayPresent / todayTotal * 100, 1)
                : 0;

            return new AttendanceMonthlyStatsDto
            {
                Month = month,
                Year = year,
                TotalChildren = children.Count,
                TotalPresent = totalPresent,
                TotalAbsent = totalAbsent,
                TotalRecorded = totalRecorded,
                TodayPresent = todayPresent,
                TodayAttendancePercentage = percentage
            };
        }

        public async Task<HealthMonthlyStatsDto> GetMonthlyHealthStatsAsync(int month, int year)
        {
            await InitAsync();

            var children = await _db!.Table<LocalChild>()
                                     .Where(c => c.ChildIsActive)
                                     .ToListAsync();

            var all = await _db!.Table<LocalHealthRecord>()
                                .Where(h => h.SyncAction != "delete")
                                .ToListAsync();

            var monthly = all.Where(h => h.HealthRecordDate.Month == month && h.HealthRecordDate.Year == year)
                             .GroupBy(h => h.ChildId)
                             .Select(g => g.OrderByDescending(h => h.HealthRecordDate).First())
                             .ToList();

            int normalCount = 0;
            int underweightCount = 0;
            int overweightCount = 0;
            int noDataCount = 0;

            foreach (var h in monthly)
            {
                if (h.HealthHeightCm <= 0 || h.HealthWeightKg <= 0)
                {
                    noDataCount++;
                    continue;
                }

                var heightM = h.HealthHeightCm / 100m;
                var bmi = h.HealthWeightKg / (heightM * heightM);

                if (bmi < 18.5m) underweightCount++;
                else if (bmi < 25.0m) normalCount++;
                else overweightCount++;
            }

            noDataCount += children.Count - monthly.Count;

            return new HealthMonthlyStatsDto
            {
                Month = month,
                Year = year,
                TotalChildren = children.Count,
                WeighedCount = monthly.Count,
                NormalCount = normalCount,
                UnderweightCount = underweightCount,
                OverweightCount = overweightCount,
                NoDataCount = noDataCount
            };
        }

        public async Task DebugCheckAttendanceSyncStatusAsync()
        {
            await InitAsync();

            try
            {
                var allAttendance = await _db!.Table<LocalAttendanceRecord>().ToListAsync();

                if (allAttendance == null || allAttendance.Count == 0)
                {
                    System.Diagnostics.Debug.WriteLine("=== ATTENDANCE DB CHECK ===");
                    System.Diagnostics.Debug.WriteLine("No attendance records found in the local database.");
                    System.Diagnostics.Debug.WriteLine("===============================");
                    return;
                }

                int syncedCount = allAttendance.Count(a => a.IsSynced);
                int unsyncedCount = allAttendance.Count(a => !a.IsSynced);

                System.Diagnostics.Debug.WriteLine("=== ATTENDANCE DB SYNC AUDIT ===");
                System.Diagnostics.Debug.WriteLine($"Total Attendance Rows : {allAttendance.Count}");
                System.Diagnostics.Debug.WriteLine($"Synced Records (Clean): {syncedCount}");
                System.Diagnostics.Debug.WriteLine($"Unsynced Records (Dirty): {unsyncedCount}");
                System.Diagnostics.Debug.WriteLine("=================================");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Debug Error] Failed to check attendance stats: {ex.Message}");
            }
        }

        public async Task<List<LocalFeeRecord>> GetAllFeeRecordsAsync()
        {
            await InitAsync();
            return await _db!.Table<LocalFeeRecord>().ToListAsync();
        }

        public async Task InsertFeeRecordAsync(LocalFeeRecord record)
        {
            await InitAsync();
            await _db!.InsertAsync(record);
        }

        public async Task UpdateFeeRecordAsync(LocalFeeRecord record)
        {
            await InitAsync();
            await _db!.UpdateAsync(record);
        }
    }
}