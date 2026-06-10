using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Dtos
{
    public class HealthMonthlyStatsDto
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public int TotalChildren { get; set; }
        public int WeighedCount { get; set; }
        public int NormalCount { get; set; }
        public int UnderweightCount { get; set; }
        public int OverweightCount { get; set; }
        public int NoDataCount { get; set; }
    }
}
