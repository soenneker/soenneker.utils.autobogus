using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Soenneker.Utils.AutoBogus.Tests.Enums;

namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Complex;

/// <summary>
/// Don't modify this as it's used in benchmarking.
/// </summary>
public sealed class CustomOrder : BaseCustomOrder
{
    public DateTime Timestamp;

    private int _privateFieldId = 0;

    internal int GetPrivateFieldId() => _privateFieldId;

    public const string Constant = "Order2x89ei";

    public string CustomId { get; set; } = default!;

    public int Id { get; }

    public ICalculator Calculator { get; }

    public Guid? Code { get; set; }

    public Status Status { get; set; }

    public DiscountBase[] Discounts { get; set; } = default!;

    public IEnumerable<OrderItem> Items { get; set; } = default!;

    public DateTimeOffset DateCreated { get; set; }

    public ICollection<string> Comments { get; set; } = default!;

    public List<DayOfWeekTypeSmartEnum> DaysOfWeek { get; set; } = default!;

    public Longitude Longitude { get; set; } = default!;

    [JsonPropertyName("nullableDaysOfWeek")]
    public List<DayOfWeekTypeSmartEnum>? NullableDaysOfWeek { get; set; }

    public CustomOrder(int id, ICalculator calculator)
    {
        Id = id;
        Calculator = calculator;
    }
}