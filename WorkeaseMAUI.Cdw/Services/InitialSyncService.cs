using WorkeaseMAUI.Cdw.Dtos;
using WorkeaseMAUI.Cdw.Models;
using WorkeaseMAUI.Cdw.Services;

namespace WorkEaseMaui.Services
{
    public class InitialSyncService
    {
        private readonly ApiService _api;
        private readonly LocalDatabase _localDb;

        public InitialSyncService(ApiService api, LocalDatabase localDb)
        {
            _api = api;
            _localDb = localDb;
        }

        // ── Main entry point ──────────────────────────────────────
        public async Task<InitialDownloadResult> RunAsync()
        {
            var result = new InitialDownloadResult();

            try
            {
                // Step 1 — Check if already done
                if (await _localDb.IsInitialDownloadDoneAsync())
                {
                    result.AlreadyDone = true;
                    result.Success = true;
                    result.Message = "Data already downloaded.";
                    return result;
                }

                // Step 2 — Call API
                result.Message = "Downloading data from server...";
                var package = await _api.GetInitialPackageAsync();

                if (package is null)
                {
                    result.Success = false;
                    result.Message = "No data received from server.";
                    return result;
                }

                // Step 3 — Save based on role
                result.Message = "Saving data locally...";

                // Always save user profile
                await _localDb.SaveUserProfileAsync(new LocalUserProfile
                {
                    UserId = package.UserProfile.UserId,
                    UserName = package.UserProfile.UserName,
                    UserEmail = package.UserProfile.UserEmail,
                    UserType = package.UserProfile.UserType,
                    CenterId = package.UserProfile.CdwCenterId
                });

                switch (package.Role)
                {
                    case "CDW":
                        await SaveCdwDataAsync(package, result);
                        break;
                }

                // Step 4 — Verify data was saved correctly
                result.Message = "Verifying data...";
                var verified = await VerifyDownloadAsync(package.Role,
                                                            package.UserProfile.CdwCenterId);

                if (!verified)
                {
                    result.Success = false;
                    result.Message = "Verification failed — data may be incomplete.";
                    return result;
                }

                // Step 5 — Mark as done
                await _localDb.MarkInitialDownloadDoneAsync();

                result.Success = true;
                result.ChildrenCount = result.ChildrenCount;
                result.HealthCount = result.HealthCount;
                result.AttendanceCount = result.AttendanceCount;
                result.FeeCount = result.FeeCount;
                result.Message = "Download complete and verified!";
                return result;
            }
            catch (HttpRequestException)
            {
                result.Success = false;
                result.Message = "No internet connection.";
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = $"Download failed: {ex.Message}";
                return result;
            }
        }

        // ── CDW: save center + children + records ─────────────────
        private async Task SaveCdwDataAsync(InitialPackageDto package,
                                             InitialDownloadResult result)
        {
            // Save center
            if (package.AssignedCenter is not null)
            {
                await _localDb.SaveCenterAsync(new LocalCenter
                {
                    CdwCenterId = package.AssignedCenter.CdwCenterId,
                    CdwCenterName = package.AssignedCenter.CdwCenterName,
                    CdwCenterLocation = package.AssignedCenter.CdwCenterLocation
                });
            }

            // Save children
            var localChildren = package.Children.Select(c => new LocalChild
            {
                ChildId = c.ChildId,
                ChildFullName = c.ChildFullName,
                ChildAddress = c.ChildAddress,
                ChildBirthDate = c.ChildBirthDate,
                ChildGender = c.ChildGender,
                CenterId = c.CenterId,
                CenterName = c.CenterName,
                ChildEnrolledDate = c.ChildEnrolledDate,
                ChildIsActive = c.ChildIsActive,
                ChildUpdatedDate = c.ChildUpdatedDate
            }).ToList();

            await _localDb.SaveChildrenAsync(localChildren);
            result.ChildrenCount = localChildren.Count;

            // Save health records — already synced (came from server)
            var localHealth = package.HealthRecords.Select(h => new LocalHealthRecord
            {
                ServerHealthRecordId = h.HealthRecordId,
                ChildId = h.ChildId,
                HealthRecordDate = h.HealthRecordDate,
                HealthWeightKg = h.HealthRecordWeightKg,
                HealthHeightCm = h.HealthRecordHeightCm,
                HealthNotes = h.HealthRecordNotes ?? string.Empty,
                IsSynced = true,  // came from server
                SyncAction = "update",
                CreatedAt = h.HealthRecordCreatedAt,
                UpdatedAt = h.HealthRecordUpdatedAt
            }).ToList();

            await _localDb.SaveHealthRecordsFromServerAsync(localHealth);
            result.HealthCount = localHealth.Count;

            // Save attendance records — already synced
            var localAttendance = package.AttendanceRecords.Select(a => new LocalAttendanceRecord
            {
                ServerAttendanceId = a.AttendanceRecordId,
                ChildId = a.ChildId,
                AttendanceDate = a.AttendanceRecordDate,
                IsPresent = a.AttendanceRecordIsPresent,
                IsSynced = true, // came from server
                SyncAction = "update",
                CreatedAt = a.AttendanceRecordCreatedAt,
                UpdatedAt = a.AttendanceRecordUpdatedAt
            }).ToList();

            await _localDb.SaveAttendancesFromServerAsync(localAttendance);
            result.AttendanceCount = localAttendance.Count;

            // Save fee records — already synced
            var localFees = package.FeeRecords.Select(f => new LocalFeeRecord
            {
                ServerFeeRecordId = f.FeeRecordId,
                ChildId = f.ChildId,
                FeeReceiptNo = f.FeeRecordReceiptNo,
                FeeMonth = f.FeeRecordMonth,
                FeeYear = f.FeeRecordYear,
                FeeMonthlyAmount = f.FeeRecordTotalAmount,
                IsPaid = f.FeeRecordIsPaid,
                PaidDate = f.FeeRecordPaidDate,
                DueDate = f.FeeRecordDueDate,
                IsOverdue = f.FeeRecordIsOverdue,
                IsSynced = true, // came from server
                SyncAction = "update",
                CreatedAt = f.FeeRecordCreatedAt,
                UpdatedAt = f.FeeRecordUpdatedAt
            }).ToList();

            await _localDb.SaveFeeRecordsFromServerAsync(localFees);
            result.FeeCount = localFees.Count;
        }

        // ── Verify data was actually saved ────────────────────────
        private async Task<bool> VerifyDownloadAsync(string role, int? centerId)
        {
            try
            {
                // Check user profile saved
                var profile = await _localDb.GetUserProfileAsync();
                if (profile is null)
                {
                    Console.WriteLine("❌ Verification failed: UserProfile not saved");
                    return false;
                }

                if (role == "CDW")
                {
                    // Check center saved
                    var center = await _localDb.GetCenterAsync();
                    if (center is null)
                    {
                        Console.WriteLine("❌ Verification failed: Center not saved");
                        return false;
                    }

                    // Check children saved
                    var children = await _localDb.GetChildrenAsync();
                    if (!children.Any())
                    {
                        // Center might be empty — not necessarily a failure
                        Console.WriteLine("⚠️ No children in center — might be empty");
                    }

                    Console.WriteLine($"✅ Verified: {children.Count} children saved");
                }

                Console.WriteLine("✅ Initial download verified successfully");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Verification error: {ex.Message}");
                return false;
            }
        }
    }

    // Result object returned to UI
    public class InitialDownloadResult
    {
        public bool Success { get; set; }
        public bool AlreadyDone { get; set; }
        public string Message { get; set; } = string.Empty;
        public int ChildrenCount { get; set; }
        public int HealthCount { get; set; }
        public int AttendanceCount { get; set; }
        public int FeeCount { get; set; }
    }
}