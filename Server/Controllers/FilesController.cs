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
        private readonly ILoggerService _logger;
        private const long MaxFileSize = 100L * 1024 * 1024;

        public FilesController(IFileService fileService, ILoggerService logger)
        {
            _fileService = fileService;
            _logger = logger;
        }

        [HttpPost("cat")]
        [RequestSizeLimit(104_857_600)]
        public async Task<IActionResult> CreateOrUpdateFile([FromForm] string path, [FromForm] string name, [FromForm] List<string>? tags, [FromForm] IFormFile file, CancellationToken ct)
        {
            _logger.Log("POST /api/files/cat");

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
            _logger.Log("GET /api/files/ls");
            var files = await _fileService.GetFilesInDirectoryAsync(path, ct);
            return Ok(files);
        }

        [HttpGet("find")]
        public async Task<IActionResult> SearchFiles([FromQuery] string path, [FromQuery] List<string>? tags, [FromQuery] string? nameQuery, CancellationToken ct)
        {
            _logger.Log("GET /api/files/find");
            var files = await _fileService.FindFilesAsync(path, tags, nameQuery, ct);
            return Ok(files);
        }

        [HttpPut("{id:int}/tags")]
        public async Task<IActionResult> UpdateFileTags(int id, [FromBody] List<string> tags, CancellationToken ct)
        {
            _logger.Log($"PUT /api/files/{id}/tags");
            var updated = await _fileService.UpdateFileTagsAsync(id, tags, ct);
            return updated ? NoContent() : NotFound();
        }

        [HttpPut("{id:int}/links/{linkedId:int}")]
        public async Task<IActionResult> AddFileLink(int id, int linkedId, CancellationToken ct)
        {
            _logger.Log($"PUT /api/files/{id}/links/{linkedId}");
            if (id == linkedId)
                return BadRequest("A file cannot link to itself.");

            var added = await _fileService.AddLinkAsync(id, linkedId, ct);
            return added ? NoContent() : NotFound();
        }

        [HttpDelete("{id:int}/links/{linkedId:int}")]
        public async Task<IActionResult> RemoveFileLink(int id, int linkedId)
        {
            _logger.Log($"DELETE /api/files/{id}/links/{linkedId}");
            await _fileService.RemoveLinkAsync(id, linkedId);
            return NoContent();
        }

        [HttpGet("cd")]
        public async Task<IActionResult> ChangeDirectory([FromQuery] string path, CancellationToken ct)
        {
            _logger.Log("GET /api/files/cd");
            return Ok(new { Path = path });
        }

        [HttpGet("{id:int}/download")]
        public async Task<IActionResult> DownloadFile(int id, CancellationToken ct)
        {
            _logger.Log($"GET /api/files/{id}/download");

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
            _logger.Log($"DELETE /api/files/{id}");
            await _fileService.DeleteFileAsync(id, ct);
            return NoContent();
        }
    }
}