using System;
using System.Collections.Generic;

namespace LinkShortener.Web.Models;

public partial class QrcodeRecord
{
    public int Id { get; set; }

    public int UrlId { get; set; }

    public byte[] QrCodeImage { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Url Url { get; set; } = null!;
}
