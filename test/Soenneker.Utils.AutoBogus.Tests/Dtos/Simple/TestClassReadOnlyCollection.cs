using System.Collections.ObjectModel;

namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Simple;

public class TestClassReadOnlyCollection
{
    public ReadOnlyCollection<string> Strings { get; set; } = default!;
}