using System;
using System.Collections.Generic;
using System.Text;

namespace Shared.Dtos
{
    public class TagDto
    {
        public int Id { get; set;  }
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = "#fff";
    }
    public class CreateTagRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = "#fff";
    }
}
