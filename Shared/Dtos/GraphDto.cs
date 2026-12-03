using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Dtos
{
    public class GraphNodeDto
    {
        public int Id { get; set; }
        public string FullPath { get; set; } = string.Empty;
    }
    /// <summary>
    /// both fields are IDs
    /// </summary>
    public class GraphEdgeDto
    {
        public int From { get; set; }
        public int To { get; set; }
    }
    public class GraphDto
    {
        public List<GraphNodeDto> Nodes { get; set; } = [];
        public List<GraphEdgeDto> Edges { get; set; } = [];
    }
}
