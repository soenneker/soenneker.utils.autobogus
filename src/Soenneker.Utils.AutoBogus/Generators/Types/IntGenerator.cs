using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class IntGenerator : IValueGenerator<int>
{
    public int GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.Int();
    }
}