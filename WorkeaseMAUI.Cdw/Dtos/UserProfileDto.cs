namespace WorkeaseMAUI.Cdw.Dtos
{
    public class UserProfileDto
    {
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string UserType { get; set; } = string.Empty;
        public int? CdwCenterId { get; set; }
    }
}
