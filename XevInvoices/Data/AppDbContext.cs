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

            // 1. Zapewnienie, że ExternalId z API XEV będzie unikalne w całej bazie
            modelBuilder.Entity<Invoice>()
                .HasIndex(i => i.ExternalId)
                .IsUnique();

            // 2. Konfiguracja precyzji dla kwoty faktury (maksymalnie 18 cyfr, w tym 2 po przecinku)
            modelBuilder.Entity<Invoice>()
                .Property(i => i.TotalAmount)
                .HasPrecision(18, 2);

            // 3. Konfiguracja precyzji dla procentu alokacji (np. 0.1234, czyli 12.34%)
            modelBuilder.Entity<InvoiceAllocation>()
                .Property(ia => ia.Percentage)
                .HasPrecision(5, 4);

            // 4. Konfiguracja precyzji dla wyliczonej kwoty alokacji
            modelBuilder.Entity<InvoiceAllocation>()
                .Property(ia => ia.AllocatedAmount)
                .HasPrecision(18, 2);
        }
    }
}