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
    }
    public class FileService : IFileService
    {
        private readonly AppDbContext _db;
        public FileService(AppDbContext db)
        {
            _db = db;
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
    }
}

