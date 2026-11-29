using System;
using System.Collections.Generic;

namespace LinkShortener.Web.Models;

public partial class Url
{
    public int Id { get; set; }

    public string OriginalUrl { get; set; } = null!;

    public string ShortCode { get; set; } = null!;

    public int? ClickCount { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual ICollection<ClickLog> ClickLogs { get; set; } = new List<ClickLog>();

    public virtual ICollection<LinkReport> LinkReports { get; set; } = new List<LinkReport>();

    public virtual ICollection<LinkStatistic> LinkStatistics { get; set; } = new List<LinkStatistic>();

    public virtual ICollection<QrcodeRecord> QrcodeRecords { get; set; } = new List<QrcodeRecord>();
}
