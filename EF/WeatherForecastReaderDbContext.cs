using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Reader;

namespace EF;

public class WeatherForecastReaderDbContext : ReaderDbContext
{
    public WeatherForecastReaderDbContext(DbContextOptions options)
        : base(options)
    {
    }

    public DbSet<WeatherForecast> WeatherForecasts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WeatherForecast>();
    }
}
