using System.ComponentModel.DataAnnotations;

namespace Shared.Dtos
{
    public class FileDto
    {
        public int Id { get; set; }
        
        [Required]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        public string Path { get; set; } = string.Empty;
        
        public long Size { get; set; }
        
        public string? StoragePath { get; set; }
    }
}