using System;
using System.Collections.Generic;

namespace LinkShortener.Web.Models;

public partial class LinkReport
{
    public int Id { get; set; }

    public int UrlId { get; set; }

    public string ReportReason { get; set; } = null!;

    public DateTime ReportedAt { get; set; }

    public string ReportStatus { get; set; } = null!;

    public virtual Url Url { get; set; } = null!;
}
