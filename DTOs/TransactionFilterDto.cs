namespace MerchantPortal.API.DTOs
{
    public class TransactionFilterDto
    {
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Channel { get; set; }
        public string? ResponseCode { get; set; }
        public string? APIService { get; set; }
        public string? EndPoint { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string? SearchTerm { get; set; }
        public string? SortBy { get; set; } = "RequestDate";
        public bool SortDesc { get; set; } = true;
    }
}
