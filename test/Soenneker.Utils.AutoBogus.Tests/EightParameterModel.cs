namespace Soenneker.Utils.AutoBogus.Tests;

public sealed class EightParameterModel
{
    public EightParameterModel(int first, int second, int third, int fourth, int fifth, int sixth, int seventh, int eighth)
    {
        Values = (first, second, third, fourth, fifth, sixth, seventh, eighth);
    }

    public (int, int, int, int, int, int, int, int) Values { get; }
}
