using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Abstract;

namespace Soenneker.Utils.AutoBogus.Generators.Types;

internal sealed class CharGenerator
    : IValueGenerator<char>
{
    public char GenerateValue(AutoFakerContext context)
    {
        return context.Faker.Random.Char();
    }
}