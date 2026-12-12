using System.Collections.Generic;

namespace JayCo413.DataManager.DatabaseMaintenance
{
    /// <summary>
    /// Describes a provider-owned production-to-development copy plan.
    /// </summary>
    public interface IProdToDevCopyPlan
    {
        /// <summary>
        /// Gets the provider name that owns this plan.
        /// </summary>
        string ProviderName { get; }

        /// <summary>
        /// Builds provider-specific log data that describes the plan.
        /// </summary>
        /// <returns>Plan data safe for diagnostic logging.</returns>
        IReadOnlyDictionary<string, object?> GetLogData();
    }
}
