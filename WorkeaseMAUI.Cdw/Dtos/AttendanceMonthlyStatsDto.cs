namespace WorkeaseMAUI.Cdw.Dtos
{
    public class AttendanceMonthlyStatsDto
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public int TotalChildren { get; set; }
        public int TotalPresent { get; set; }
        public int TotalAbsent { get; set; }
        public int TotalRecorded { get; set; }
        public int TodayPresent { get; set; }
        public double TodayAttendancePercentage { get; set; }

        public string PercentageDisplay =>
            $"{TodayAttendancePercentage}%";
        public string TodayDisplay =>
            $"{TodayPresent} / {TotalChildren}";
    }
}
