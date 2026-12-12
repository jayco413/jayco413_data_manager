namespace JayCo413.DataManager.IO
{
    /// <summary>
    /// Represents the result of a process execution.
    /// </summary>
    public class ProcessRunResult
    {
        /// <summary>
        /// Gets or sets the process exit code.
        /// </summary>
        public int ExitCode { get; set; }

        /// <summary>
        /// Gets or sets the captured standard output.
        /// </summary>
        public string StandardOutput { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the captured standard error.
        /// </summary>
        public string StandardError { get; set; } = string.Empty;
    }
}
