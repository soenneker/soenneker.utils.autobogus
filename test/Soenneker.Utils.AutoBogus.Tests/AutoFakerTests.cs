using AwesomeAssertions;
using Soenneker.Utils.AutoBogus.Tests.Dtos.Complex;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Soenneker.Utils.AutoBogus.Config;
using Soenneker.Utils.AutoBogus.Tests.Dtos.Simple;
using Soenneker.Utils.AutoBogus.Tests.Overrides;
using System.Linq;
using System.Reflection;
using Soenneker.Reflection.Cache.Options;
using Soenneker.Utils.AutoBogus.Tests.Dtos;
using Soenneker.Utils.AutoBogus.Tests.Dtos.Simple.Delegates;
using System;

namespace Soenneker.Utils.AutoBogus.Tests;

public class AutoFakerTests
{
    [Test]
    public void Generate_order_should_generate()
    {
        var faker = new AutoFaker();

        var order = faker.Generate<Order>();
        order.Should()
             .NotBeNull();
    }

    [Test]
    public void Generate_dictionary_skips_keys_that_cannot_be_instantiated()
    {
        var faker = new AutoFaker();

        faker.Generate<Dictionary<IDisposable, string>>().Should().BeEmpty();
        faker.Generate<System.Collections.ObjectModel.ReadOnlyDictionary<IDisposable, string>>().Should().BeEmpty();
        faker.Generate<System.Collections.Immutable.ImmutableDictionary<IDisposable, string>>().Should().BeEmpty();
    }

    [Test]
    public void Generate_dictionary_should_generate()
    {
        var faker = new AutoFaker();

        var dictionary = faker.Generate<Dictionary<int, string>>();
        dictionary.Should()
                  .NotBeNull();
    }

    [Test]
    public void Generate_struct_should_generate()
    {
        var faker = new AutoFaker();

        var structObj = faker.Generate<TestStruct>();
        structObj.Should()
                 .NotBeNull();
    }

    [Test]
    public void Generate_record_should_generate()
    {
        var faker = new AutoFaker();

        var record = faker.Generate<TestRecord>();
        record.Should()
              .NotBeNull();
        record.Name.Should()
              .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_record_struct_should_generate()
    {
        var faker = new AutoFaker();

        var record = faker.Generate<TestRecordStruct>();

        record.Should()
              .NotBeNull();
        record.Name.Should()
              .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_TestClassWithNumber_should_generate()
    {
        var faker = new AutoFaker();

        var testClass = faker.Generate<TestClassWithNumber<int>>();

        testClass.Should()
                 .NotBeNull();
        testClass.Number.Should()
                 .NotBe(0);
    }

    [Test]
    public void Generate_BigInteger_should_generate()
    {
        var faker = new AutoFaker();

        var testClass = faker.Generate<TestClassWithBigInteger>();

        testClass.Should()
                 .NotBeNull();
        testClass.BigInteger.Should()
                 .NotBeNull();
    }

    [Test]
    public void Generate_Exception_should_generate()
    {
        var faker = new AutoFaker();

        var testClass = faker.Generate<TestClassWithException>();

        testClass.Should()
                 .NotBeNull();
        testClass.Exception.Should()
                 .NotBeNull();
    }

    [Test]
    public void Generate_TestClassEmpty_should_generate()
    {
        var faker = new AutoFaker();

        var record = faker.Generate<TestClassEmpty>();
        record.Should()
              .NotBeNull();
    }

    [Test]
    public void Generate_TestClassWithPrivateStaticReadOnlyField_should_generate()
    {
        var faker = new AutoFaker();
        var result = faker.Generate<TestClassWithPrivateStaticReadOnlyField>();
        TestClassWithPrivateStaticReadOnlyField.GetDefaultValue().Should().Be("test");
        result.Should()
              .NotBeNull();
    }

    [Test]
    public void Generate_TestClassWithPrivateStaticReadOnlyFieldAndProperty_should_generate()
    {
        var faker = new AutoFaker();
        var result = faker.Generate<TestClassWithPrivateStaticReadOnlyFieldAndProperty>();
        TestClassWithPrivateStaticReadOnlyFieldAndProperty.GetDefaultValue().Should().Be("test");
        result.Should()
              .NotBeNull();
        result.Property.Should()
              .NotBeNull();
    }

    [Test]
    public void Generate_TestRecordWithRecursiveConstructor_should_generate()
    {
        var faker = new AutoFaker();

        var record = faker.Generate<TestRecordWithRecursiveConstructor>();
        record.Should()
              .NotBeNull();
        record.Name.Should()
              .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_TestClassWithRecursiveConstructor_should_generate()
    {
        var faker = new AutoFaker();

        var classObj = faker.Generate<TestClassWithRecursiveConstructor>();
        classObj.Should()
                .NotBeNull();
        classObj.Name.Should()
                .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_TestClassWithRecursiveEnumerableConstructor_should_generate()
    {
        var faker = new AutoFaker();

        var classObj = faker.Generate<TestClassWithRecursiveEnumerableConstructor>();
        classObj.Should()
                .NotBeNull();
        classObj.Name.Should()
                .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_TestClassIReadOnlyCollection_should_generate()
    {
        var faker = new AutoFaker();

        var classObj = faker.Generate<TestClassIReadOnlyCollection>();
        classObj.Should()
                .NotBeNull();
        classObj.Ints.Should()
                .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_TestClassCollection_should_generate()
    {
        var faker = new AutoFaker();

        var classObj = faker.Generate<TestClassCollection>();
        classObj.Should()
                .NotBeNull();
        classObj.Strings.Should()
                .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_TestClassReadOnlyCollection_should_generate()
    {
        var faker = new AutoFaker();

        var classObj = faker.Generate<TestClassReadOnlyCollection>();
        classObj.Should()
                .NotBeNull();
        classObj.Strings.Should()
                .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_Product_should_generate()
    {
        var faker = new AutoFaker();

        var product = faker.Generate<Product>();
        product.Should()
               .NotBeNull();
        product.GetRevisions.Should()
               .NotBeNullOrEmpty();
        product.ReadOnlySet.Should()
               .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_many_Orders_should_generate()
    {
        var faker = new AutoFaker();

        var stopwatch = Stopwatch.StartNew();

        for (var i = 0; i < 1000; i++)
        {
            var order = faker.Generate<Order>();
        }

        stopwatch.Stop();
    }

    [Test]
    public void Generate_many_int_should_generate()
    {
        var faker = new AutoFaker();

        var intList = new List<int>();

        for (var i = 0; i < 1000; i++)
        {
            var generated = faker.Generate<int>();
            intList.Add(generated);
        }

        intList.Count.Should()
               .Be(1000);
    }

    [Test]
    public void Generate_with_override_should_give_result()
    {
        for (var i = 0; i < 100; i++)
        {
            var config = new AutoFakerConfig
            {
                Overrides =
                [
                    new BaseCustomOrderOverride(),
                    new LongitudeOverride(),
                    new CustomOrderOverride()
                ]
            };

            var autoFaker = new AutoFaker(config);

            var order = autoFaker.Generate<CustomOrder>();
            order.CustomId.Should()
                 .Be("Blah");
        }
    }

    [Test]
    public void Generate_with_default_RepeatCount_should_generate_correct_count()
    {
        var autoFaker = new AutoFaker();

        var order = autoFaker.Generate<CustomOrder>();
        order.Items.Should().HaveCount(1);
    }

    [Test]
    public void Generate_with_set_RepeatCount_should_generate_correct_count()
    {
        var autoFaker = new AutoFaker
        {
            Config =
            {
                RepeatCount = 3
            }
        };

        var order = autoFaker.Generate<CustomOrder>();
        order.Items.Should().HaveCount(3);
    }

    [Test]
    public void Generate_with_smartenum_should_generate()
    {
        var config = new AutoFakerConfig
        {
            Overrides =
            [
                new BaseCustomOrderOverride(),
                new LongitudeOverride(),
                new CustomOrderOverride()
            ]
        };

        var autoFaker = new AutoFaker(config);

        var order = autoFaker.Generate<CustomOrder>();

        order.NullableDaysOfWeek.Should()
             .NotBeEmpty();

        order.Longitude.Should()
             .NotBeNull();
        CustomOrder.Constant.Should()
                   .Be("Order2x89ei");
    }

    [Test]
    public void Generate_Stream_should_not_be_null()
    {
        var faker = new AutoFaker();

        var stream = faker.Generate<Stream>();
        stream.Should()
              .NotBeNull();
    }

    [Test]
    public void Generate_MemoryStream_should_not_be_null()
    {
        var faker = new AutoFaker();

        var stream = faker.Generate<System.IO.MemoryStream>();
        stream.Should()
              .NotBeNull();
    }

    [Test]
    public void Generate_Video_should_generate()
    {
        var faker = new AutoFaker();

        var video = faker.Generate<Video>();
        video.Should()
             .NotBeNull();
        video.MemoryStreamsList.Should()
             .NotBeNullOrEmpty();
        video.StreamsArray.Should()
             .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_should_generate_internal_property()
    {
        var faker = new AutoFaker();

        var video = faker.Generate<Video>();
        video.Name.Should()
             .NotBeNull();
    }

    [Test]
    public void Generate_should_generate_internal_field()
    {
        var faker = new AutoFaker();

        var video = faker.Generate<Video>();
        video.Id.Should()
             .NotBeNull();
    }

    [Test]
    public void Generate_ImmutableList_should_generate()
    {
        var faker = new AutoFaker();

        var immutableListDto = faker.Generate<ImmutableListDto>();
        immutableListDto.Should()
                        .NotBeNull();
        immutableListDto.List.Should()
                        .NotBeNullOrEmpty();
        immutableListDto.IList.Should()
                        .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_ImmutableArray_should_generate()
    {
        var faker = new AutoFaker();

        var immutableListDto = faker.Generate<ImmutableArrayDto>();
        immutableListDto.Should()
                        .NotBeNull();
        immutableListDto.Array.Should()
                        .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_TestClassWithAbstractClassParameter_should_generate()
    {
        var faker = new AutoFaker();

        var obj = faker.Generate<TestClassWithAbstractClassParameter>();
        obj.Should()
           .NotBeNull();
        obj.TestClass.Should()
           .BeNull();
    }

    [Test]
    public void Generate_TestClassWithDerivedClassParameter_should_generate()
    {
        var faker = new AutoFaker();

        var obj = faker.Generate<TestClassWithDerivedClassParameter>();
        obj.Should()
           .NotBeNull();
        obj.TestClass.Should()
           .NotBeNull();
    }

    [Test]
    public void Generate_TestConcreteRestrictedSetterDerived_should_populate_inherited_properties()
    {
        var faker = new AutoFaker();

        var obj = faker.Generate<TestConcreteRestrictedSetterDerived>();

        obj.Should()
           .NotBeNull();
        obj.Derived.Should()
           .NotBeNullOrEmpty();
        obj.Title.Should()
           .NotBeNullOrEmpty();
        obj.Sequence.Should()
           .NotBeNull();
        obj.Magnitude.Should()
           .NotBeNull();
    }

    [Test]
    public void Generate_with_IncludeInheritedProperties_false_should_populate_only_declared_members()
    {
        var faker = new AutoFaker(new AutoFakerConfig { IncludeInheritedProperties = false });

        var obj = faker.Generate<TestConcreteRestrictedSetterDerived>();

        obj.Should()
           .NotBeNull();
        obj.Derived.Should()
           .NotBeNullOrEmpty();
        obj.Title.Should()
           .BeNull();
        obj.Sequence.Should()
           .BeNull();
        obj.Magnitude.Should()
           .BeNull();
    }

    [Test]
    public void Generate_with_IncludeInheritedProperties_true_should_populate_inherited_properties()
    {
        var faker = new AutoFaker(new AutoFakerConfig { IncludeInheritedProperties = true });

        var obj = faker.Generate<TestConcreteRestrictedSetterDerived>();

        obj.Should()
           .NotBeNull();
        obj.Derived.Should()
           .NotBeNullOrEmpty();
        obj.Title.Should()
           .NotBeNullOrEmpty();
        obj.Sequence.Should()
           .NotBeNull();
        obj.Magnitude.Should()
           .NotBeNull();
    }

    [Test]
    public void Generate_AutoFakerIncludeInheritedProperties_true_overrides_global_false()
    {
        var faker = new AutoFaker(new AutoFakerConfig { IncludeInheritedProperties = false });

        var obj = faker.Generate<TestConcreteRestrictedSetterDerivedForceInclude>();

        obj.Should()
           .NotBeNull();
        obj.Derived.Should()
           .NotBeNullOrEmpty();
        obj.Title.Should()
           .NotBeNullOrEmpty();
        obj.Sequence.Should()
           .NotBeNull();
        obj.Magnitude.Should()
           .NotBeNull();
    }

    [Test]
    public void Generate_AutoFakerIncludeInheritedProperties_false_overrides_global_true()
    {
        var faker = new AutoFaker(new AutoFakerConfig { IncludeInheritedProperties = true });

        var obj = faker.Generate<TestConcreteRestrictedSetterDerivedForceExclude>();

        obj.Should()
           .NotBeNull();
        obj.Derived.Should()
           .NotBeNullOrEmpty();
        obj.Title.Should()
           .BeNull();
        obj.Sequence.Should()
           .BeNull();
        obj.Magnitude.Should()
           .BeNull();
    }

    [Test]
    public void TestClassWithFuncCtor_should_be_null()
    {
        var autoFaker = new AutoFaker();
        var obj = autoFaker.Generate<TestClassWithFuncCtor<int>>();
        obj.Should()
           .BeNull();
    }

    [Test]
    public void Generate_Action_should_be_null()
    {
        AutoFaker generator = new();
        var result = generator.Generate<Action>();
        result.Should()
              .BeNull();
    }

    [Test]
    public void Generate_ActionString_should_be_null()
    {
        AutoFaker generator = new();
        var result = generator.Generate<Action<string>>();
        result.Should()
              .BeNull();
    }

    [Test]
    public void Generate_Func_should_be_null()
    {
        AutoFaker generator = new();
        var result = generator.Generate<Func<string, string>>();
        result.Should()
              .BeNull();
    }

    [Test]
    public void Generate_TestClassWithAutoPropertyAction_should_not_be_null_but_property_should_be()
    {
        AutoFaker generator = new();
        var result = generator.Generate<TestClassWithAutoPropertyAction>();
        result.Should()
              .NotBeNull();
        result.Action.Should()
              .BeNull();
    }

    [Test]
    public void Generate_TestClassWithAutoPropertyFunc_should_not_be_null_but_property_should_be()
    {
        AutoFaker generator = new();
        var result = generator.Generate<TestClassWithAutoPropertyFunc>();
        result.Should()
              .NotBeNull();
        result.Func.Should()
              .BeNull();
    }

    [Test]
    public void Generate_TestClassWithReadOnlyStringField_should_be_null()
    {
        var autoFaker = new AutoFaker();
        var obj = autoFaker.Generate<TestClassWithReadOnlyStringField>();
        obj._string.Should()
           .BeNull();
    }

    [Test]
    public void Generate_TestClassWithPropertyChangedEvent_should_not_be_null()
    {
        var autoFaker = new AutoFaker();
        var obj = autoFaker.Generate<TestClassWithPropertyChangedEvent>();
        obj.Should().NotBeNull();
        string? changed = null;
        obj.PropertyChanged += (_, args) => changed = args.PropertyName;
        obj.RaisePropertyChanged("Name");
        changed.Should().Be("Name");
    }

    [Test]
    public void Generate_TestClassWithDelegate_should_not_be_null()
    {
        var autoFaker = new AutoFaker();
        var obj = autoFaker.Generate<TestClassWithDelegate>();
        obj.Should()
           .NotBeNull();
    }

    [Test]
    public void TestClassWithPrivateProperty_should_be_null()
    {
        var autoFaker = new AutoFaker
        {
            Config =
            {
                ReflectionCacheOptions = new ReflectionCacheOptions
                {
                    FieldFlags = BindingFlags.Public
                }
            }
        };

        var obj = autoFaker.Generate<TestClassWithPrivateField>();
        obj.GetValue()
           .Should()
           .BeNull();
    }

    [Test]
    public void TestClassWithTupleStringString_should_not_be_null()
    {
        var autoFaker = new AutoFaker();

        var obj = autoFaker.Generate<TestClassWithTupleStringString>();
        obj.Value.Item1.Should()
           .NotBeNull();
        obj.Value.Item2.Should()
           .NotBeNull();
    }

    [Test]
    public void TestClassWithNullableInt_should_not_be_null()
    {
        var autoFaker = new AutoFaker();

        var obj = autoFaker.Generate<TestClassWithNullableInt>();
        obj.Value.Should()
           .NotBeNull();
    }

    [Test]
    public void UseSeed_should_generate_same_value()
    {
        var faker1 = new AutoFaker();
        faker1.UseSeed(1);
        var value1 = faker1.Generate<int>();

        var faker2 = new AutoFaker();
        faker2.UseSeed(1);
        var value2 = faker2.Generate<int>();

        value1.Should()
              .Be(value2);
    }

    [Test]
    public void Generate_with_recursive_depth_0_should_generate()
    {
        var faker = new AutoFaker
        {
            Config =
            {
                RecursiveDepth = 0
            }
        };

        var testClass = faker.Generate<TestClassWithRecursiveConstructor>();
        testClass.Name.Should()
                 .NotBeNull();
        testClass.Child.Should()
                 .BeNull();
    }

    [Test]
    public void Generate_with_recursive_depth_0_should_set_first_level_properties_but_not_children()
    {
        var faker = new AutoFaker
        {
            Config =
            {
                RecursiveDepth = 0
            }
        };

        var testClass = faker.Generate<TestClassWithRecursiveConstructor>();

        testClass.Name.Should()
                 .NotBeNull();
        testClass.Age.Should()
                 .NotBe(0);

        testClass.Child.Should()
                 .BeNull();

        var order = faker.Generate<Order>();

        order.Id.Should()
             .NotBe(0);
        order.Code.Should()
             .NotBeNull();
        order.Status.Should()
             .BeDefined();
        order.DateCreated.Should()
             .NotBe(default);

        order.Items.Should()
             .NotBeNull();
        order.Items.Should()
             .BeEmpty();
        order.Discounts.Should()
             .NotBeNull();
        order.Discounts.Should()
             .BeEmpty();
        order.Comments.Should()
             .NotBeNull();
        order.Comments.Should()
             .BeEmpty();
    }

    [Test]
    public void Generate_with_recursive_depth_1_should_generate()
    {
        var faker = new AutoFaker
        {
            Config =
            {
                RecursiveDepth = 1
            }
        };

        var testClass = faker.Generate<TestClassWithRecursiveConstructor>();
        testClass.Name.Should()
                 .NotBeNull();
        testClass.Child.Should()
                 .NotBeNull();
        testClass.Child.Child.Should()
                 .BeNull();
    }

    [Test]
    public void Generate_with_recursive_depth_2_should_generate()
    {
        var faker = new AutoFaker
        {
            Config =
            {
                RecursiveDepth = 2
            }
        };

        var testClass = faker.Generate<TestClassWithRecursiveConstructor>();
        testClass.Name.Should()
                 .NotBeNull();
        testClass.Child.Should()
                 .NotBeNull();
        testClass.Child.Child.Should()
                 .NotBeNull();
        testClass.Child.Child.Child.Should()
                 .BeNull();
    }

    [Test]
    public void Generate_with_recursive_depth_3_should_generate()
    {
        var faker = new AutoFaker
        {
            Config =
            {
                RecursiveDepth = 3
            }
        };

        var testClass = faker.Generate<TestClassWithRecursiveConstructor>();
        testClass.Name.Should()
                 .NotBeNull();
        testClass.Child.Should()
                 .NotBeNull();
        testClass.Child.Child.Should()
                 .NotBeNull();
        testClass.Child.Child.Child.Should()
                 .NotBeNull();
        testClass.Child.Child.Child.Child.Should()
                 .BeNull();
    }

    [Test]
    public void Generate_with_recursive_depth_4_should_generate()
    {
        var faker = new AutoFaker
        {
            Config =
            {
                RecursiveDepth = 4
            }
        };

        var testClass = faker.Generate<TestClassWithRecursiveConstructor>();
        testClass.Name.Should()
                 .NotBeNull();
        testClass.Child.Should()
                 .NotBeNull();
        testClass.Child.Child.Should()
                 .NotBeNull();
        testClass.Child.Child.Child.Should()
                 .NotBeNull();
        testClass.Child.Child.Child.Child.Should()
                 .NotBeNull();
        testClass.Child.Child.Child.Child.Child.Should()
                 .BeNull();
    }

    [Test]
    public void Generate_TestClassWithArrayIntCtor_should_not_be_null()
    {
        AutoFaker generator = new();
        var result = generator.Generate<TestClassWithArrayIntCtor>();
        result.Should()
              .NotBeNull();
        result._ints.Should()
              .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_TestClassWithArrayStringCtor_should_not_be_null()
    {
        AutoFaker generator = new();
        var result = generator.Generate<TestClassWithArrayStringCtor>();
        result.Should()
              .NotBeNull();
        result._strings.Should()
              .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_TestClassWithArrayIntProperty_should_not_be_null()
    {
        AutoFaker generator = new();
        var result = generator.Generate<TestClassWithArrayIntProperty>();
        result.Should()
              .NotBeNull();
        result.Values.Should()
              .NotBeNullOrEmpty();
    }

    [Test]
    public void Generate_TestClassWithArrayStringProperty_should_not_be_null()
    {
        AutoFaker generator = new();
        var result = generator.Generate<TestClassWithArrayStringProperty>();
        result.Should()
              .NotBeNull();
        result.Values.Should()
              .NotBeNullOrEmpty();
    }
}
