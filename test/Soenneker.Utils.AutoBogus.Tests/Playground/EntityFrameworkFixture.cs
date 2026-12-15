using System.Collections.Generic;
using AwesomeAssertions;

namespace Soenneker.Utils.AutoBogus.Tests.Playground;

public class EntityFrameworkFixture
{
    public class Parent
    {
        public virtual Other Other { get; set; } = default!;
        public virtual ICollection<Child> Children { get; set; } = default!;
    }

    public class Child
    {
        public virtual Parent Parent { get; set; } = default!;
        public virtual ICollection<Other> Items { get; set; } = default!;
    }

    public class Other
    {
        public virtual Child Child { get; set; } = default!;
        public virtual ICollection<Item> Items { get; set; } = default!;
    }

    public class Item
    {
        public virtual Other Other { get; set; } = default!;
    }

    [Test]
    public void TestAutoFaker()
    {
        var parent = AutoFaker.GenerateStatic<Parent>(builder => builder.WithTreeDepth(2));
        parent.Should().NotBeNull();
    }
}