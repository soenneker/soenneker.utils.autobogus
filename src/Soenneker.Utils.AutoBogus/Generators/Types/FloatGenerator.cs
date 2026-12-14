using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class FloatGenerator : IValueGenerator<float>
{
    public float GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.Float();
    }
}