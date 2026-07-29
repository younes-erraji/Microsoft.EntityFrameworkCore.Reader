using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.EntityFrameworkCore.Reader;

public static class ReaderDbContextRegistration
{
    public static void AddReaderDbContext<TContext>(this IServiceCollection services, Action<DbContextOptionsBuilder> configureOptions)
        where TContext : ReaderDbContext
    {
        services.AddScoped(provider =>
        {
            DbContextOptionsBuilder optionsBuilder = new DbContextOptionsBuilder();
            configureOptions(optionsBuilder);
            return (TContext)Activator.CreateInstance(typeof(TContext), optionsBuilder.Options)!;
        });
    }
}
