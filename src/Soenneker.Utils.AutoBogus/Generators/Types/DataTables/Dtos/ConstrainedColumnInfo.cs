using System.Data;

namespace Soenneker.Utils.AutoBogus.Generators.Types.DataTables.Dtos;

internal class ConstrainedColumnInfo
{
    public required ForeignKeyConstraint Constraint;

    public required DataColumn RelatedColumn;
}