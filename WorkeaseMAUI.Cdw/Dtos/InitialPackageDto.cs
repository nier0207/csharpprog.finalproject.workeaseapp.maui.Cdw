namespace WorkeaseMAUI.Cdw.Dtos
{
    public class InitialPackageDto
    {
        public UserProfileDto UserProfile { get; set; } = new();
        public string Role { get; set; } = string.Empty;
        public DateTime PackagedAt { get; set; }
        public CdwCenterDto? AssignedCenter { get; set; }
        public List<ChildSummaryDto> Children { get; set; } = new();
        public List<HealthRecordDto> HealthRecords { get; set; } = new();
        public List<AttendanceRecordDto> AttendanceRecords { get; set; } = new();
        public List<FeeRecordDto> FeeRecords { get; set; } = new();
    }
}
