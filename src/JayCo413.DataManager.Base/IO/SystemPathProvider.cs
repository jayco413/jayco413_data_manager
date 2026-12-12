using System;

namespace JayCo413.DataManager.IO
{
    /// <summary>
    /// Supplies system path values using environment variables.
    /// </summary>
    public class SystemPathProvider : ISystemPathProvider
    {
        /// <inheritdoc />
        public string ProgramFiles => Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

        /// <inheritdoc />
        public string ProgramFilesX86 => Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        /// <inheritdoc />
        public string ProgramData => Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
    }
}
