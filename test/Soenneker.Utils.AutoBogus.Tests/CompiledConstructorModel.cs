using System;

namespace Soenneker.Utils.AutoBogus.Tests;

public sealed class CompiledConstructorModel
{
    public string Name { get; }
    public int Count { get; }
    public CompiledConstructorModel(Func<int> factory) => throw new InvalidOperationException();
    public CompiledConstructorModel(string name, int count) => (Name, Count) = (name, count);
}
