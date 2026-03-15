namespace MerchantPortal.API.DTOs
{
    public class TransactionDetailDto : TransactionDto
    {
        public string? RequestParam { get; set; }
        public string? ResponseParam { get; set; }
        public string? IpAddress { get; set; }
        public string? Controller { get; set; }
        public DateTime? ReponseTime { get; set; }
        public string? UserAgent { get; set; }
    }
}
