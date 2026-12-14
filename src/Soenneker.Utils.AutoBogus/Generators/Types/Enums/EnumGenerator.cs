using System;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types.Enums;

internal sealed class EnumGenerator<TType> : IValueGenerator<TType> where TType: struct, Enum
{
    public TType GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.Enum<TType>();
    }
}