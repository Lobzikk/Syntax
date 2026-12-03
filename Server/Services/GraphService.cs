using Microsoft.EntityFrameworkCore;
using Server.Data;
using Shared.Dtos;

namespace Server.Services
{
    public interface IGraphService
    {
        Task<GraphDto> GetGraphDataAsync();
    }
    public class GraphService : IGraphService
    {
        private readonly AppDbContext _db;
        public GraphService(AppDbContext db)
        {
            _db = db;
        }
        public async Task<GraphDto> GetGraphDataAsync()
        {
            var nodes = await _db.Files
                .AsNoTracking()
                .Select(f => new GraphNodeDto
                {
                    Id = f.Id,
                    FullPath = f.FullPath,
                })
                .ToListAsync();

            var edges = await _db.FileLinks
                .AsNoTracking()
                .Select(l => new GraphEdgeDto { From = l.FileAId, To = l.FileBId })
                .ToListAsync();

            return new GraphDto { Edges = edges , Nodes = nodes };
        }
    }
}
