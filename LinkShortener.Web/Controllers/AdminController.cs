
using LinkShortener.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LinkShortener.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly LinkShortenerDbContext _context;

        public AdminController(LinkShortenerDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> BlockedDomains()
        {
            var domains = await _context.BlockedDomains
                .OrderBy(d => d.DomainName)
                .ToListAsync();

            return View(domains);
        }

        public async Task<IActionResult> Statistics()
        {
            // Sistemdeki toplam kısa bağlantı sayısı
            int totalLinks = await _context.Urls.CountAsync();

            // Tüm bağlantıların toplam tıklanma sayısı
            int totalClicks = await _context.Urls
      .SumAsync(u => u.ClickCount ?? 0);

            // En çok tıklanan 5 bağlantı
            var mostClickedLinks = await _context.Urls
                .OrderByDescending(u => u.ClickCount)
                .Take(5)
                .ToListAsync();

            // Günlük toplam tıklanma sayıları
            var dailyStatistics = await _context.LinkStatistics
                .GroupBy(s => s.StatisticsDate)
                .Select(g => new
                {
                    Date = g.Key,
                    TotalClicks = g.Sum(s => s.TotalClicks)
                })
                .OrderBy(g => g.Date)
                .ToListAsync();

            ViewBag.TotalLinks = totalLinks;
            ViewBag.TotalClicks = totalClicks;
            ViewBag.MostClickedLinks = mostClickedLinks;
            ViewBag.DailyStatistics = dailyStatistics;

            ViewBag.DailyLabels = dailyStatistics
             .Select(s => s.Date.ToString("dd.MM.yyyy"))
              .ToList();

            ViewBag.DailyClickCounts = dailyStatistics
                .Select(s => s.TotalClicks)
                .ToList();

            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBlockedDomain(string domainName, string reason)
        {
            if (string.IsNullOrWhiteSpace(domainName))
            {
                TempData["Error"] = "Alan adı boş bırakılamaz.";
                return RedirectToAction("BlockedDomains");
            }

            domainName = domainName.Trim().ToLowerInvariant();

            // Aynı alan adı daha önce eklenmiş mi?
            bool exists = await _context.BlockedDomains
                .AnyAsync(d => d.DomainName.ToLower() == domainName);

            if (exists)
            {
                TempData["Error"] = "Bu alan adı zaten kayıtlı.";
                return RedirectToAction("BlockedDomains");
            }

            var blockedDomain = new LinkShortener.Web.Models.BlockedDomain
            {
                DomainName = domainName,
                Reason = reason?.Trim(),
                CreatedAt = DateTime.Now,
                IsActive = true
            };

            _context.BlockedDomains.Add(blockedDomain);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Alan adı başarıyla engellendi.";

            return RedirectToAction("BlockedDomains");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleBlockedDomain(int id)
        {
            var domain = await _context.BlockedDomains.FindAsync(id);

            if (domain == null)
            {
                TempData["Error"] = "Alan adı bulunamadı.";
                return RedirectToAction("BlockedDomains");
            }

            // Aktifse pasif, pasifse aktif yap.
            domain.IsActive = !domain.IsActive;

            await _context.SaveChangesAsync();

            TempData["Success"] = domain.IsActive
                ? "Alan adı yeniden engellendi."
                : "Alan adının engeli kaldırıldı.";

            return RedirectToAction("BlockedDomains");
        }

    }


}
