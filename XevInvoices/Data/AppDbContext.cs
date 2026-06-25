using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;
using XevInvoices.Models;

namespace XevInvoices.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<Project> Projects { get; set; }
        public DbSet<InvoiceAllocation> InvoiceAllocations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Invoice>()
                .HasIndex(i => i.ExternalId)
                .IsUnique();

            modelBuilder.Entity<Invoice>()
                .Property(i => i.TotalAmount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<InvoiceAllocation>()
                .Property(ia => ia.Percentage)
                .HasPrecision(5, 4);

            modelBuilder.Entity<InvoiceAllocation>()
                .Property(ia => ia.AllocatedAmount)
                .HasPrecision(18, 2);
        }
    }
}