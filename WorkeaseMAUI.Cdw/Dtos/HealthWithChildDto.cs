namespace WorkeaseMAUI.Cdw.Dtos
{
    public class HealthWithChildDto
    {
        public int LocalId { get; set; }
        public int? ServerHealthRecordId { get; set; }
        public int ChildId { get; set; }
        public DateTime HealthRecordDate { get; set; }
        public decimal HealthWeightKg { get; set; }
        public decimal HealthHeightCm { get; set; }
        public string HealthNotes { get; set; }
        public decimal Bmi { get; set; }
        public string BmiStatus { get; set; }
        public bool IsSynced { get; set; }
        public string SyncAction { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string ChildFullName { get; set; }
        public string ChildGender { get; set; }
        public DateTime ChildBirthDate { get; set; }
        public string ChildAddress { get; set; }
        public string CenterName { get; set; }
    }
}