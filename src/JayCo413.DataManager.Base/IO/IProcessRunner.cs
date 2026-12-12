using System.Diagnostics;

namespace JayCo413.DataManager.IO
{
    /// <summary>
    /// Provides a way to execute external processes.
    /// </summary>
    public interface IProcessRunner
    {
        /// <summary>
        /// Runs a process and returns its captured output.
        /// </summary>
        /// <param name="startInfo">The process start configuration.</param>
        /// <returns>The process execution result.</returns>
        ProcessRunResult Run(ProcessStartInfo startInfo);
    }
}
