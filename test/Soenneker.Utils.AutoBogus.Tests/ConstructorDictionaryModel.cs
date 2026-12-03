using System.Collections.Generic;

namespace Soenneker.Utils.AutoBogus.Tests;

public sealed class ConstructorDictionaryModel : Dictionary<int, string>
{
    public ConstructorDictionaryModel() { }
    public ConstructorDictionaryModel(IEnumerable<KeyValuePair<int, string>> items) : base(items) { }
    public ConstructorDictionaryModel(IDictionary<int, string> items) : base(items) { }
}
