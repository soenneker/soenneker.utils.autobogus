using System.Collections.Generic;

namespace Soenneker.Utils.AutoBogus.Tests.Dtos;

public class Product<TId>
{
    public Product()
    {
        Code = new ProductCode();
    }

    public TId Id { get; set; } = default!;
    public ProductCode Code { get; }
    public string Name { get; set; } = default!;
    public Product<TId> Parent { get; set; } = default!;

    protected ICollection<string> Notes { get; } = new List<string>();
}