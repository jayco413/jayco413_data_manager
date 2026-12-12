using Microsoft.Extensions.DependencyInjection;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Extension methods for wiring database modules into the service collection.
    /// </summary>
    public static class DbModuleServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the specified database module using the provided provider and connection string.
        /// </summary>
        /// <typeparam name="TModule">The database module type to add.</typeparam>
        /// <param name="services">The service collection being configured.</param>
        /// <param name="provider">The database provider to register.</param>
        /// <param name="connectionString">The connection string for the provider.</param>
        /// <returns>The service collection instance for chaining.</returns>
        public static IServiceCollection AddDbModule<TModule>(
            this IServiceCollection services,
            DbProvider provider,
            string connectionString)
            where TModule : IDbModule, new()
        {
            var module = new TModule();
            module.Register(services, provider, connectionString);
            return services;
        }
    }
}
