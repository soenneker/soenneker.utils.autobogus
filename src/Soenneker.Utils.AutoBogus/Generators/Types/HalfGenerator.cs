using System;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class HalfGenerator : IValueGenerator<Half>
{
    public Half GenerateValue(AutoFakerContext context)
    {
        return (Half)context.Faker.Random.Float(-65504, 65504);
    }
}