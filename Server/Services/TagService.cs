using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Data.Entities;
using Shared.Dtos;

namespace Server.Services
{
    public interface ITagService
    {
        Task<List<TagDto>> GetAllAsync();
        Task<TagDto> CreateAsync(CreateTagRequest request);
        Task ReplaceAllAsync(List<TagDto> tags);
        Task DeleteAsync(List<string> names);
    }
    public class TagService : ITagService
    {
        private readonly AppDbContext _db;
        public TagService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<TagDto>> GetAllAsync()
        {
            return await _db.Tags
                .AsNoTracking()
                .OrderBy(t => t.Name)
                .Select(t => new TagDto { Name = t.Name, Color = t.Color, Id = t.Id })
                .ToListAsync();
        }
        public async Task<TagDto> CreateAsync(CreateTagRequest request)
        {
            string name = request.Name;

            var existing = await _db.Tags.FirstOrDefaultAsync(t => t.Name == name);

            if (existing != null)
                return new TagDto { Color = existing.Color, Id = existing.Id, Name = existing.Name };

            var entity = new TagEntity { Name = name };

            _db.Tags.Add(entity);

            await _db.SaveChangesAsync();

            return new TagDto { Color = entity.Color, Id = entity.Id, Name = entity.Name };
        }

        public async Task ReplaceAllAsync(List<TagDto> tags)
        {
            var newNames = tags
                .Select(t => t.Name.Trim())
                .Where(n => n.Length > 0)
                .Distinct()
                .ToList();

            var existing = await _db.Tags.ToListAsync();

            _db.Tags.RemoveRange(existing.Where(t => !newNames.Contains(t.Name)));

            var existingNames = existing.Select(t => t.Name).ToHashSet();
            _db.Tags.AddRange(newNames
                .Where(n => !existingNames.Contains(n))
                .Select(n => new TagEntity { Name = n }));

            await _db.SaveChangesAsync();
        }

        public async Task DeleteAsync(List<string> names)
        {
            await _db.Tags.Where(t => names.Contains(t.Name)).ExecuteDeleteAsync();
        }
    }
}
