using System;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class DateOnlyGenerator
    : IValueGenerator<DateOnly>
{
    public DateOnly GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Date.RecentDateOnly();
    }
}