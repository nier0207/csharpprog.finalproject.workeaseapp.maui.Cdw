using SQLite;

namespace WorkeaseMAUI.Cdw.Models
{
    [Table("HealthRecords")]
    public class LocalHealthRecord
    {
        [PrimaryKey, AutoIncrement]
        public int LocalId { get; set; }
        public int? ServerHealthRecordId { get; set; } // null until synced
        public int ChildId { get; set; }
        public DateTime HealthRecordDate { get; set; }
        public decimal HealthWeightKg { get; set; }
        public decimal HealthHeightCm { get; set; }
        public string HealthNotes { get; set; } = string.Empty;
        public bool IsSynced { get; set; } = false;
        public string SyncAction { get; set; } = "create";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
