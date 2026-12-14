using System;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class GuidGenerator : IValueGenerator<Guid>
{
    public Guid GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.Uuid();
    }
}