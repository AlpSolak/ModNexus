# ModNexus — Oyun Modu ve Uyumluluk Yönetim Sistemi

Oyunlar için mod kataloglarını, zorunlu bağımlılıkları (`REQUIRES`), çakışma kurallarını (`CONFLICTS`) ve mod paketlerini PostgreSQL veritabanı düzeyinde yöneten web uygulaması.

**GitHub Deposu:** https://github.com/AlpSolak/ModNexus

## Proje Dosya Yapısı

```text
ModNexusProje/
├── Calistir.bat                      # Uygulamayı tek tıkla başlatır (http://localhost:5000)
├── Veritabani_Sifirla.bat            # Veritabanını tek tıkla sıfırlar ve örnek verileri yükler
├── 01_Veritabani_Sema_ve_Mantik.sql  # 7 saf 3NF tablo, 4 indeks, 3 Trigger, 1 Procedure, 1 Function
├── 02_Ornek_Veriler.sql              # 3 kullanıcı, 4 oyun, 18 mod, 7 ilişki ve 6 mod paketi
├── BMT311_Proje_Raporu.docx          # Proje raporu
├── README.md
└── WebUygulamasi/                    # C# .NET 8 ASP.NET Core MVC (Npgsql + Dapper + BCrypt)
    ├── Program.cs                    # --db-sifirla CLI modu, Dapper eşlemesi ve Cookie auth
    ├── Modeller.cs                   # Tüm veritabanı varlık modelleri
    ├── VeritabaniServisi.cs          # Parametreli Dapper sorguları ve PL/pgSQL çağrıları
    ├── HesapController.cs            # Giriş, Kayıt, Yetkisiz erişim ve Çıkış işlemleri
    ├── ModController.cs              # Oyun/Mod/İlişki/Paket CRUD, Analiz ve Uyarı/Rol yönetimi
    ├── appsettings.Example.json      # Şifresiz örnek bağlantı yapılandırması
    ├── Properties/launchSettings.json
    └── Views/
        ├── Shared/_Layout.cshtml     # Bootstrap 5 CDN, koyu/açık tema ve canlı uyarı rozeti
        ├── Hesap/Giris.cshtml        # Sekmeli Giriş & Kayıt ekranı
        └── Mod/
            ├── Katalog.cshtml        # Oyunlar, Modlar, Çoklu Arama, Yama & İlişkiler
            ├── Paketler.cshtml       # Mod Paketleri ve Uyumluluk Analizi
            └── Uyarilar.cshtml       # Zayıf Varlık Uyarıları ve Admin Rol Yönetimi
```

## Hızlı Kurulum ve Kullanım

1. **Yapılandırma Dosyası:**
   - `WebUygulamasi/appsettings.Example.json` dosyasını aynı klasöre **`appsettings.json`** adıyla kopyalayın.
   - İçindeki `POSTGRES_SIFRENIZ` alanına kendi yerel PostgreSQL parolanızı yazın. (`appsettings.json` güvenlik nedeniyle `.gitignore` içindedir.)

2. **Veritabanını Sıfırlama / İlk Kurulum:**
   - PostgreSQL üzerinde `modnexus` adında bir veritabanı oluşturun.
   - `Veritabani_Sifirla.bat` dosyasına çift tıklayın (veya `01_Veritabani_Sema_ve_Mantik.sql` ve `02_Ornek_Veriler.sql` dosyalarını pgAdmin'de sırayla çalıştırın).
   - Komut satırından çalıştırmak için: `cd WebUygulamasi && dotnet run -- --db-sifirla`

3. **Uygulamayı Başlatma:**
   - `Calistir.bat` dosyasına çift tıklayın (veya `cd WebUygulamasi && dotnet run`).
   - Uygulama `http://localhost:5000` adresinde açılır. Üst menüdeki ay/güneş düğmesiyle **Açık / Koyu Tema** geçişi yapılabilir (seçim tarayıcıda saklanır).

## Hazır Demo Hesapları

| Rol | Kullanıcı Adı | Şifre | Yetki Özeti |
| :--- | :--- | :--- | :--- |
| `ADMIN` | `admin` | `admin123` | Oyun CRUD, Yama Yayınla (`sp_update_game_patch`), Mod/İlişki CRUD, Kullanıcı Rol Yönetimi |
| `DEVELOPER` | `developer` | `developer123` | Mod ekleme/düzenleme/silme, Modlar arası `REQUIRES`/`CONFLICTS` kuralları |
| `USER` | `user` | `user123` | Katalog arama/inceleme, Mod paketi CRUD, Uyumluluk analizi (`fn_analyze_modpack`), Uyarı yönetimi |

## Örnek Mod Paketleri

* **Skyrim SE Görsel & Arayüz Koleksiyonu** (`user`) — Eksik `SKSE64` bağımlılığı ve `ELFX`–`RLO` çakışması içerir.
* **Witcher 3 Next-Gen Stabil Paket** (`user`) — %100 sağlıklıdır; `admin` tarafından `4.05` yaması yayınlandığında otomatik `WARNING` durumuna geçer.
* **Night City Yenileme Paketi** (`user`) — `BROKEN` mod (`Vehicle Combat Overhaul`) ve eksik `Native Settings UI` içerir.
* **BG3 Genişletilmiş Parti & Büyü Paketi** (`user`) — Eksik `Norbyte Script Extender` ve `Party Limit Begone`–`Alternate Party XP` çakışması içerir.
* **Witcher 3 Oynanış Revizyonu** (`developer`) — Eski yama modu (`Auto Apply Oils` — `OUTDATED`) içerir.
* **Cyberpunk 2077 Temel Altyapı** (`admin`) — Bağımlılık zinciri tam sağlanmış sağlıklı pakettir.
