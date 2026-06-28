using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KsefFaktury.Data
{
    /// <summary>
    /// Factory class required by Entity Framework Core CLI tools to create DbContext instances 
    /// at design time (during migrations) when running outside the application environment.
    /// </summary>
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

            optionsBuilder.UseSqlite("Data Source=KsefFaktury.db");

            return new AppDbContext(optionsBuilder.Options);
        }
    }
}