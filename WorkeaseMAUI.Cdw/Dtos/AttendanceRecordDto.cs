using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Dtos
{
    public class AttendanceRecordDto
    {
        public int AttendanceRecordId { get; set; }
        public int ChildId { get; set; }
        public DateTime AttendanceRecordDate { get; set; }
        public bool AttendanceRecordIsPresent { get; set; }
        public int AttendanceRecordedByUserId { get; set; }
        public bool AttendanceRecordIsSync { get; set; }
        public DateTime AttendanceRecordCreatedAt { get; set; }
        public DateTime AttendanceRecordUpdatedAt { get; set; }
    }
}
