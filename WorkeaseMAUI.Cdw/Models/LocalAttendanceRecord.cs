using SQLite;

namespace WorkeaseMAUI.Cdw.Models
{
    [Table("AttendanceRecords")]
    public class LocalAttendanceRecord
    {
        [PrimaryKey, AutoIncrement]
        public int LocalId { get; set; }
        public int? ServerAttendanceId { get; set; }
        public int ChildId { get; set; }
        public DateTime AttendanceDate { get; set; }
        public bool IsPresent { get; set; }
        public bool IsSynced { get; set; } = false;
        public string SyncAction { get; set; } = "create";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
