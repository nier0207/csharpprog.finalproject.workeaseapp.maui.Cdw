namespace WorkeaseMAUI.Cdw.Dtos
{
    public class SyncResultDto
    {
        public int SyncedCount { get; set; }
        public int FailedCount { get; set; }
        public List<string> Errors { get; set; } = new();
        public DateTime SyncedAt { get; set; }
        public List<SyncIdMapDto> HealthIdMaps { get; set; } = new();
        public List<SyncIdMapDto> AttendanceIdMaps { get; set; } = new();
        public List<SyncIdMapDto> FeeIdMaps { get; set; } = new();
    }
}
