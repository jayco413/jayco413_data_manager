using Microsoft.Extensions.DependencyInjection;

namespace JayCo413.DataManager.GeneralDatabase
{
    /// <summary>
    /// Defines a database module capable of registering provider-specific services.
    /// </summary>
    public interface IDbModule
    {
        /// <summary>
        /// Registers the services required by the module for the specified provider and connection string.
        /// </summary>
        /// <param name="services">The service collection to update.</param>
        /// <param name="provider">The database provider being configured.</param>
        /// <param name="connectionString">The connection string to use for the provider.</param>
        void Register(IServiceCollection services, DbProvider provider, string connectionString);
    }
}
