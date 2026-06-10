using System.ComponentModel;
using Workease.Services;

namespace WorkeaseMAUI.Cdw.Dtos
{
    // DTOs/LocalFeeDtos.cs
    public class FeeChildSummaryLocalDto : INotifyPropertyChanged
    {
        public int ChildId { get; set; }
        public string ChildFullName { get; set; } = string.Empty;
        public string ChildGender { get; set; } = string.Empty;
        public int TotalFeeRecords { get; set; }
        public int PaidCount { get; set; }
        public int UnpaidCount { get; set; }
        public int OverdueCount { get; set; }
        public decimal FeeTotalAmountPaid { get; set; }
        public decimal FeeTotalAmountOverdue { get; set; }
        public decimal FeeTotalRemaining { get; set; }
        public string? FeeRecordReceiptNo { get; set; }
        public int? CurrentFeeLocalId { get; set; }
        public bool CurrentFeeIsPaid { get; set; }

        // ✅ Raw status — language independent
        // "paid" | "overdue" | "unpaid"
        public string RawStatus =>
            UnpaidCount == 0 && TotalFeeRecords > 0 ? "paid" :
            OverdueCount > 0 ? "overdue" : "unpaid";

        // ✅ Localized — reads from LocalizationService
        public string StatusLabel
        {
            get
            {
                return RawStatus switch
                {
                    "paid" => LocalizationService.Instance.Translate("status_paid"),
                    "overdue" => LocalizationService.Instance.Translate("status_overdue"),
                    _ => LocalizationService.Instance.Translate("status_unpaid")
                };
            }
        }

        public Color StatusColor =>
            RawStatus == "paid" ? Color.FromArgb("#27AE60") :
            RawStatus == "overdue" ? Color.FromArgb("#E74C3C") :
                                     Color.FromArgb("#E67E22");

        public string TotalPaidDisplay => $"₱{FeeTotalAmountPaid:N2}";
        public string TotalOverdueDisplay => $"₱{FeeTotalAmountOverdue:N2}";
        public string TotalRemainingDisplay => $"₱{FeeTotalRemaining:N2}";

        // ✅ INotifyPropertyChanged so UI refreshes on language change
        public event PropertyChangedEventHandler? PropertyChanged;

        public void RefreshLocalization()
        {
            PropertyChanged?.Invoke(this,
                new PropertyChangedEventArgs(nameof(StatusLabel)));
        }
    }
}
