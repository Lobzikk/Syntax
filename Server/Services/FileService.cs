using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Data.Entities;
using Shared.Dtos;

namespace Server.Services
{
    public interface IFileService
    {
        Task AddLinkAsync(int firstId, int secondId);
        Task RemoveLinkAsync(int firstId, int secondId);
        Task<List<int>> GetLinkedFileIdsAsync(int fileId);
        Task<FileDto> SaveFileAsync(string name, string path, long size, Stream content, List<string>? tagNames, CancellationToken ct);
        Task<List<FileDto>> GetFilesInDirectoryAsync(string path, CancellationToken ct);
        Task<List<FileDto>> FindFilesAsync(string path, List<string>? tags, string? nameQuery, CancellationToken ct);
        Task<FileDto> GetFileByIdAsync(int id, CancellationToken ct);
        Task DeleteFileAsync(int id, CancellationToken ct);
        Task<Stream?> DownloadFileContentAsync(int id, CancellationToken ct);
    }
    public class FileService : IFileService
    {
        private readonly AppDbContext _db;
        private readonly IFileStorageService _fileStorage;

        public FileService(AppDbContext db, IFileStorageService fileStorage)
        {
            _db = db;
            _fileStorage = fileStorage;
        }

        public async Task AddLinkAsync(int firstId, int secondId)
        {
            if (firstId == secondId)
                throw new ArgumentException("A file cannot link to itself.");

            // normalize: smaller id always goes first
            int a = Math.Min(firstId, secondId);
            int b = Math.Max(firstId, secondId);

            bool exists = await _db.FileLinks.AnyAsync(l => l.FileAId == a && l.FileBId == b);
            if (exists) return;

            _db.FileLinks.Add(new FileLinkEntity ( a, b ));
            await _db.SaveChangesAsync();
        }

        public async Task RemoveLinkAsync(int firstId, int secondId)
        {
            int a = Math.Min(firstId, secondId);
            int b = Math.Max(firstId, secondId);

            await _db.FileLinks
                .Where(l => l.FileAId == a && l.FileBId == b)
                .ExecuteDeleteAsync();
        }

        public async Task<List<int>> GetLinkedFileIdsAsync(int fileId)
        {
            return await _db.FileLinks
                .AsNoTracking()
                .Where(l => l.FileAId == fileId || l.FileBId == fileId)
                .Select(l => l.FileAId == fileId ? l.FileBId : l.FileAId)
                .ToListAsync();
        }

        public async Task<FileDto> SaveFileAsync(string name, string path, long size, Stream content, List<string>? tagNames, CancellationToken ct)
        {
            // Normalize the path to ensure it starts and ends with '/'
            var normalizedPath = path;
            if (!normalizedPath.StartsWith('/'))
                normalizedPath = '/' + normalizedPath;
            if (!normalizedPath.EndsWith('/'))
                normalizedPath = normalizedPath + '/';

            // Check if a file with the same name and path already exists
            var existingFileEntity = await _db.Files
                .Include(f => f.Tags)
                .FirstOrDefaultAsync(f => f.Path == normalizedPath && f.Name == name, ct);

            FileEntity fileEntity;
            
            if (existingFileEntity != null)
            {
                // Update existing file
                fileEntity = existingFileEntity;
                
                // Save new content to storage and get the new key
                var newStorageKey = await _fileStorage.SaveFileAsync(content, name, "filedata");
                
                // Store old storage path for cleanup after successful DB update
                var oldStoragePath = fileEntity.StoragePath;
                
                // Update file properties
                fileEntity.Size = size;
                fileEntity.StoragePath = newStorageKey;
                
                // Handle tags if provided (remove old tags and add new ones)
                if (tagNames != null)
                {
                    // Remove existing tags
                    fileEntity.Tags.Clear();
                    
                    // Add new tags
                    foreach (var tagName in tagNames)
                    {
                        var tag = await _db.Tags.FirstOrDefaultAsync(t => t.Name == tagName, ct);
                        if (tag == null)
                        {
                            tag = new TagEntity { Name = tagName };
                            _db.Tags.Add(tag);
                        }
                        fileEntity.Tags.Add(tag);
                    }
                }
                
                // Save changes to database first
                await _db.SaveChangesAsync();
                
                // Only after successful DB update, delete the old file from storage
                if (!string.IsNullOrEmpty(oldStoragePath))
                {
                    await _fileStorage.DeleteFileAsync(oldStoragePath);
                }
            }
            else
            {
                // Create a new file entity
                fileEntity = new FileEntity 
                { 
                    Name = name,
                    Path = normalizedPath,
                    Size = size
                };
                
                _db.Files.Add(fileEntity);
                await _db.SaveChangesAsync();
                
                // Save file content to storage
                var storageKey = await _fileStorage.SaveFileAsync(content, name, "filedata");
                
                // Update the entity with storage information
                fileEntity.StoragePath = storageKey;
                await _db.SaveChangesAsync();
            }
            
            return new FileDto 
            { 
                Id = fileEntity.Id,
                Name = fileEntity.Name,
                Path = fileEntity.Path,
                Size = fileEntity.Size,
                StoragePath = fileEntity.StoragePath
            };
        }

        public async Task<List<FileDto>> GetFilesInDirectoryAsync(string path, CancellationToken ct)
        {
            var files = await _db.Files
                .AsNoTracking()
                .Where(f => f.Path == path)
                .ToListAsync(ct);
                
            return files.Select(f => new FileDto 
            { 
                Id = f.Id,
                Name = f.Name,
                Path = f.Path,
                Size = f.Size,
                StoragePath = f.StoragePath
            }).ToList();
        }

        public async Task<List<FileDto>> FindFilesAsync(string path, List<string>? tags, string? nameQuery, CancellationToken ct)
        {
            var query = _db.Files.AsNoTracking().Where(f => f.Path == path);
            
            if (!string.IsNullOrEmpty(nameQuery))
                query = query.Where(f => f.Name.Contains(nameQuery));
                
            if (tags != null && tags.Count > 0)
                query = query.Where(f => f.Tags.Any(t => tags.Contains(t.Name)));
                
            var files = await query.ToListAsync(ct);
                
            return files.Select(f => new FileDto 
            { 
                Id = f.Id,
                Name = f.Name,
                Path = f.Path,
                Size = f.Size,
                StoragePath = f.StoragePath
            }).ToList();
        }

        public async Task<FileDto> GetFileByIdAsync(int id, CancellationToken ct)
        {
            var fileEntity = await _db.Files.FindAsync(id);
            
            if (fileEntity == null) return null;
            
            return new FileDto 
            { 
                Id = fileEntity.Id,
                Name = fileEntity.Name,
                Path = fileEntity.Path,
                Size = fileEntity.Size,
                StoragePath = fileEntity.StoragePath
            };
        }

        public async Task DeleteFileAsync(int id, CancellationToken ct)
        {
            var fileEntity = await _db.Files.FindAsync(id);
            
            if (fileEntity == null) return;
            
            // Remove the file from storage first
            if (!string.IsNullOrEmpty(fileEntity.StoragePath))
            {
                await _fileStorage.DeleteFileAsync(fileEntity.StoragePath);
            }
            
            // Then remove from database
            _db.Files.Remove(fileEntity);
            await _db.SaveChangesAsync();
        }

        public async Task<Stream?> DownloadFileContentAsync(int id, CancellationToken ct)
        {
            var fileEntity = await _db.Files.FindAsync(id, ct);
            if (fileEntity == null || string.IsNullOrEmpty(fileEntity.StoragePath))
                return null;
                
            return await _fileStorage.GetFileStreamAsync(fileEntity.StoragePath);
        }
    }
}

