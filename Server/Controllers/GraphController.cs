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
        private readonly ILoggerService _logger;

        public GraphController(IGraphService graph, ILoggerService logger)
        {
            _graph = graph;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<GraphDto>> Get()
        {
            _logger.Log("GET /api/graph");
            return Ok(await _graph.GetGraphDataAsync());
        }
    }
}