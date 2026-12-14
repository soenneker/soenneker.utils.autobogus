using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class SByteGenerator
    : IValueGenerator<sbyte>
{
    public sbyte GenerateValue(AutoFakerContext context)
    {
      return context.Faker.Random.SByte();
    }
}