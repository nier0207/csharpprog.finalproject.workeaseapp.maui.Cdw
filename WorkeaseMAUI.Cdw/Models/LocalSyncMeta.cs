using SQLite;

namespace WorkeaseMAUI.Cdw.Models
{
    [Table("SyncMeta")]
    internal class LocalSyncMeta
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    }
}
