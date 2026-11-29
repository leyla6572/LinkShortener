using System;
using System.Collections.Generic;

namespace LinkShortener.Web.Models;

public partial class ClickLog
{
    public int Id { get; set; }

    public int UrlId { get; set; }

    public DateTime? ClickedAt { get; set; }

    public string? UserAgent { get; set; }

    public virtual Url Url { get; set; } = null!;
}
