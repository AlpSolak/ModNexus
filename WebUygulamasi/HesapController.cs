using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace WebUygulamasi;

public class HesapController : Controller
{
    private readonly VeritabaniServisi _db;

    public HesapController(VeritabaniServisi db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Giris(string? sekme = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Katalog", "Mod");

        ViewBag.AktifSekme = sekme == "kayit" ? "kayit" : "giris";
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(string kullanici, string sifre)
    {
        ViewBag.AktifSekme = "giris";
        if (string.IsNullOrWhiteSpace(kullanici) || string.IsNullOrWhiteSpace(sifre))
        {
            TempData["Hata"] = "Lütfen kullanıcı adı ve şifrenizi giriniz.";
            return View();
        }

        try
        {
            var u = await _db.KullaniciBulAsync(kullanici.Trim());
            if (u == null || !BCrypt.Net.BCrypt.Verify(sifre, u.PasswordHash))
            {
                TempData["Hata"] = "Geçersiz kullanıcı adı veya şifre!";
                return View();
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, u.UserId.ToString()),
                new(ClaimTypes.Name, u.Username),
                new(ClaimTypes.Email, u.Email),
                new(ClaimTypes.Role, u.Role)
            };

            var kimlik = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(kimlik));

            TempData["Mesaj"] = $"Hoş geldiniz, {u.Username}! ({u.Role} yetkisi ile giriş yapıldı)";
            return RedirectToAction("Katalog", "Mod");
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Veritabanı hatası: {VeritabaniServisi.HataMesajiCoz(ex)}";
            return View();
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "PostgreSQL sunucusuna bağlanılamadı. Lütfen veritabanı servisinin çalıştığından emin olun.";
            return View();
        }
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Katalog", "Mod");

        ViewBag.AktifSekme = "kayit";
        return View("Giris");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(string kullanici, string email, string sifre)
    {
        ViewBag.AktifSekme = "kayit";
        if (string.IsNullOrWhiteSpace(kullanici) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(sifre))
        {
            TempData["Hata"] = "Tüm alanlar zorunludur.";
            return View("Giris");
        }

        if (kullanici.Trim().Length < 3)
        {
            TempData["Hata"] = "Kullanıcı adı en az 3 karakter olmalıdır.";
            return View("Giris");
        }

        if (!email.Contains('@'))
        {
            TempData["Hata"] = "Lütfen geçerli bir e-posta adresi giriniz.";
            return View("Giris");
        }

        if (sifre.Length < 6)
        {
            TempData["Hata"] = "Şifre en az 6 karakter olmalıdır.";
            return View("Giris");
        }

        try
        {
            var varMi = await _db.KullaniciVeyaEmailVarMiAsync(kullanici.Trim(), email.Trim());
            if (varMi)
            {
                TempData["Hata"] = "Bu kullanıcı adı veya e-posta zaten kullanımda!";
                return View("Giris");
            }

            var hash = BCrypt.Net.BCrypt.HashPassword(sifre);
            await _db.KullaniciKaydetAsync(kullanici.Trim(), email.Trim(), hash, "USER");

            TempData["Mesaj"] = "Hesabınız başarıyla oluşturuldu! Şimdi giriş yapabilirsiniz.";
            return RedirectToAction("Giris");
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Kayıt başarısız: {VeritabaniServisi.HataMesajiCoz(ex)}";
            return View("Giris");
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "PostgreSQL sunucusuna bağlanılamadı. Lütfen veritabanı servisinin çalıştığından emin olun.";
            return View("Giris");
        }
    }

    [HttpGet]
    public IActionResult Yetkisiz()
    {
        TempData["Hata"] = "Bu işlem için gerekli yetkiye sahip değilsiniz.";
        return RedirectToAction("Katalog", "Mod");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Mesaj"] = "Başarıyla çıkış yapıldı.";
        return RedirectToAction("Giris");
    }
}
