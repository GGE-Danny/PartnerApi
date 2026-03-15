namespace MerchantPortal.API.DTOs
{
    public class DashboardStatsDto
    {
        public int TotalTransactions { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public double SuccessRate { get; set; }
        public decimal TotalAmount { get; set; }
        public double AvgResponseTimeMs { get; set; }
        public List<ChannelBreakdown> ByChannel { get; set; } = new();
        public List<HourlyVolume> HourlyVolume { get; set; } = new();
    }

    public class ChannelBreakdown
    {
        public string Channel { get; set; } = string.Empty;
        public int Count { get; set; }
        public int SuccessCount { get; set; }
        public int FailCount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class HourlyVolume
    {
        public int Hour { get; set; }
        public int Count { get; set; }
    }
}
