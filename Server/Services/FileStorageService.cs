using System.IO;

namespace Server.Services
{
    public class FileStorageService : IFileStorageService
    {
        private readonly string _basePath;

        public FileStorageService(string basePath = "filedata")
        {
            _basePath = basePath;
            // Ensure the base path exists
            Directory.CreateDirectory(_basePath);
        }

        public async Task<string> SaveFileAsync(Stream content, string fileName, string basePath)
        {
            var fullPath = Path.Combine(basePath, _basePath);
            Directory.CreateDirectory(fullPath);

            // Generate a safe filename on server side (no user input in disk filename)
            var storageKey = Guid.NewGuid().ToString("N") + ".blob";
            var filePath = Path.Combine(fullPath, storageKey);
            
            // Ensure the final path is within our base directory to prevent Path Traversal attacks
            var absoluteBasePath = Path.GetFullPath(_basePath);
            var absoluteFilePath = Path.GetFullPath(filePath);
            if (!absoluteFilePath.StartsWith(absoluteBasePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Invalid file path - potential Path Traversal attack detected");
            }

            // Write to temporary file first and then atomically move it
            var tempFilePath = filePath + ".tmp";
            using var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
            await content.CopyToAsync(fileStream);
            
            // Atomically move the temporary file to its final location (overwrites any existing)
            File.Move(tempFilePath, filePath, overwrite: true);

            return storageKey;
        }

        public async Task<Stream?> GetFileStreamAsync(string storagePath)
        {
            var fullPath = Path.Combine(_basePath, storagePath);
            
            // Ensure path is safe from traversal attacks
            var absoluteBasePath = Path.GetFullPath(_basePath);
            var absoluteFilePath = Path.GetFullPath(fullPath);
            if (!absoluteFilePath.StartsWith(absoluteBasePath, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            
            if (!File.Exists(fullPath))
                return null;

            return new FileStream(fullPath, FileMode.Open);
        }

        public async Task<bool> DeleteFileAsync(string storagePath)
        {
            var fullPath = Path.Combine(_basePath, storagePath);

            // Ensure path is safe from traversal attacks
            var absoluteBasePath = Path.GetFullPath(_basePath);
            var absoluteFilePath = Path.GetFullPath(fullPath);
            if (!absoluteFilePath.StartsWith(absoluteBasePath, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                return true;
            }

            return false;
        }

        public async Task<long> GetFileSizeAsync(string storagePath)
        {
            var fullPath = Path.Combine(_basePath, storagePath);

            // Ensure path is safe from traversal attacks
            var absoluteBasePath = Path.GetFullPath(_basePath);
            var absoluteFilePath = Path.GetFullPath(fullPath);
            if (!absoluteFilePath.StartsWith(absoluteBasePath, StringComparison.OrdinalIgnoreCase))
            {
                throw new FileNotFoundException("File not found", storagePath);
            }

            if (!File.Exists(fullPath))
                throw new FileNotFoundException("File not found", storagePath);

            var fileInfo = new FileInfo(fullPath);
            return fileInfo.Length;
        }

        public async Task<bool> FileExistsAsync(string storagePath)
        {
            var fullPath = Path.Combine(_basePath, storagePath);
            
            // Ensure path is safe from traversal attacks
            var absoluteBasePath = Path.GetFullPath(_basePath);
            var absoluteFilePath = Path.GetFullPath(fullPath);
            if (!absoluteFilePath.StartsWith(absoluteBasePath, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return File.Exists(fullPath);
        }

        public async Task<IEnumerable<string>> ListFilesInDirectoryAsync(string directoryPath)
        {
            var fullPath = Path.Combine(_basePath, directoryPath);
            
            // Ensure path is safe from traversal attacks
            var absoluteBasePath = Path.GetFullPath(_basePath);
            var absoluteFilePath = Path.GetFullPath(fullPath);
            if (!absoluteFilePath.StartsWith(absoluteBasePath, StringComparison.OrdinalIgnoreCase))
            {
                return Enumerable.Empty<string>();
            }
            
            if (!Directory.Exists(fullPath))
                return Enumerable.Empty<string>();

            return Directory.GetFiles(fullPath).Select(Path.GetFileName);
        }
    }
}