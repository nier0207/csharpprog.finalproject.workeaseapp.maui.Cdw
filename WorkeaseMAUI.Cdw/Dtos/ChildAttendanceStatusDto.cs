using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Dtos
{
    public class ChildAttendanceStatusDto
    {
        public int ChildId { get; set; }
        public string ChildFullName { get; set; } = string.Empty;
        public string ChildGender { get; set; } = string.Empty;
        public DateTime ChildBirthDate { get; set; } 
        public string CenterName { get; set; } = string.Empty;
        public int AttendanceLocalId { get; set; }
        public int ServerAttendanceId { get; set; }
        public bool IsPresent { get; set; }
        public bool IsRecorded { get; set; }
        public bool IsSynced { get; set; }
        public DateTime AttendanceDate { get; set; } = DateTime.Now;
    }
}
