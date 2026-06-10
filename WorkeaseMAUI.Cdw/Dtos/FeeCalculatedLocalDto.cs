namespace WorkeaseMAUI.Cdw.Services
{
    public class FeeCalculatedLocalDto
    {
        public int ChildId { get; set; }
        public decimal FeeTotalAmountPaid { get; set; }
        public decimal FeeTotalAmountOverdue { get; set; }
        public decimal FeeTotalRemaining { get; set; }

        public string TotalPaidDisplay => $"₱{FeeTotalAmountPaid:N2}";
        public string TotalOverdueDisplay => $"₱{FeeTotalAmountOverdue:N2}";
        public string TotalRemainingDisplay => $"₱{FeeTotalRemaining:N2}";
    }
}