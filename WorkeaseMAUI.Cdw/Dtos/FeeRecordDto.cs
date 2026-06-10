using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Dtos
{
    public class FeeRecordDto
    {
        public int FeeRecordId { get; set; }
        public int ChildId { get; set; }
        public string FeeRecordReceiptNo { get; set; } = string.Empty;
        public int FeeRecordMonth { get; set; }
        public int FeeRecordYear { get; set; }
        public decimal FeeRecordMonthlyAmount { get; set; }
        public decimal FeeRecordCarryOver { get; set; }
        public decimal FeeRecordTotalAmount { get; set; }
        public bool FeeRecordIsPaid { get; set; }
        public DateTime? FeeRecordPaidDate { get; set; }
        public DateTime FeeRecordDueDate { get; set; }
        public bool FeeRecordIsOverdue { get; set; }
        public DateTime FeeRecordCreatedAt { get; set; }
        public DateTime FeeRecordUpdatedAt { get; set; }
    }
}
