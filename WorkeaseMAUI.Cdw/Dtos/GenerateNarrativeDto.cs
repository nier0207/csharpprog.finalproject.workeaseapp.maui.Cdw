using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Dtos
{
    public class GenerateNarrativeDto
    {
        public int CenterId { get; set; }
        public string CycleInfo { get; set; } = "13th Cycle Implementation";
        public string SchoolYear { get; set; } = "CY 2026-2027";
        public string PreparedBy { get; set; } = string.Empty;
        public string NotedBy { get; set; } = string.Empty;
        public int Month { get; set; } = DateTime.UtcNow.Month;
        public int Year { get; set; } = DateTime.UtcNow.Year;
        public string Observations { get; set; } = string.Empty;
    }
}
