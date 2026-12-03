using System;
using System.Data;
using System.Reflection;
using Soenneker.Gen.Reflection;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Types.DataTables.Base;

namespace Soenneker.Utils.AutoBogus.Generators.Types.DataTables;

internal sealed class GeneratedDataTableGenerator(GeneratedCall constructor) : BaseDataTableGenerator
{
    protected override DataTable CreateTable(AutoFakerContext context)
    {
        try
        {
            return (DataTable)constructor.Invoke(null)!;
        }
        catch (Exception error)
        {
            // Generic new TTable() exposes constructor failures through TargetInvocationException.
            throw new TargetInvocationException(error);
        }
    }
}
