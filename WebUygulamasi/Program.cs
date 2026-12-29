using Dapper;
using Microsoft.AspNetCore.Authentication.Cookies;
using Npgsql;
using WebUygulamasi;

// Hızlı veritabanı sıfırlama CLI modu: dotnet run -- --db-sifirla
if (args.Contains("--db-sifirla", StringComparer.OrdinalIgnoreCase))
{
    try
    {
        var baseDir = Directory.GetCurrentDirectory();
        var config = new ConfigurationBuilder()
            .SetBasePath(baseDir)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        var dbServis = new VeritabaniServisi(config);
        var kokDizin = File.Exists(Path.Combine(baseDir, "01_Veritabani_Sema_ve_Mantik.sql"))
            ? baseDir
            : Directory.GetParent(baseDir)?.FullName ?? baseDir;

        var semaYolu = Path.Combine(kokDizin, "01_Veritabani_Sema_ve_Mantik.sql");
        var veriYolu = Path.Combine(kokDizin, "02_Ornek_Veriler.sql");

        if (!File.Exists(semaYolu) || !File.Exists(veriYolu))
        {
            Console.Error.WriteLine($"SQL dosyalari bulunamadi: {kokDizin}");
            Environment.ExitCode = 1;
            return;
        }

        using var conn = (NpgsqlConnection)dbServis.BaglantiAl();
        await conn.OpenAsync();

        Console.WriteLine("1/2 - Veritabani semasi ve PL/pgSQL kurallari yukleniyor...");
        await conn.ExecuteAsync(await File.ReadAllTextAsync(semaYolu));

        Console.WriteLine("2/2 - Ornek veriler yukleniyor...");
        await conn.ExecuteAsync(await File.ReadAllTextAsync(veriYolu));

        Console.WriteLine("Veritabani basariyla sifirlandi ve ornek veriler yuklendi.");
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Veritabani sifirlama hatasi: {ex.Message}");
        Environment.ExitCode = 1;
    }
    return;
}

var builder = WebApplication.CreateBuilder(args);

// 1. Dapper snake_case sütun eşleşmesi
Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;

// 2. MVC ve Cookie Kimlik Doğrulama
builder.Services.AddControllersWithViews();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Hesap/Giris";
        options.LogoutPath = "/Hesap/Cikis";
        options.AccessDeniedPath = "/Hesap/Yetkisiz";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });
builder.Services.AddAuthorization();

// 3. Tekil Veritabanı Yöneticisi
builder.Services.AddSingleton<VeritabaniServisi>();

var app = builder.Build();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Mod}/{action=Katalog}/{id?}");

app.Run();
