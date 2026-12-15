using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using AwesomeAssertions;
using Soenneker.Reflection.Cache.Types;
using Soenneker.Utils.AutoBogus.Context;
using Soenneker.Utils.AutoBogus.Generators.Types.DataSets.Base;
using Soenneker.Utils.AutoBogus.Generators.Types.DataTables.Base;

namespace Soenneker.Utils.AutoBogus.Tests;

partial class AutoGeneratorsFixture
{
    public class DataSetGeneratorFacet
        : AutoGeneratorsFixture
    {
        public static IEnumerable<object[]> GetTryCreateGeneratorTestCases()
        {
            yield return [typeof(DataSet), true];
            yield return [typeof(TypedDataSet), true];
            yield return [typeof(object), false];
        }

        [Test]
        [MethodDataSource(nameof(GetTryCreateGeneratorTestCases))]
        public void TryCreateGenerator_Should_Create_Generator(Type dataSetType, bool shouldSucceed)
        {
            var autoFaker = new AutoFaker();
            autoFaker.Initialize();

            AutoFakerContext context = CreateContext(dataSetType);
            CachedType cachedType = autoFaker.CacheService.Cache.GetCachedType(dataSetType);

            // Act
            bool success = BaseDataSetGenerator.TryCreateGenerator(context, cachedType, out BaseDataSetGenerator? generator);

            // Assert
            if (shouldSucceed)
            {
                success.Should().BeTrue();
                generator.Should().NotBeNull();
            }
            else
                success.Should().BeFalse();
        }

        public static IEnumerable<object[]> GetGenerateTestCases()
        {
            yield return [typeof(DataSet)];
            yield return [typeof(TypedDataSet)];
            yield return [typeof(TypedDataSetWithRelations)];
            yield return [typeof(TypedDataSetWithSelfReferencingTable)];
        }

        [Test]
        [MethodDataSource(nameof(GetGenerateTestCases))]
        public void Generate_Should_Return_DataSet(Type dataSetType)
        {
            // Arrange
            AutoFakerContext context = CreateContext(dataSetType);

            CachedType cachedType = context.CurrentType;

            bool success = BaseDataSetGenerator.TryCreateGenerator(context, cachedType, out BaseDataSetGenerator? generator);

            if (!success || generator is null)
                throw new InvalidOperationException($"No generator for {cachedType.Type}.");

            // Act
            object result = generator.Generate(context);

            // Assert
            result.Should().BeOfType(dataSetType);

            var dataSet = (DataSet) result;

            dataSet.Tables.Count.Should().NotBe(0);

            foreach (DataTable? table in dataSet.Tables.OfType<DataTable>())
            {
                table.Columns.Count.Should().NotBe(0);
                table.Rows.Count.Should().NotBe(0);
            }
        }

        [Test]
        [MethodDataSource(nameof(GetGenerateTestCases))]
        public void Generate_Should_Return_DataSet_With_Specified_DataTable_Row_Counts(Type dataSetType)
        {
            // Arrange
            var rowCountByTable = new Dictionary<DataTable, int>();

            //Func<AutoFakerContext, int> rowCountFunctor =
            //    (AutoFakerContext ctx) =>
            //    {
            //        var dataTable = (DataTable)ctx.Instance;

            //        if (!rowCountByTable.TryGetValue(dataTable, out int count))
            //        {
            //            // Because Table2.RecordID is a Primary Key and this Unique, Table2
            //            // must not have more records than Table1 otherwise it is impossible
            //            // to have unique values. So, assuming that the dependent tables
            //            // come last in the DataSet, we have a decreasing count as we progress
            //            // through the list.

            //            count = 100 - (rowCountByTable.Count + 1) * 10;

            //            rowCountByTable[dataTable] = count;
            //        }

            //        return count;
            //    };

            AutoFakerContext context = CreateContext(dataSetType, dataTableRowCountFunctor: 3);

            CachedType cachedType = context.CurrentType;

            bool success = BaseDataSetGenerator.TryCreateGenerator(context, cachedType, out BaseDataSetGenerator? generator);

            if (!success || generator is null)
                throw new InvalidOperationException($"No generator for {cachedType.Type}.");

            // Act
            object result = generator.Generate(context);

            // Assert
            result.Should().BeOfType(dataSetType);

            var dataSet = (DataSet) result;

            dataSet.Tables.Count.Should().NotBe(0);

            foreach (DataTable? table in dataSet.Tables.OfType<DataTable>())
            {
                table.Columns.Count.Should().NotBe(0);

                table.Rows.Count.Should().Be(3);
            }
        }

        internal class TypedDataSet : DataSet
        {
            public TypedDataSet()
            {
                Tables.Add(new DataTableGeneratorFacet.TypedDataTable1());
                Tables.Add(new DataTableGeneratorFacet.TypedDataTable2());
            }
        }

        internal class TypedDataSetWithRelations : DataSet
        {
            public TypedDataSetWithRelations()
            {
                var table1 = new DataTableGeneratorFacet.TypedDataTable1();
                var table2 = new DataTableGeneratorFacet.TypedDataTable2();
                var table3 = new DataTableGeneratorFacet.TypedDataTable3();

                Tables.Add(table3);
                Tables.Add(table2);
                Tables.Add(table1);

                Relations.Add(
                    new DataRelation(relationName: "Relation1", parentColumn: RequireColumn(table1, "RecordID"), childColumn: RequireColumn(table2, "RecordID"), createConstraints: true));
                Relations.Add(
                    new DataRelation(relationName: "Relation2", parentColumn: RequireColumn(table2, "IntColumn"), childColumn: RequireColumn(table3, "ParentIntColumn"), createConstraints: true));
            }
        }

        internal class TypedDataSetWithSelfReferencingTable : DataSet
        {
            public TypedDataSetWithSelfReferencingTable()
            {
                var table = new DataTableGeneratorFacet.TypedDataTable3();

                Tables.Add(table);

                Relations.Add(
                    new DataRelation(relationName: "Relation", parentColumn: RequireColumn(table, "RecordID"), childColumn: RequireColumn(table, "ParentIntColumn"), createConstraints: true));
            }
        }
    }

    public class DataTableGeneratorFacet
        : AutoGeneratorsFixture
    {
        [Test]
        public void Automatic_row_count_respects_unique_parent_capacity()
        {
            using var data = new DataSet();
            DataTable parent = data.Tables.Add("Parent");
            DataTable child = data.Tables.Add("Child");
            DataColumn id = parent.Columns.Add("Id", typeof(int));
            DataColumn link = child.Columns.Add("ParentId", typeof(int));
            link.Unique = true;
            data.Relations.Add("Link", id, link);

            BaseDataTableGenerator.PopulateRows(child, CreateContext(typeof(DataTable), dataTableRowCountFunctor: -1));
            child.Rows.Count.Should().Be(0);
            Action populate = () => BaseDataTableGenerator.PopulateRows(child, CreateContext(typeof(DataTable), dataTableRowCountFunctor: 1));
            populate.Should().Throw<ArgumentException>();
        }

        [Test]
        public void Registered_custom_column_values_use_the_current_faker_context()
        {
            var model = typeof(Dtos.Complex.CustomOrder);
            Soenneker.Gen.Reflection.GeneratedReflection.GetPlan<Dtos.Complex.CustomOrder>().Should().NotBeNull();
            var table = new DataTable();
            table.Columns.Add("Custom", model);
            var context = CreateContext(typeof(DataTable), [new Overrides.CustomOrderOverride()], dataTableRowCountFunctor: 2);
            BaseDataTableGenerator.PopulateRows(table, context);
            table.Rows.Count.Should().Be(2);
            foreach (DataRow row in table.Rows)
                ((Dtos.Complex.CustomOrder)row[0]).CustomId.Should().Be("Blah");
        }

        [Test]
        public void Registered_table_resolves_its_row_type_through_the_generated_consumer_plan()
        {
            var plan = Soenneker.Gen.Reflection.GeneratedReflection.GetPlan<TypedDataTable1>()!;
            plan.TryGetGenericBaseArgument(typeof(TypedTableBase<>), 0, out var compiledRow).Should().BeTrue();
            compiledRow.Should().Be(typeof(TypedDataRow1));

            var context = CreateContext(typeof(TypedDataTable1));
            var cached = context.CacheService.Cache.GetCachedType(typeof(TypedDataTable1));
            BaseDataTableGenerator.IsTypedDataTableType(context, cached, out var row).Should().BeTrue();
            row.Should().Be(compiledRow);
            BaseDataTableGenerator.TryCreateGenerator(context, cached, out var generator).Should().BeTrue();
            generator.Should().BeOfType<Soenneker.Utils.AutoBogus.Generators.Types.DataTables.GeneratedDataTableGenerator>();
        }

        public static IEnumerable<object[]> GetTryCreateGeneratorTestCases()
        {
            yield return [typeof(DataTable), true];
            yield return [typeof(TypedDataTable1), true];
            yield return [typeof(TypedDataTable2), true];
            yield return [typeof(object), false];
        }

        [Test]
        [MethodDataSource(nameof(GetTryCreateGeneratorTestCases))]
        public void TryCreateGenerator_Should_Create_Generator(Type dataTableType, bool shouldSucceed)
        {
            var autoFaker = new AutoFaker();
            autoFaker.Initialize();

            CachedType cachedType = autoFaker.CacheService.Cache.GetCachedType(dataTableType);

            AutoFakerContext context = CreateContext(dataTableType);
            // Act
            bool success = BaseDataTableGenerator.TryCreateGenerator(context, cachedType, out BaseDataTableGenerator? generator);

            // Assert
            if (shouldSucceed)
            {
                success.Should().BeTrue();
                generator.Should().NotBeNull();
            }
            else
                success.Should().BeFalse();
        }

        public static IEnumerable<object[]> GetGenerateTestCases()
        {
            yield return [typeof(DataTable)];
            yield return [typeof(TypedDataTable1)];
            yield return [typeof(TypedDataTable2)];
        }

        [Test]
        [MethodDataSource(nameof(GetGenerateTestCases))]
        public void Generate_Should_Return_DataTable(Type dataTableType)
        {
            // Arrange
            AutoFakerContext context = CreateContext(dataTableType);

            CachedType cachedType = context.CurrentType;

            bool success = BaseDataTableGenerator.TryCreateGenerator(context, cachedType, out BaseDataTableGenerator? generator);

            if (!success || generator is null)
                throw new InvalidOperationException($"No generator for {cachedType.Type}.");

            // Act
            object result = generator.Generate(context);

            // Assert
            result.Should().BeOfType(dataTableType);

            var dataTable = (DataTable) result;

            dataTable.Columns.Count.Should().NotBe(0);
            dataTable.Rows.Count.Should().NotBe(0);
        }

        [Test]
        [MethodDataSource(nameof(GetGenerateTestCases))]
        public void Generate_Should_Return_DataTable_With_Specified_Row_Count(Type dataTableType)
        {
            // Arrange
            const int RowCount = 3;


            AutoFakerContext context = CreateContext(dataTableType, dataTableRowCountFunctor: 3);

            CachedType cachedType = context.CurrentType;

            bool success = BaseDataTableGenerator.TryCreateGenerator(context, cachedType, out BaseDataTableGenerator? generator);

            if (!success || generator is null)
                throw new InvalidOperationException($"No generator for {cachedType.Type}.");

            // Act
            object result = generator.Generate(context);

            // Assert
            result.Should().BeOfType(dataTableType);

            var dataTable = (DataTable) result;

            dataTable.Columns.Count.Should().NotBe(0);
            dataTable.Rows.Count.Should().Be(RowCount);
        }

        internal class TypedDataTable1 : TypedTableBase<TypedDataRow1>
        {
            public TypedDataTable1()
            {
                TableName = "TypedDataTable1";

                Columns.Add(new DataColumn("RecordID", typeof(int)));
                Columns.Add(new DataColumn("BoolColumn", typeof(bool)));
                Columns.Add(new DataColumn("CharColumn", typeof(char)));
                Columns.Add(new DataColumn("SignedByteColumn", typeof(sbyte)));
                Columns.Add(new DataColumn("ByteColumn", typeof(byte)));
                Columns.Add(new DataColumn("ShortColumn", typeof(short)));
                Columns.Add(new DataColumn("UnsignedShortColumn", typeof(ushort)));
                Columns.Add(new DataColumn("IntColumn", typeof(int)));
                Columns.Add(new DataColumn("GuidColumn", typeof(Guid)));

                PrimaryKey = [Columns[0]];
            }
        }

        internal class TypedDataRow1 : DataRow
        {
            public TypedDataRow1(DataRowBuilder builder)
                : base(builder)
            {
            }
        }

        internal class TypedDataTable2 : TypedTableBase<TypedDataRow2>
        {
            public TypedDataTable2()
            {
                TableName = "TypedDataTable2";

                Columns.Add(new DataColumn("RecordID", typeof(int)));
                Columns.Add(new DataColumn("IntColumn", typeof(int)));
                Columns.Add(new DataColumn("UnsignedIntColumn", typeof(uint)));
                Columns.Add(new DataColumn("LongColumn", typeof(long)));
                Columns.Add(new DataColumn("UnsignedLongColumn", typeof(ulong)));
                Columns.Add(new DataColumn("SingleColumn", typeof(float)));
                Columns.Add(new DataColumn("DoubleColumn", typeof(double)));
                Columns.Add(new DataColumn("DecimalColumn", typeof(decimal)));
                Columns.Add(new DataColumn("DateTimeColumn", typeof(DateTime)));
                Columns.Add(new DataColumn("DateTimeOffsetColumn", typeof(DateTimeOffset)));
                Columns.Add(new DataColumn("TimeSpanColumn", typeof(TimeSpan)));
                Columns.Add(new DataColumn("StringColumn", typeof(string)));

                PrimaryKey = [Columns[0]];
            }
        }

        internal class TypedDataRow2 : DataRow
        {
            public TypedDataRow2(DataRowBuilder builder)
                : base(builder)
            {
            }
        }

        internal class TypedDataTable3 : TypedTableBase<TypedDataRow3>
        {
            public TypedDataTable3()
            {
                TableName = "TypedDataTable3";

                Columns.Add(new DataColumn("RecordID", typeof(int)));
                Columns.Add(new DataColumn("ParentIntColumn", typeof(int)));
                Columns.Add(new DataColumn("Value", typeof(string)));
            }
        }

        internal class TypedDataRow3 : DataRow
        {
            public TypedDataRow3(DataRowBuilder builder)
                : base(builder)
            {
            }
        }
    }

    private static DataColumn RequireColumn(DataTable table, string name) =>
        table.Columns[name] ?? throw new InvalidOperationException($"Missing column {name}.");

    static internal Type? ResolveType(string fullTypeName, bool throwOnError)
    {
        foreach (Assembly? assembly in AppDomain.CurrentDomain.GetAssemblies())
            if (assembly.GetType(fullTypeName) is Type type)
                return type;

        if (throwOnError)
            throw new InvalidOperationException($"Unable to resolve type: {fullTypeName}");

        return null;
    }
}
