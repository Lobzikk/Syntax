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
        public TagsController(ITagService tags)
        {
            _tags = tags;
        }
        [HttpGet]
        public async Task<ActionResult<List<TagDto>>> GetAll()
        {
            return Ok(await _tags.GetAllAsync());
        }

        // PUT /tags
        [HttpPut]
        public async Task<IActionResult> ReplaceAll(List<TagDto> newList)
        {
            await _tags.ReplaceAllAsync(newList);
            return NoContent();
        }

        // POST /tags/new
        [HttpPost("new")]
        public async Task<ActionResult<TagDto>> Create(CreateTagRequest request)
        {
            return Ok(await _tags.CreateAsync(request));
        }

        // DELETE /tags/delete?names=a&names=b
        [HttpDelete("delete")]
        public async Task<IActionResult> Delete([FromQuery] List<string> names)
        {
            await _tags.DeleteAsync(names);
            return NoContent();
        }
    }
}
