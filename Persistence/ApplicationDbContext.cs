using Microsoft.EntityFrameworkCore;
using MerchantPortal.API.Entities.Models;

namespace MerchantPortal.API.Persistence
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<ApiCall> ApiCalls { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ApiCall>().ToTable("ApiCalls");
        }
    }
}
