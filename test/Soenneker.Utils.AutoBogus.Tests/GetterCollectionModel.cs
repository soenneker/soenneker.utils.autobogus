using System.Collections.Generic;

namespace Soenneker.Utils.AutoBogus.Tests;

public sealed class GetterCollectionModel
{
    public List<int> Items { get; } = [];
    public Dictionary<int, string> Labels { get; } = [];
}
