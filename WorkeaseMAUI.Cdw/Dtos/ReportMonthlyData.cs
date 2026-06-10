using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Dtos
{
    public class ReportMonthlyData
    {
        public AttendanceMonthlyStatsDto Attendance { get; set; } = new();
        public HealthMonthlyStatsDto Health { get; set; } = new();
        public FeeCenterSummaryDto Fees { get; set; } = new();
    }
}
