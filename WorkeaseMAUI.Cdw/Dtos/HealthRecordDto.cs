using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Dtos
{
    public class HealthRecordDto
    {
        public int HealthRecordId { get; set; }
        public int ChildId { get; set; }
        public DateTime HealthRecordDate { get; set; }
        public decimal HealthRecordWeightKg { get; set; }
        public decimal HealthRecordHeightCm { get; set; }
        public string? HealthRecordNotes { get; set; }
        public int HealthRecordedByUserId { get; set; }
        public bool HealthRecordIsSync { get; set; }
        public DateTime HealthRecordCreatedAt { get; set; }
        public DateTime HealthRecordUpdatedAt { get; set; }
    }
}
