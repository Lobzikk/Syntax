using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Server.Services;
using Shared.Dtos;

namespace Server.Controllers
{
    [Route("api/graph")]
    [Route("graph")]
    [ApiController]
    public class GraphController : ControllerBase
    {
        private readonly IGraphService _graph;
        public GraphController(IGraphService graph)
        {
            _graph = graph;
        }
        [HttpGet]
        public async Task<ActionResult<GraphDto>> Get()
        {
            return Ok(await _graph.GetGraphDataAsync());
        }
    }
}
