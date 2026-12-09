using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Server.Services;
using Shared.Dtos;

namespace Server.Controllers
{
    [Route("api/tags")]
    [ApiController]
    public class TagsController : ControllerBase
    {
        private readonly ITagService _tags;
        private readonly ILoggerService _logger;

        public TagsController(ITagService tags, ILoggerService logger)
        {
            _tags = tags;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<List<TagDto>>> GetAll()
        {
            _logger.Log("GET /api/tags");
            return Ok(await _tags.GetAllAsync());
        }

        // PUT /tags
        [HttpPut]
        public async Task<IActionResult> ReplaceAll(List<TagDto> newList)
        {
            _logger.Log("PUT /api/tags");
            await _tags.ReplaceAllAsync(newList);
            return NoContent();
        }

        // POST /tags/new
        [HttpPost("new")]
        public async Task<ActionResult<TagDto>> Create(CreateTagRequest request)
        {
            _logger.Log("POST /api/tags/new");
            return Ok(await _tags.CreateAsync(request));
        }

        // DELETE /tags/delete?names=a&names=b
        [HttpDelete("delete")]
        public async Task<IActionResult> Delete([FromQuery] List<string> names)
        {
            _logger.Log("DELETE /api/tags/delete");
            await _tags.DeleteAsync(names);
            return NoContent();
        }
    }
}