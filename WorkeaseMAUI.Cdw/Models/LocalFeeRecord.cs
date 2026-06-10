using SQLite;

namespace WorkeaseMAUI.Cdw.Models
{
    [Table("FeeRecords")]
    public class LocalFeeRecord
    {
        [PrimaryKey, AutoIncrement]
        public int LocalId { get; set; }
        public int? ServerFeeRecordId { get; set; } // null until synced
        public int ChildId { get; set; }
        public string FeeReceiptNo { get; set; } = string.Empty;
        public int FeeMonth { get; set; }
        public int FeeYear { get; set; }
        public decimal FeeMonthlyAmount { get; set; }
        public bool IsPaid { get; set; }
        public DateTime? PaidDate { get; set; }
        public DateTime DueDate { get; set; }
        public bool IsOverdue { get; set; }
        public bool IsSynced { get; set; } = true; // fees come from server
        public string SyncAction { get; set; } = "update";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
