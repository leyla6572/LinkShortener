using System;
using System.Collections.Generic;

namespace LinkShortener.Web.Models;

public partial class BlockedDomain
{
    public int Id { get; set; }

    public string DomainName { get; set; } = null!;

    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool IsActive { get; set; }
}
