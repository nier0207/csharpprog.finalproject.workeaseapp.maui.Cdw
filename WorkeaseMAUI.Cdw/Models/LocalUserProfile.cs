using SQLite;

namespace WorkeaseMAUI.Cdw.Models
{
    [Table("UserProfile")]
    public class LocalUserProfile
    {
        [PrimaryKey]
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string UserType { get; set; } = string.Empty;
        public int? CenterId { get; set; }
    }
}
