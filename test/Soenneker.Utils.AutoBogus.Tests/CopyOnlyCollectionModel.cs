using System.Collections.Generic;

namespace Soenneker.Utils.AutoBogus.Tests;

public sealed class CopyOnlyCollectionModel(IEnumerable<int> items) : List<int>(items);
