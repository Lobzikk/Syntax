using Microsoft.AspNetCore.Mvc;
using Server.Services;
using Shared.Dtos;

namespace Server.Controllers
{
    [ApiController]
    [Route("api/files")]
    public class FilesController : ControllerBase
    {
        private readonly IFileService _fileService;
        private const long MaxFileSize = 100L * 1024 * 1024;

        public FilesController(IFileService fileService)
        {
            _fileService = fileService;
        }

        [HttpPost("cat")]
        [RequestSizeLimit(104_857_600)]
        public async Task<IActionResult> CreateOrUpdateFile([FromForm] string path, [FromForm] string name, [FromForm] List<string>? tags, [FromForm] IFormFile file, CancellationToken ct)
        {
            if (file == null || file.Length <= 0)
                return BadRequest("No file provided");
            
            if (file.Length > MaxFileSize)
                return BadRequest($"File size exceeds maximum allowed size of {MaxFileSize} bytes");

            await using var stream = file.OpenReadStream();
            var fileDto = await _fileService.SaveFileAsync(
                name,
                path,
                file.Length,
                stream,
                tags,
                ct);

            return Ok(fileDto);
        }

        [HttpGet("ls")]
        public async Task<IActionResult> ListFiles([FromQuery] string path, CancellationToken ct)
        {
            var files = await _fileService.GetFilesInDirectoryAsync(path, ct);
            return Ok(files);
        }

        [HttpGet("find")]
        public async Task<IActionResult> SearchFiles([FromQuery] string path, [FromQuery] List<string>? tags, [FromQuery] string? nameQuery, CancellationToken ct)
        {
            var files = await _fileService.FindFilesAsync(path, tags, nameQuery, ct);
            return Ok(files);
        }

        [HttpGet("cd")]
        public async Task<IActionResult> ChangeDirectory([FromQuery] string path, CancellationToken ct)
        {
            // This endpoint could be used to validate or set a working directory
            // For now we'll just return OK with the path
            return Ok(new { Path = path });
        }

        [HttpGet("{id:int}/download")]
        public async Task<IActionResult> DownloadFile(int id, CancellationToken ct)
        {
            try 
            {
                var file = await _fileService.GetFileByIdAsync(id, ct);
                
                if (file == null)
                    return NotFound();
                    
                var stream = await _fileService.DownloadFileContentAsync(id, ct);
                
                if (stream == null)
                    return NotFound();
                    
                return File(stream, "application/octet-stream", file.Name);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteFile(int id, CancellationToken ct)
        {
            await _fileService.DeleteFileAsync(id, ct);
            return NoContent();
        }
    }
}