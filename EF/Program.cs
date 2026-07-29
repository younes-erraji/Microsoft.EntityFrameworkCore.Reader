using EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Reader;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

var connectionString = builder.Configuration.GetConnectionString("WeatherForecastDb")
    ?? "Server=(localdb)\\mssqllocaldb;Database=EfReaderExample;Trusted_Connection=True;TrustServerCertificate=True";

builder.Services.AddDbContext<WeatherForecastDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddReaderDbContext<WeatherForecastReaderDbContext>(options => options.UseSqlServer(connectionString));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var writeContext = scope.ServiceProvider.GetRequiredService<WeatherForecastDbContext>();
    writeContext.Database.EnsureCreated();
}

// Configure the HTTP request pipeline.

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
