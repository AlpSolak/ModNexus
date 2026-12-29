using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace WebUygulamasi;

public class ModController : Controller
{
    private readonly VeritabaniServisi _db;
    private static readonly string[] GecerliRoller = ["USER", "DEVELOPER", "ADMIN"];

    public ModController(VeritabaniServisi db)
    {
        _db = db;
    }

    private int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
    private bool AdminMi => User.IsInRole("ADMIN");

    // ============================================================
    // 1. MOD KATALOĞU, OYUNLAR, ARAMA VE İLİŞKİLER (EKRAN 2)
    // ============================================================
    [HttpGet]
    public async Task<IActionResult> Katalog(string? arama, int? gameId, string? kategori, string? durum)
    {
        try
        {
            var oyunlar = await _db.TumOyunlariGetirAsync();
            var modlar = await _db.ModAraVeFiltreleAsync(arama, gameId, kategori, durum);
            var tumModlar = await _db.TumModlariOzetGetirAsync();

            ViewBag.Oyunlar = oyunlar;
            ViewBag.TumModlar = tumModlar;
            ViewBag.Arama = arama;
            ViewBag.SeciliOyunId = gameId;
            ViewBag.SeciliKategori = kategori;
            ViewBag.SeciliDurum = durum;

            return View(modlar);
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Veritabanı hatası: {VeritabaniServisi.HataMesajiCoz(ex)}";
            return View(Enumerable.Empty<ModItem>());
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "PostgreSQL sunucusuna bağlanılamadı. Veritabanı servisini kontrol edin.";
            return View(Enumerable.Empty<ModItem>());
        }
    }

    [HttpPost]
    [Authorize(Roles = "DEVELOPER,ADMIN")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ModEkle(ModItem mod)
    {
        if (string.IsNullOrWhiteSpace(mod.Name) || string.IsNullOrWhiteSpace(mod.VersionNo) || string.IsNullOrWhiteSpace(mod.SupportedPatch))
        {
            TempData["Hata"] = "Mod adı, sürüm ve desteklenen yama alanları boş olamaz.";
            return RedirectToAction("Katalog");
        }

        try
        {
            mod.Name = mod.Name.Trim();
            mod.VersionNo = mod.VersionNo.Trim();
            mod.SupportedPatch = mod.SupportedPatch.Trim();
            mod.AuthorId = AktifKullaniciId > 0 ? AktifKullaniciId : 1;
            await _db.ModEkleAsync(mod);
            TempData["Mesaj"] = $"\"{mod.Name}\" modu başarıyla eklendi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Mod eklenemedi: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Katalog");
    }

    [HttpPost]
    [Authorize(Roles = "DEVELOPER,ADMIN")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ModGuncelle(ModItem mod)
    {
        if (string.IsNullOrWhiteSpace(mod.Name) || string.IsNullOrWhiteSpace(mod.VersionNo) || string.IsNullOrWhiteSpace(mod.SupportedPatch))
        {
            TempData["Hata"] = "Mod adı, sürüm ve desteklenen yama alanları boş olamaz.";
            return RedirectToAction("Katalog");
        }

        try
        {
            mod.Name = mod.Name.Trim();
            mod.VersionNo = mod.VersionNo.Trim();
            mod.SupportedPatch = mod.SupportedPatch.Trim();
            await _db.ModGuncelleAsync(mod);
            TempData["Mesaj"] = $"\"{mod.Name}\" modu güncellendi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Güncelleme başarısız: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Katalog");
    }

    [HttpPost]
    [Authorize(Roles = "DEVELOPER,ADMIN")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ModSil(int modId)
    {
        try
        {
            await _db.ModSilAsync(modId);
            TempData["Mesaj"] = "Mod başarıyla silindi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Silinemedi: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Katalog");
    }

    [HttpGet]
    public async Task<IActionResult> IliskileriGetir(int modId)
    {
        try
        {
            var iliskiler = await _db.ModIliskileriniGetirAsync(modId);
            return Json(new { basarili = true, veri = iliskiler });
        }
        catch (PostgresException ex)
        {
            return Json(new { basarili = false, mesaj = VeritabaniServisi.HataMesajiCoz(ex) });
        }
        catch (NpgsqlException)
        {
            return Json(new { basarili = false, mesaj = "Veritabanına bağlanılamadı." });
        }
    }

    [HttpPost]
    [Authorize(Roles = "DEVELOPER,ADMIN")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IliskiEkle(int kaynakModId, int hedefModId, string iliskiTipi, string? not)
    {
        try
        {
            var rel = new ModRelation
            {
                SourceModId = kaynakModId,
                TargetModId = hedefModId,
                RelationType = iliskiTipi,
                Note = string.IsNullOrWhiteSpace(not) ? null : not.Trim()
            };
            await _db.IliskiEkleAsync(rel);
            TempData["Mesaj"] = "İlişki kuralı kaydedildi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Kural İhlali (Trigger 2): {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Katalog");
    }

    [HttpPost]
    [Authorize(Roles = "DEVELOPER,ADMIN")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IliskiGuncelle(int kaynakModId, int hedefModId, string iliskiTipi, string? not)
    {
        try
        {
            await _db.IliskiGuncelleAsync(kaynakModId, hedefModId, iliskiTipi, string.IsNullOrWhiteSpace(not) ? null : not.Trim());
            TempData["Mesaj"] = "İlişki kuralı güncellendi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Güncelleme Engeli (Trigger 2): {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Katalog");
    }

    [HttpPost]
    [Authorize(Roles = "DEVELOPER,ADMIN")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IliskiSil(int kaynakModId, int hedefModId)
    {
        try
        {
            await _db.IliskiSilAsync(kaynakModId, hedefModId);
            TempData["Mesaj"] = "İlişki silindi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Silinemedi: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Katalog");
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OyunEkle(Game oyun)
    {
        if (string.IsNullOrWhiteSpace(oyun.Title) || string.IsNullOrWhiteSpace(oyun.Studio) || string.IsNullOrWhiteSpace(oyun.CurrentPatch))
        {
            TempData["Hata"] = "Oyun başlığı, stüdyo ve aktif yama alanları boş olamaz.";
            return RedirectToAction("Katalog");
        }

        try
        {
            oyun.Title = oyun.Title.Trim();
            oyun.Studio = oyun.Studio.Trim();
            oyun.CurrentPatch = oyun.CurrentPatch.Trim();
            await _db.OyunEkleAsync(oyun);
            TempData["Mesaj"] = $"\"{oyun.Title}\" oyunu eklendi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Oyun eklenemedi: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Katalog");
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OyunGuncelle(Game oyun)
    {
        if (string.IsNullOrWhiteSpace(oyun.Title) || string.IsNullOrWhiteSpace(oyun.Studio))
        {
            TempData["Hata"] = "Oyun başlığı ve stüdyo alanları boş olamaz.";
            return RedirectToAction("Katalog");
        }

        try
        {
            oyun.Title = oyun.Title.Trim();
            oyun.Studio = oyun.Studio.Trim();
            await _db.OyunGuncelleAsync(oyun);
            TempData["Mesaj"] = $"\"{oyun.Title}\" oyunu güncellendi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Oyun güncellenemedi: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Katalog");
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OyunSil(int gameId)
    {
        try
        {
            await _db.OyunSilAsync(gameId);
            TempData["Mesaj"] = "Oyun ve ilişkili kayıtları başarıyla silindi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Oyun silinemedi: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Katalog");
    }

    // STORED PROCEDURE: sp_update_game_patch
    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> YamaYayinla(int gameId, string yeniYama)
    {
        if (string.IsNullOrWhiteSpace(yeniYama))
        {
            TempData["Hata"] = "Yeni yama kodu boş olamaz.";
            return RedirectToAction("Katalog");
        }

        try
        {
            await _db.YamaYayinlaProcedureAsync(gameId, yeniYama.Trim());
            TempData["Mesaj"] = $"Yeni yama (v{yeniYama.Trim()}) yayınlandı! Eski yamadaki aktif modlar otomatik OUTDATED yapıldı ve paketlere uyarı gönderildi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Yama yayınlanamadı: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Katalog");
    }

    // ============================================================
    // 2. MOD PAKETLERİM VE ANALİZ (EKRAN 3 - TEK SAYFADA)
    // ============================================================
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Paketler(int? seciliPaketId, bool analizCalistir = false)
    {
        try
        {
            var paketler = (await _db.KullaniciPaketleriniGetirAsync(AktifKullaniciId)).ToList();
            ViewBag.Oyunlar = await _db.TumOyunlariGetirAsync();

            Modpack? seciliPaket = null;
            if (seciliPaketId.HasValue)
            {
                var aday = await _db.PaketBulAsync(seciliPaketId.Value);
                if (aday != null && (aday.UserId == AktifKullaniciId || AdminMi))
                {
                    seciliPaket = aday;
                }
                else
                {
                    TempData["Hata"] = "Seçilen pakete erişim yetkiniz yok.";
                    seciliPaket = paketler.FirstOrDefault();
                }
            }
            else if (paketler.Count > 0)
            {
                seciliPaket = paketler[0];
            }

            if (seciliPaket != null)
            {
                var pakettekiModlar = await _db.PakettekiModlariGetirAsync(seciliPaket.PackId);
                var oyundakiTumModlar = await _db.OyunaAitModlariGetirAsync(seciliPaket.GameId);
                var ekliModIdleri = new HashSet<int>(pakettekiModlar.Select(m => m.ModId));

                ViewBag.SeciliPaket = seciliPaket;
                ViewBag.PakettekiModlar = pakettekiModlar;
                ViewBag.EklenebilirModlar = oyundakiTumModlar.Where(m => !ekliModIdleri.Contains(m.ModId)).ToList();
                ViewBag.AnalizCalistiMi = analizCalistir;

                if (analizCalistir)
                {
                    ViewBag.AnalizSonuclari = await _db.PaketiAnalizEtAsync(seciliPaket.PackId);
                }
            }

            return View(paketler);
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Veritabanı hatası: {VeritabaniServisi.HataMesajiCoz(ex)}";
            return View(Enumerable.Empty<Modpack>());
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "PostgreSQL sunucusuna bağlanılamadı.";
            return View(Enumerable.Empty<Modpack>());
        }
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PaketOlustur(string paketAdi, int gameId)
    {
        if (string.IsNullOrWhiteSpace(paketAdi))
        {
            TempData["Hata"] = "Paket adı boş olamaz.";
            return RedirectToAction("Paketler");
        }

        try
        {
            var p = new Modpack { UserId = AktifKullaniciId, GameId = gameId, PackName = paketAdi.Trim() };
            var id = await _db.PaketOlusturAsync(p);
            TempData["Mesaj"] = $"\"{p.PackName}\" paketi oluşturuldu.";
            return RedirectToAction("Paketler", new { seciliPaketId = id });
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Paket oluşturulamadı: {VeritabaniServisi.HataMesajiCoz(ex)}";
            return RedirectToAction("Paketler");
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
            return RedirectToAction("Paketler");
        }
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PaketGuncelle(int packId, string paketAdi)
    {
        if (string.IsNullOrWhiteSpace(paketAdi))
        {
            TempData["Hata"] = "Paket adı boş olamaz.";
            return RedirectToAction("Paketler", new { seciliPaketId = packId });
        }

        try
        {
            var paket = await _db.PaketBulAsync(packId);
            if (paket == null || (paket.UserId != AktifKullaniciId && !AdminMi))
            {
                TempData["Hata"] = "Bu paketi düzenleme yetkiniz yok.";
                return RedirectToAction("Paketler");
            }

            await _db.PaketGuncelleAsync(packId, paketAdi.Trim());
            TempData["Mesaj"] = "Mod paketinin adı güncellendi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Güncellenemedi: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Paketler", new { seciliPaketId = packId });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PaketeModEkle(int packId, int modId, int sira = 1)
    {
        try
        {
            var paket = await _db.PaketBulAsync(packId);
            if (paket == null || (paket.UserId != AktifKullaniciId && !AdminMi))
            {
                TempData["Hata"] = "Bu pakete mod ekleme yetkiniz yok.";
                return RedirectToAction("Paketler");
            }

            // Trigger 3: trg_validate_pack_item_game
            await _db.PaketeModEkleAsync(packId, modId, sira);
            TempData["Mesaj"] = "Mod pakete eklendi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Mod Eklenemedi (Trigger 3): {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Paketler", new { seciliPaketId = packId });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PakettenModCikar(int packId, int modId)
    {
        try
        {
            var paket = await _db.PaketBulAsync(packId);
            if (paket == null || (paket.UserId != AktifKullaniciId && !AdminMi))
            {
                TempData["Hata"] = "Bu paketten mod çıkarma yetkiniz yok.";
                return RedirectToAction("Paketler");
            }

            await _db.PakettenModCikarAsync(packId, modId);
            TempData["Mesaj"] = "Mod paketten çıkarıldı.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"İşlem başarısız: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Paketler", new { seciliPaketId = packId });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PaketSil(int packId)
    {
        try
        {
            var paket = await _db.PaketBulAsync(packId);
            if (paket == null || (paket.UserId != AktifKullaniciId && !AdminMi))
            {
                TempData["Hata"] = "Bu paketi silme yetkiniz yok.";
                return RedirectToAction("Paketler");
            }

            await _db.PaketSilAsync(packId);
            TempData["Mesaj"] = "Mod paketi silindi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Silinemedi: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Paketler");
    }

    // ============================================================
    // 3. UYARILAR VE ADMIN KULLANICI YÖNETİMİ (EKRAN 4 - TEK SAYFADA)
    // ============================================================
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Uyarilar()
    {
        try
        {
            var uyarilar = await _db.KullaniciUyarilariniGetirAsync(AktifKullaniciId);
            if (AdminMi)
            {
                ViewBag.Kullanicilar = await _db.TumKullanicilariGetirAsync();
                ViewBag.AktifKullaniciId = AktifKullaniciId;
            }
            return View(uyarilar);
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Hata: {VeritabaniServisi.HataMesajiCoz(ex)}";
            return View(Enumerable.Empty<PackAlert>());
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "PostgreSQL sunucusuna bağlanılamadı.";
            return View(Enumerable.Empty<PackAlert>());
        }
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UyariOkundu(int packId, int alertNo)
    {
        try
        {
            if (!AdminMi && !await _db.UyariSahibiMiAsync(packId, AktifKullaniciId))
            {
                TempData["Hata"] = "Bu uyarı üzerinde işlem yapma yetkiniz yok.";
                return RedirectToAction("Uyarilar");
            }

            await _db.UyariyiOkunduYapAsync(packId, alertNo);
            TempData["Mesaj"] = "Uyarı okundu olarak işaretlendi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"İşlem başarısız: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Uyarilar");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UyariSil(int packId, int alertNo)
    {
        try
        {
            if (!AdminMi && !await _db.UyariSahibiMiAsync(packId, AktifKullaniciId))
            {
                TempData["Hata"] = "Bu uyarıyı silme yetkiniz yok.";
                return RedirectToAction("Uyarilar");
            }

            await _db.UyariSilAsync(packId, alertNo);
            TempData["Mesaj"] = "Uyarı silindi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Silinemedi: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Uyarilar");
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RolGuncelle(int userId, string yeniRol)
    {
        if (!GecerliRoller.Contains(yeniRol))
        {
            TempData["Hata"] = "Geçersiz rol seçimi!";
            return RedirectToAction("Uyarilar");
        }

        if (userId == AktifKullaniciId && yeniRol != "ADMIN")
        {
            TempData["Hata"] = "Kendi yönetici yetkinizi bu oturumda düşüremezsiniz.";
            return RedirectToAction("Uyarilar");
        }

        try
        {
            await _db.RolGuncelleAsync(userId, yeniRol);
            TempData["Mesaj"] = "Kullanıcı rolü güncellendi.";
        }
        catch (PostgresException ex)
        {
            TempData["Hata"] = $"Rol güncellenemedi: {VeritabaniServisi.HataMesajiCoz(ex)}";
        }
        catch (NpgsqlException)
        {
            TempData["Hata"] = "Veritabanına bağlanılamadı.";
        }
        return RedirectToAction("Uyarilar");
    }
}
