using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MerchantPortal.API.Entities.Models
{
    [Table("ApiCalls")]
    public class ApiCall
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Column("Channel")]
        [StringLength(30)]
        public string? Channel { get; set; }

        [Column("RequestParam")]
        [StringLength(4000)]
        public string? RequestParam { get; set; }

        [Column("IpAddress")]
        [StringLength(50)]
        public string? IpAddress { get; set; }

        [Column("Controller")]
        [StringLength(50)]
        public string? Controller { get; set; }

        [Column("EndPoint")]
        [StringLength(4000)]
        public string? EndPoint { get; set; }

        [Column("RequestDate")]
        public DateTime? RequestDate { get; set; }

        [Column("ResponseCode")]
        [StringLength(5)]
        public string? ResponseCode { get; set; }

        [Column("ResponseParam")]
        public string? ResponseParam { get; set; }

        // Note: column name typo in DB is intentional — kept as-is
        [Column("ReponseTime")]
        public DateTime? ReponseTime { get; set; }

        [Column("RequestID")]
        [StringLength(500)]
        public string RequestID { get; set; } = null!;

        [Column("APIService")]
        [StringLength(100)]
        public string? APIService { get; set; }

        [Column("Amount", TypeName = "decimal(18,2)")]
        public decimal? Amount { get; set; }

        [Column("UserAgent")]
        [StringLength(1000)]
        public string? UserAgent { get; set; }

        [Column("Userid")]
        [StringLength(500)]
        public string? Userid { get; set; }

        [Column("TraceId")]
        public string? TraceId { get; set; }
    }
}
