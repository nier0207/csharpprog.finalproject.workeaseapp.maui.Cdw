namespace WorkeaseMAUI.Cdw.Dtos
{
    public class FeeCenterSummaryDto
    {
        public int TotalChildren { get; set; }
        public int TotalPaidChildren { get; set; }
        public int TotalUnpaidChildren { get; set; }
        public int TotalOverdueChildren { get; set; }
        public decimal OverallTotalPaid { get; set; }
        public decimal OverallTotalOverdue { get; set; }
        public decimal OverallTotalRemaining { get; set; }

        public List<FeeChildSummaryLocalDto> ChildSummaries { get; set; } = new();

        // ── Computed ──────────────────────────────────────────────
        public string OverallTotalPaidDisplay => $"₱{OverallTotalPaid:N2}";
        public string OverallTotalOverdueDisplay => $"₱{OverallTotalOverdue:N2}";
        public string OverallTotalRemainingDisplay => $"₱{OverallTotalRemaining:N2}";
    }
}
