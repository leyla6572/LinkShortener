
using LinkShortener.Web.Data;
using LinkShortener.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace LinkShortener.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly LinkShortenerDbContext _context;

        public HomeController(
            ILogger<HomeController> logger,
            LinkShortenerDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Shorten(string originalUrl)
        {
            // URL kontrolü
            if (!Uri.TryCreate(originalUrl, UriKind.Absolute, out Uri? uri) ||
                (uri.Scheme != Uri.UriSchemeHttp &&
                 uri.Scheme != Uri.UriSchemeHttps))
            {
                ViewBag.Error = "Lütfen geçerli bir URL girin.";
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

            // Deðiþiklikleri veritabanýna kaydet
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
