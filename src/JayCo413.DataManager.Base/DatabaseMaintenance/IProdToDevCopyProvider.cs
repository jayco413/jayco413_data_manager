using JayCo413.DataManager.Configuration;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Defines provider-specific production-to-development database copy behavior.
    /// </summary>
    public interface IProdToDevCopyProvider
    {
        /// <summary>
        /// Gets the provider name handled by this copy provider.
        /// </summary>
        string ProviderName { get; }

        /// <summary>
        /// Returns whether this provider can copy the configured source into the configured development target.
        /// </summary>
        /// <param name="developmentSettings">The development environment settings.</param>
        /// <param name="sourceSettings">The source environment settings.</param>
        /// <returns><c>true</c> when the provider can handle the copy.</returns>
        bool CanCopy(AppSettingsSnapshot developmentSettings, AppSettingsSnapshot sourceSettings);

        /// <summary>
        /// Builds the provider-specific copy plan.
        /// </summary>
        /// <param name="developmentSettings">The development environment settings.</param>
        /// <param name="sourceSettings">The source environment settings.</param>
        /// <returns>The provider-owned copy plan.</returns>
        IProdToDevCopyPlan BuildPlan(AppSettingsSnapshot developmentSettings, AppSettingsSnapshot sourceSettings);

        /// <summary>
        /// Executes the provider-specific copy plan.
        /// </summary>
        /// <param name="plan">The provider-owned copy plan.</param>
        void Execute(IProdToDevCopyPlan plan);
    }
}
