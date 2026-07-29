using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EF.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WeatherForecastController : ControllerBase
    {
        private static readonly string[] Summaries = new[]
        {
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        };

        private readonly WeatherForecastDbContext _writeContext;
        private readonly WeatherForecastReaderDbContext _readerContext;

        public WeatherForecastController(
            WeatherForecastDbContext writeContext,
            WeatherForecastReaderDbContext readerContext)
        {
            _writeContext = writeContext;
            _readerContext = readerContext;
        }

        // Reads go through ReaderDbContext - no Add/Update/Remove/SaveChanges available on it.
        [HttpGet]
        public async Task<IEnumerable<WeatherForecast>> Get()
        {
            return await _readerContext.WeatherForecasts
                .OrderBy(f => f.Date)
                .ToListAsync();
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<WeatherForecast>> GetById(int id)
        {
            var forecast = await _readerContext.WeatherForecasts.FirstOrDefaultAsync(f => f.Id == id);
            return forecast is null ? NotFound() : forecast;
        }

        // Writes go through the regular DbContext.
        [HttpPost("seed")]
        public async Task<IEnumerable<WeatherForecast>> Seed()
        {
            var forecasts = Enumerable.Range(1, 5).Select(index => new WeatherForecast
            {
                Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                TemperatureC = Random.Shared.Next(-20, 55),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();

            _writeContext.WeatherForecasts.AddRange(forecasts);
            await _writeContext.SaveChangesAsync();

            return forecasts;
        }
    }
}
