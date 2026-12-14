using System.Numerics;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class BigIntegerGenerator : IValueGenerator<BigInteger>
{
    public BigInteger GenerateValue(AutoFakerContext context)
    {
        return new BigInteger(context.Faker.Random.Int());
    }
}