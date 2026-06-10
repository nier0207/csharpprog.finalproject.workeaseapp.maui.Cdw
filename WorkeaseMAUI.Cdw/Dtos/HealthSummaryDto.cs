using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Dtos
{
    public class HealthSummaryDto
    {
        public int HealthRecordId { get; set; }
        public int ChildId { get; set; }
        public string ChildName { get; set; } = string.Empty;
        public DateTime HealthRecordDate { get; set; }
        public decimal HealthWeightKg { get; set; }
        public decimal HealthHeightCm { get; set; }
        public decimal HealthBmi { get; set; }
        public string BmiStatus { get; set; } = string.Empty;
        public string? HealthNotes { get; set; }
        public string RecordedUserName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
