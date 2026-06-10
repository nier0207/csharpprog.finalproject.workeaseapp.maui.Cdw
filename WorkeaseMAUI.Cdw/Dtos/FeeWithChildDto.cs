using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Dtos
{
    public class FeeWithChildDto
    {
        // ── Fee ───────────────────────────────────────────────────
        public int LocalId { get; set; }
        public int? ServerFeeRecordId { get; set; }
        public int ChildId { get; set; }
        public string FeeReceiptNo { get; set; } = string.Empty;
        public int FeeMonth { get; set; }
        public int FeeYear { get; set; }
        public decimal FeeMonthlyAmount { get; set; }
        public bool IsPaid { get; set; }
        public DateTime? PaidDate { get; set; }
        public DateTime DueDate { get; set; }
        public bool IsOverdue { get; set; }
        public bool IsSynced { get; set; }
        public string SyncAction { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }

        // ── Child ─────────────────────────────────────────────────
        public string ChildFullName { get; set; } = string.Empty;
        public string ChildGender { get; set; } = string.Empty;
        public DateTime ChildBirthDate { get; set; }
        public string ChildAddress { get; set; } = string.Empty;
        public string CenterName { get; set; } = string.Empty;

        // ── Computed ──────────────────────────────────────────────
        public string MonthName =>
            new DateTime(FeeYear, FeeMonth, 1).ToString("MMMM yyyy");

        public string StatusLabel =>
            IsPaid ? "Paid" :
            IsOverdue ? "Overdue" : "Unpaid";

        public Color StatusColor =>
            IsPaid ? Color.FromArgb("#27AE60") :
            IsOverdue ? Color.FromArgb("#E74C3C") :
                        Color.FromArgb("#E67E22");

        public string AmountDisplay =>
            $"₱{FeeMonthlyAmount:N2}";

        public string PaidDateDisplay =>
            PaidDate.HasValue
                ? PaidDate.Value.ToString("MMMM dd, yyyy")
                : "—";

        public string DueDateDisplay =>
            DueDate.ToString("MMMM dd, yyyy");

        public string SyncStatusLabel =>
            IsSynced ? "✅ Synced" :
            SyncAction == "create" ? "🟡 Pending Upload" :
            SyncAction == "update" ? "🟡 Pending Update" :
                                     "🟡 Unsynced";
    }
}
