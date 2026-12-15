using System.Collections.Generic;
using System.IO;

namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Complex;

public class Video
{
    public List<System.IO.MemoryStream> MemoryStreamsList { get; set; } = default!;

    public Stream[] StreamsArray { get; set; } = default!;

    internal string? Name { get; set; }

    internal string? Id = null;
}
