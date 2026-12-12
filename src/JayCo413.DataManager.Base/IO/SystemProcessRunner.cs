using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace JayCo413.DataManager.IO
{
    /// <summary>
    /// Runs external processes using <see cref="System.Diagnostics.Process"/>.
    /// </summary>
    public class SystemProcessRunner : IProcessRunner
    {
        /// <inheritdoc />
        public ProcessRunResult Run(ProcessStartInfo startInfo)
        {
            if (startInfo.UseShellExecute)
            {
                startInfo.UseShellExecute = false;
            }

            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;

            using var process = Process.Start(startInfo);
            if (process == null)
            {
                throw new InvalidOperationException($"Unable to start process '{startInfo.FileName}'.");
            }

            var standardOutputTask = process.StandardOutput.ReadToEndAsync();
            var standardErrorTask = process.StandardError.ReadToEndAsync();
            process.WaitForExit();

            return new ProcessRunResult
            {
                ExitCode = process.ExitCode,
                StandardOutput = standardOutputTask.GetAwaiter().GetResult(),
                StandardError = standardErrorTask.GetAwaiter().GetResult()
            };
        }
    }
}
