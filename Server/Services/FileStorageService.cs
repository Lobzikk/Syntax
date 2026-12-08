using System.IO;

namespace Server.Services
{
    public class FileStorageService : IFileStorageService
    {
        private readonly string _basePath;

        public FileStorageService(string basePath = "filedata")
        {
            _basePath = Path.GetFullPath(basePath);
            Directory.CreateDirectory(_basePath);
        }

        private string? ResolvePath(string relativePath)
        {
            var fullPath = Path.GetFullPath(Path.Combine(_basePath, relativePath));
            var relativeToBase = Path.GetRelativePath(_basePath, fullPath);
            if (Path.IsPathRooted(relativeToBase)
                || relativeToBase == ".."
                || relativeToBase.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                || relativeToBase.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal))
                return null;

            return fullPath;
        }

        private string? ResolveExistingFilePath(string storagePath)
        {
            var path = ResolvePath(storagePath);
            if (path == null)
                return null;
            if (File.Exists(path))
                return path;

            var legacyPath = ResolvePath(Path.Combine("filedata", storagePath));
            return legacyPath != null && File.Exists(legacyPath) ? legacyPath : path;
        }

        public async Task<string> SaveFileAsync(Stream content)
        {
            var storageKey = Guid.NewGuid().ToString("N") + ".blob";
            var filePath = Path.Combine(_basePath, storageKey);
            var tempFilePath = filePath + ".tmp";
            using var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
            await content.CopyToAsync(fileStream);
            File.Move(tempFilePath, filePath, overwrite: true);
            return storageKey;
        }

        public Task<Stream?> GetFileStreamAsync(string storagePath)
        {
            var fullPath = ResolveExistingFilePath(storagePath);
            Stream? stream = fullPath != null && File.Exists(fullPath)
                ? new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read)
                : null;
            return Task.FromResult(stream);
        }

        public Task<bool> DeleteFileAsync(string storagePath)
        {
            var fullPath = ResolveExistingFilePath(storagePath);
            if (fullPath == null || !File.Exists(fullPath))
                return Task.FromResult(false);

            File.Delete(fullPath);
            return Task.FromResult(true);
        }

        public Task<long> GetFileSizeAsync(string storagePath)
        {
            var fullPath = ResolveExistingFilePath(storagePath);
            if (fullPath == null || !File.Exists(fullPath))
                throw new FileNotFoundException("File not found", storagePath);

            return Task.FromResult(new FileInfo(fullPath).Length);
        }

        public Task<bool> FileExistsAsync(string storagePath)
        {
            var fullPath = ResolveExistingFilePath(storagePath);
            return Task.FromResult(fullPath != null && File.Exists(fullPath));
        }

        public Task<IEnumerable<string>> ListFilesInDirectoryAsync(string directoryPath)
        {
            var fullPath = ResolvePath(directoryPath);
            if (fullPath == null || !Directory.Exists(fullPath))
                return Task.FromResult<IEnumerable<string>>(Enumerable.Empty<string>());

            return Task.FromResult<IEnumerable<string>>(Directory.GetFiles(fullPath).Select(Path.GetFileName));
        }
    }
}