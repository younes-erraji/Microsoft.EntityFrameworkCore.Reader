using System.Reflection;

namespace Microsoft.EntityFrameworkCore.Reader;

public abstract class ReaderDbContext
{
    private readonly InternalDbContext _internal;

    protected ReaderDbContext(DbContextOptions options)
    {
        _internal = new InternalDbContext(options, ConfigureModel);
        _internal.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        _internal.ChangeTracker.AutoDetectChangesEnabled = false;

        PopulateDbSetProperties();
    }

    protected virtual void OnModelCreating(ModelBuilder modelBuilder)
    {
    }

    public IQueryable<TEntity> Set<TEntity>() where TEntity : class => _internal.Set<TEntity>();

    private void ConfigureModel(ModelBuilder modelBuilder)
    {
        OnModelCreating(modelBuilder);
        ApplyDbSetTableNames(modelBuilder);
    }

    private void ApplyDbSetTableNames(ModelBuilder modelBuilder)
    {
        foreach (var property in GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.PropertyType.IsGenericType
                || property.PropertyType.GetGenericTypeDefinition() != typeof(DbSet<>))
            {
                continue;
            }

            var entityType = property.PropertyType.GetGenericArguments()[0];
            modelBuilder.Entity(entityType).ToTable(property.Name);
        }
    }

    private void PopulateDbSetProperties()
    {
        var setMethod = typeof(InternalDbContext).GetMethod(nameof(DbContext.Set), 1, Type.EmptyTypes)!;

        foreach (var property in GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.CanWrite
                || !property.PropertyType.IsGenericType
                || property.PropertyType.GetGenericTypeDefinition() != typeof(DbSet<>))
            {
                continue;
            }

            var entityType = property.PropertyType.GetGenericArguments()[0];
            var set = setMethod.MakeGenericMethod(entityType).Invoke(_internal, null);
            property.SetValue(this, set);
        }
    }

    private sealed class InternalDbContext : DbContext
    {
        private readonly Action<ModelBuilder> _configureModel;

        public InternalDbContext(DbContextOptions options, Action<ModelBuilder> configureModel)
            : base(options)
        {
            _configureModel = configureModel;
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder) => _configureModel(modelBuilder);
    }
}
