using System.Data;

namespace Soenneker.Utils.AutoBogus.Generators.Types.DataTables.Dtos;

internal class ConstrainedColumnInfo
{
    public ForeignKeyConstraint Constraint = null!;

    public DataColumn RelatedColumn = null!;
}