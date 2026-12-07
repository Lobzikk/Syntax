using System.IO;

namespace Server.Services
{
    public interface IFileStorageService
    {
        Task<string> SaveFileAsync(Stream content, string fileName, string basePath);
        Task<Stream?> GetFileStreamAsync(string storagePath);
        Task<bool> DeleteFileAsync(string storagePath);
        Task<long> GetFileSizeAsync(string storagePath);
        Task<bool> FileExistsAsync(string storagePath);
        Task<IEnumerable<string>> ListFilesInDirectoryAsync(string directoryPath);
    }
}