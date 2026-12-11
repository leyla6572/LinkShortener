
using LinkShortener.Web.Data;
using LinkShortener.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using QRCoder;
using LinkShortener.Web.Services;

namespace LinkShortener.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly LinkShortenerDbContext _context;
        private readonly ISafeBrowsingService _safeBrowsingService;

        public HomeController(
            ILogger<HomeController> logger,
            LinkShortenerDbContext context,
            ISafeBrowsingService safeBrowsingService)
        {
            _logger = logger;
            _context = context;
            _safeBrowsingService = safeBrowsingService;
        }

        public IActionResult Index()
        {
            return View();
        }
       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Shorten(
            string originalUrl,
            CancellationToken cancellationToken = default)
        {
            // URL kontrolü
            if (!Uri.TryCreate(originalUrl, UriKind.Absolute, out Uri? uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps))
            {
                ViewBag.Error = "Lütfen geçerli bir URL girin.";
                return View("Index");
            }

            string domain = uri.Host.ToLower();

            bool isBlocked = await _context.BlockedDomains
                .AnyAsync(b => b.DomainName.ToLower() == domain && b.IsActive);

            if (isBlocked)
            {
                ViewBag.Error = "Bu alan adý güvenlik nedeniyle engellenmiþtir.";
                ViewBag.OriginalUrl = originalUrl;
                return View("Index");
            }

            var safeBrowsingResult = await _safeBrowsingService.CheckUrlAsync(
                originalUrl,
                cancellationToken);

            if (safeBrowsingResult.Status == SafeBrowsingCheckStatus.Threat)
            {
                ViewBag.Error = "Bu URL güvenlik nedeniyle kýsaltýlamýyor.";
                return View("Index");
            }

            if (safeBrowsingResult.Status == SafeBrowsingCheckStatus.Failed)
            {
                ViewBag.Error = "Güvenlik kontrolü þu anda yapýlamýyor. Lütfen daha sonra tekrar deneyin.";
                return View("Index");
            }

            // Benzersiz kýsa kod oluþturma
            string shortCode;

            do
            {
                shortCode = Guid.NewGuid().ToString("N")[..7];
            }
            while (await _context.Urls.AnyAsync(u => u.ShortCode == shortCode));

            // Yeni URL kaydý oluþturma
            var newUrl = new Url
            {
                OriginalUrl = originalUrl,
                ShortCode = shortCode
            };

            // Veritabanýna kaydetme
            _context.Urls.Add(newUrl);
            await _context.SaveChangesAsync();

            // Kýsa baðlantýyý oluþturma
            ViewBag.ShortenedUrl =
             $"{Request.Scheme}://{Request.Host}/{shortCode}";

            ViewBag.ShortCode = shortCode;

            return View("Index");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateQRCode(string shortCode)
        {
            // Kýsa baðlantýyý veritabanýnda bul
            var url = await _context.Urls
                .FirstOrDefaultAsync(u => u.ShortCode == shortCode);

            if (url == null)
            {
                return NotFound("Kýsa baðlantý bulunamadý.");
            }

            // Kýsa URL oluþtur
            string shortUrl = $"{Request.Scheme}://{Request.Host}/{shortCode}";

            // QR kod oluþtur
            using QRCodeGenerator qrGenerator = new QRCodeGenerator();
            using QRCodeData qrCodeData = qrGenerator.CreateQrCode(
                shortUrl,
                QRCodeGenerator.ECCLevel.Q);

            PngByteQRCode qrCode = new PngByteQRCode(qrCodeData);
            byte[] qrCodeBytes = qrCode.GetGraphic(20);

            // QR kodunu veritabanýna kaydet
            var qrRecord = new QrcodeRecord
            {
                UrlId = url.Id,
                QrCodeImage = qrCodeBytes,
                CreatedAt = DateTime.Now
            };

            _context.QrcodeRecords.Add(qrRecord);
            await _context.SaveChangesAsync();

            // QR kod görselini kullanýcýya gönder
            ViewBag.ShortenedUrl = shortUrl;
            ViewBag.ShortCode = shortCode;
            ViewBag.QrCodeBase64 = Convert.ToBase64String(qrCodeBytes);

            return View("Index");
        }
        [HttpGet]
        public async Task<IActionResult> RedirectToOriginal(string code)
        {
            // Kýsa kodu veritabanýnda ara
            var url = await _context.Urls
                .FirstOrDefaultAsync(u => u.ShortCode == code);

            // Kayýt bulunamazsa 404 sayfasý göster
            if (url == null)
            {
                return NotFound("Kýsa baðlantý bulunamadý.");
            }

            // Toplam týklama sayýsýný artýr
            url.ClickCount++;

            // Týklama kaydýný oluþtur
            var clickLog = new ClickLog
            {
                UrlId = url.Id,
                ClickedAt = DateTime.Now,
                UserAgent = Request.Headers.UserAgent.ToString()
            };

            _context.ClickLogs.Add(clickLog);

            // Bugünün tarihini al
            DateOnly today = DateOnly.FromDateTime(DateTime.Now);

            // Bugüne ait istatistik kaydýný ara
            var statistic = await _context.LinkStatistics
                .FirstOrDefaultAsync(s =>
                    s.UrlId == url.Id &&
                    s.StatisticsDate == today);

            if (statistic != null)
            {
                // Kayýt varsa týklama sayýsýný artýr
                statistic.TotalClicks++;
            }
            else
            {
                // Kayýt yoksa yeni istatistik oluþtur
                var newStatistic = new LinkStatistic
                {
                    UrlId = url.Id,
                    StatisticsDate = today,
                    TotalClicks = 1
                };

                _context.LinkStatistics.Add(newStatistic);
            }

            // Tüm deðiþiklikleri veritabanýna kaydet
            await _context.SaveChangesAsync();

            // Asýl adrese yönlendir
            return Redirect(url.OriginalUrl);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
