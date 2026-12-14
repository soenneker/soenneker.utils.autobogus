using System;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class TimeOnlyGenerator : IValueGenerator<TimeOnly>
{
    public TimeOnly GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Date.RecentTimeOnly();
    }
}