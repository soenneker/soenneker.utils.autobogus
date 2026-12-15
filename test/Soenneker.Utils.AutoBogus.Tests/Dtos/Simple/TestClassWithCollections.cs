using System;
using System.Collections.Generic;
using Soenneker.Utils.AutoBogus.Tests.Dtos.Complex;

namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Simple;

public class TestClassWithCollections
{
    // Collections of primitives - should be generated
    public List<string> StringList { get; set; } = default!;
    public ICollection<int> IntCollection { get; set; } = default!;
    public IEnumerable<Guid> GuidEnumerable { get; set; } = default!;
    
    // Collections of complex types - should be skipped when ShallowGenerate is enabled
    public List<OrderItem> OrderItemList { get; set; } = default!;
    public ICollection<Product> ProductCollection { get; set; } = default!;
    public IEnumerable<Order> OrderEnumerable { get; set; } = default!;
}

public class TestClassWithDictionaries
{
    // Dictionaries with primitive values - should be generated
    public Dictionary<string, int> StringIntDictionary { get; set; } = default!;
    public Dictionary<int, string> IntStringDictionary { get; set; } = default!;
    public IDictionary<string, Guid> StringGuidDictionary { get; set; } = default!;
    
    // Dictionaries with complex values - should be skipped when ShallowGenerate is enabled
    public Dictionary<string, OrderItem> StringOrderItemDictionary { get; set; } = default!;
    public Dictionary<int, Product> IntProductDictionary { get; set; } = default!;
    public IDictionary<string, Order> StringOrderDictionary { get; set; } = default!;
}

