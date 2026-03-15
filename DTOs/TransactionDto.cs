namespace MerchantPortal.API.DTOs
{
    public class TransactionDto
    {
        public int Id { get; set; }
        public string? Channel { get; set; }
        public string? EndPoint { get; set; }
        public DateTime? RequestDate { get; set; }
        public string? ResponseCode { get; set; }
        public decimal? Amount { get; set; }
        public string? APIService { get; set; }
        public string? Userid { get; set; }
        public string? RequestID { get; set; }
        public string? TraceId { get; set; }
        // Parsed from RequestParam JSON
        public string? SourceAccountId { get; set; }
        public string? DestinationAccountId { get; set; }
        public string? Currency { get; set; }
        public string? Remarks { get; set; }
        public string? ChannelReference { get; set; }
        public string? ChannelId { get; set; }
        // Computed
        public double? ResponseTimeMs { get; set; }
        public bool IsSuccess { get; set; }
    }
}
