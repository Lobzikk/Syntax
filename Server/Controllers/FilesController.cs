using Microsoft.AspNetCore.Mvc;
using Server.Services;
using Shared.Dtos;

namespace Server.Controllers
{
    [Route("api/files")]
    [ApiController]
    public class FilesController : ControllerBase
    {
        private readonly IFileService _fileService;

        public FilesController(IFileService fileService)
        {
            _fileService = fileService;
        }

        [HttpGet("ls")]
        public async Task<IActionResult> GetFiles()
        {
            var files = await _fileService.GetAllFilesAsync();
            return Ok(files);
        }

        [HttpPost("cat")]
        public async Task<IActionResult> CreateFile([FromBody] CreateFileRequest request)
        {
            var result = await _fileService.CreateFileAsync(request);
            return Ok(result);
        }
    }
}