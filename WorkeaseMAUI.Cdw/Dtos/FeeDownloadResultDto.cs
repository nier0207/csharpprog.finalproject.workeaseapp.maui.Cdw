using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkeaseMAUI.Cdw.Dtos
{
    public class FeeDownloadResultDto
    {
        public int NewFeesCount { get; set; }
        public int UpdatedFeesCount { get; set; }
        public List<FeeRecordDto> Fees { get; set; } = new();
        public DateTime SyncedAt { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
