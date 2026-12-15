using System;
using System.Collections.Generic;
using AwesomeAssertions;

namespace Soenneker.Utils.AutoBogus.Tests.Playground;

public class InheritedDictionaryFixture
{
    public class Obj
    {
        public Guid Id { get; set; }
        public Properties Properties { get; set; } = default!;
    }

    public class Properties : Dictionary<Guid, string>
    {
        public Properties()
        { }

        public Properties(IDictionary<Guid, string> dictionary)
            : base(dictionary)
        { }
    }

    [Test]
    public void Should_Populate_Object()
    {
        var obj = AutoFaker.GenerateStatic<Obj>();

        obj.Should().NotBeNull();
        obj.Properties.Should().NotBeNull();
    }
}