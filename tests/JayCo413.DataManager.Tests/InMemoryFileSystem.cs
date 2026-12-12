using System.Collections.Generic;
using System.IO;
using JayCo413.DataManager.IO;

namespace JayCo413.DataManager.Tests
{
    public class InMemoryFileSystem : IFileSystem
    {
        private readonly Dictionary<string, string> _files = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DateTime> _lastWriteTimesUtc = new(StringComparer.OrdinalIgnoreCase);

        public bool FileExists(string path)
        {
            return _files.ContainsKey(path);
        }

        public string ReadAllText(string path)
        {
            return _files.TryGetValue(path, out var contents) ? contents : string.Empty;
        }

        public void WriteAllText(string path, string contents)
        {
            _files[path] = contents ?? string.Empty;
            _lastWriteTimesUtc[path] = DateTime.UtcNow;
        }

        public void DeleteFile(string path)
        {
            _files.Remove(path);
            _lastWriteTimesUtc.Remove(path);
        }

        public void CopyFile(string sourcePath, string destinationPath, bool overwrite)
        {
            if (!overwrite && _files.ContainsKey(destinationPath))
            {
                throw new IOException($"File already exists: {destinationPath}");
            }

            if (!_files.TryGetValue(sourcePath, out var contents))
            {
                throw new FileNotFoundException("Source file was not found.", sourcePath);
            }

            _files[destinationPath] = contents;
            _lastWriteTimesUtc[destinationPath] = _lastWriteTimesUtc.TryGetValue(sourcePath, out var lastWriteTimeUtc)
                ? lastWriteTimeUtc
                : DateTime.UtcNow;
        }

        public void CopyFileWithProgress(
            string sourcePath,
            string destinationPath,
            bool overwrite,
            Action<long, long>? progressCallback)
        {
            CopyFile(sourcePath, destinationPath, overwrite);
            var contents = _files[destinationPath];
            progressCallback?.Invoke(contents.Length, contents.Length);
        }

        public DateTime GetLastWriteTimeUtc(string path)
        {
            return _lastWriteTimesUtc.TryGetValue(path, out var value) ? value : DateTime.MinValue;
        }

        public void SetLastWriteTimeUtc(string path, DateTime lastWriteTimeUtc)
        {
            if (_files.ContainsKey(path))
            {
                _lastWriteTimesUtc[path] = lastWriteTimeUtc;
            }
        }

        public void EnsureDirectory(string path)
        {
        }

        public IEnumerable<string> EnumerateFiles(string path, string searchPattern)
        {
            return new List<string>();
        }
    }
}
