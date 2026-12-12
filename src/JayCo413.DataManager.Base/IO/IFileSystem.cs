using System.Collections.Generic;

namespace JayCo413.DataManager.IO
{
    /// <summary>
    /// Provides file system operations for reading, writing, and probing files.
    /// </summary>
    public interface IFileSystem
    {
        /// <summary>
        /// Determines whether a file exists at the specified path.
        /// </summary>
        /// <param name="path">The file path to probe.</param>
        /// <returns><c>true</c> when the file exists; otherwise <c>false</c>.</returns>
        bool FileExists(string path);

        /// <summary>
        /// Reads the contents of a file as text.
        /// </summary>
        /// <param name="path">The file path to read.</param>
        /// <returns>The file contents.</returns>
        string ReadAllText(string path);

        /// <summary>
        /// Writes text contents to a file.
        /// </summary>
        /// <param name="path">The file path to write.</param>
        /// <param name="contents">The contents to write.</param>
        void WriteAllText(string path, string contents);

        /// <summary>
        /// Deletes a file when it exists.
        /// </summary>
        /// <param name="path">The file path to delete.</param>
        void DeleteFile(string path);

        /// <summary>
        /// Copies a file from a source path to a destination path.
        /// </summary>
        /// <param name="sourcePath">The source file path.</param>
        /// <param name="destinationPath">The destination file path.</param>
        /// <param name="overwrite">Whether to overwrite an existing file.</param>
        void CopyFile(string sourcePath, string destinationPath, bool overwrite);

        /// <summary>
        /// Copies a file while reporting progress.
        /// </summary>
        /// <param name="sourcePath">The source file path.</param>
        /// <param name="destinationPath">The destination file path.</param>
        /// <param name="overwrite">Whether to overwrite an existing file.</param>
        /// <param name="progressCallback">Receives copied bytes and total bytes.</param>
        void CopyFileWithProgress(
            string sourcePath,
            string destinationPath,
            bool overwrite,
            Action<long, long>? progressCallback)
        {
            CopyFile(sourcePath, destinationPath, overwrite);
            progressCallback?.Invoke(0, 0);
        }

        /// <summary>
        /// Gets the last write time in UTC for a file.
        /// </summary>
        /// <param name="path">The file path to probe.</param>
        /// <returns>The file last write time in UTC.</returns>
        DateTime GetLastWriteTimeUtc(string path);

        /// <summary>
        /// Ensures the directory path exists.
        /// </summary>
        /// <param name="path">The directory path to create.</param>
        void EnsureDirectory(string path);

        /// <summary>
        /// Enumerates files matching a search pattern.
        /// </summary>
        /// <param name="path">The directory to search.</param>
        /// <param name="searchPattern">The file search pattern.</param>
        /// <returns>Matching file paths.</returns>
        IEnumerable<string> EnumerateFiles(string path, string searchPattern);
    }
}
