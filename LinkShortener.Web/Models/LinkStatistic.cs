using System;
using System.Collections.Generic;

namespace LinkShortener.Web.Models;

public partial class LinkStatistic
{
    public int Id { get; set; }

    public int UrlId { get; set; }

    public DateOnly StatisticsDate { get; set; }

    public int TotalClicks { get; set; }

    public virtual Url Url { get; set; } = null!;
}
