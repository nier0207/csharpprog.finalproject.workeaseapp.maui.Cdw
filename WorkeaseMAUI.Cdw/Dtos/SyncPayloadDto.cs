namespace WorkeaseMAUI.Cdw.Dtos
{
    public class SyncPayloadDto
    {
        public int CdwUserId { get; set; }
        public List<SyncHealthDto> HealthRecords { get; set; } = new();
        public List<SyncAttendanceDto> AttendanceRecords { get; set; } = new();
        public List<SyncFeeDto> FeeRecords { get; set; } = new();
    }
}
