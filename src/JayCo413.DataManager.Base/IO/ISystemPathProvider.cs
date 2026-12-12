namespace JayCo413.DataManager.IO
{
    /// <summary>
    /// Provides access to system-level path locations.
    /// </summary>
    public interface ISystemPathProvider
    {
        /// <summary>
        /// Gets the Program Files directory.
        /// </summary>
        string ProgramFiles { get; }

        /// <summary>
        /// Gets the 32-bit Program Files directory.
        /// </summary>
        string ProgramFilesX86 { get; }

        /// <summary>
        /// Gets the ProgramData directory.
        /// </summary>
        string ProgramData { get; }
    }
}
