using System;
using System.Collections.Generic;
using Soenneker.Utils.AutoBogus.Tests.Dtos.Abstract;
using Soenneker.Utils.AutoBogus.Tests.Enums;

namespace Soenneker.Utils.AutoBogus.Tests.Dtos;

public sealed class Item
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!;
    public Product<int> ProductInt { get; set; } = default!;
    public Product<string> ProductString { get; set; } = default!;
    public decimal Price { get; set; }
    public uint Quantity { get; set; }
    public Units Units { get; set; } = default!;
    public ItemStatus Status { get; set; }
    public Uri InfoLink { get; set; } = default!;
    public ICollection<string> Comments { get; set; } = default!;
    public User ProcessedBy { get; set; } = default!;
    public string SupplierEmail { get; set; } = default!;
    public ITimestamp Timestamp { get; set; } = default!;
    public ISet<string> Amendments { get; set; } = default!;
}