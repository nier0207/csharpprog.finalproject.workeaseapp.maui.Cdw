using SQLite;

namespace WorkeaseMAUI.Cdw.Models
{
    [Table("Centers")]
    public class LocalCenter
    {
        [PrimaryKey]
        public int CdwCenterId { get; set; }
        public string CdwCenterName { get; set; } = string.Empty;
        public string CdwCenterLocation { get; set; } = string.Empty;
    }
}
