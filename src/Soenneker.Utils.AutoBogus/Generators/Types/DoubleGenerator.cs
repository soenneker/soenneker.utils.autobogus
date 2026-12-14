using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class DoubleGenerator
    : IValueGenerator<double>
{
    public double GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.Double();
    }
}