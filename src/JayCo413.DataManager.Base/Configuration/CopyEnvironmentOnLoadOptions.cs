using System;
using System.Collections.Generic;

namespace JayCo413.DataManager.Configuration
{
    /// <summary>
    /// Represents provider-agnostic configuration settings required for prod-to-dev copy operations.
    /// </summary>
    public class CopyEnvironmentOnLoadOptions
    {
        /// <summary>
        /// Gets or sets the source environment name to copy from.
        /// </summary>
        public string EnvironmentToCopy { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets provider-specific copy option values.
        /// </summary>
        public Dictionary<string, string> ProviderOptions { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }
}
