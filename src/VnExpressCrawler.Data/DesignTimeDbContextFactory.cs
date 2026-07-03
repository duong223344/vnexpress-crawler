using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using VnExpressCrawler.Data.Data;

namespace VnExpressCrawler.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        var connectionString =
            "Server=localhost;Port=3306;Database=vnexpress_crawler;User=root;Password=;";

        optionsBuilder.UseMySql(
            connectionString,
            new MySqlServerVersion(new Version(8, 0, 36)));
        return new AppDbContext(optionsBuilder.Options);
    }
}
