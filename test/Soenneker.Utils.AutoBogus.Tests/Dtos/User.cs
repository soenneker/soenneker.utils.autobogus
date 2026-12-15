using System.Net;

namespace Soenneker.Utils.AutoBogus.Tests.Dtos;

public sealed class User
{
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string Email { get; set; } = default!;
    public IPAddress Location { get; set; } = default!;
}