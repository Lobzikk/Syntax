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

        Task<FileDto> CreateFileAsync(CreateFileRequest request);
        Task<List<FileDto>> GetAllFilesAsync();
    }

    public class FileService : IFileService
    {
        private readonly AppDbContext _db = null!;

        public FileService(AppDbContext db)
        {
            _db = db;
        }

        public async Task AddLinkAsync(int firstId, int secondId)
        {
            if (firstId == secondId) throw new ArgumentException("A file cannot link to itself.");
            int a = Math.Min(firstId, secondId);
            int b = Math.Max(firstId, secondId);

            bool exists = await _db.FileLinks.AnyAsync(l => l.FileAId == a && l.FileBId == b);
            if (exists) return;

            // ВОТ ЗДЕСЬ ИСПОЛЬЗУЕМ КОНСТРУКТОР С ПАРАМЕТРАМИ (a, b)
            _db.FileLinks.Add(new FileLinkEntity(a, b));
            await _db.SaveChangesAsync();
        }

        public async Task RemoveLinkAsync(int firstId, int secondId)
        {
            int a = Math.Min(firstId, secondId);
            int b = Math.Max(firstId, secondId);
            var link = await _db.FileLinks.FirstOrDefaultAsync(l => l.FileAId == a && l.FileBId == b);
            if (link != null)
            {
                _db.FileLinks.Remove(link);
                await _db.SaveChangesAsync();
            }
        }

        public async Task<List<int>> GetLinkedFileIdsAsync(int fileId)
        {
            return await _db.FileLinks
                .AsNoTracking()
                .Where(l => l.FileAId == fileId || l.FileBId == fileId)
                .Select(l => l.FileAId == fileId ? l.FileBId : l.FileAId)
                .ToListAsync();
        }

        public async Task<FileDto> CreateFileAsync(CreateFileRequest request)
        {
            return new FileDto { Id = 1, FileName = request.FileName, Content = request.Content };
        }

        public async Task<List<FileDto>> GetAllFilesAsync()
        {
            return new List<FileDto>
            {
                new FileDto { Id = 1, FileName = "Note1.md", Content = "Hello" },
                new FileDto { Id = 2, FileName = "Note2.md", Content = "World" }
            };
        }
    }
}