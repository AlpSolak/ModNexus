namespace WebUygulamasi;

// 1. KULLANICI MODELİ (users tablosu)
public class User
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "USER"; // USER, DEVELOPER, ADMIN
    public DateTime CreatedAt { get; set; }
}

// 2. OYUN MODELİ (games tablosu)
public class Game
{
    public int GameId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Studio { get; set; } = string.Empty;
    public string CurrentPatch { get; set; } = string.Empty;
    public int ReleaseYear { get; set; }
}

// 3. MOD MODELİ (mods tablosu)
public class ModItem
{
    public int ModId { get; set; }
    public int GameId { get; set; }
    public int AuthorId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "Grafik"; // Grafik, Oynanis, Arayuz, Arac, Ses
    public string VersionNo { get; set; } = "1.0";
    public string SupportedPatch { get; set; } = "1.0";
    public string Status { get; set; } = "ACTIVE"; // ACTIVE, OUTDATED, BROKEN
    public string? Description { get; set; }

    // Join ile gelen alanlar
    public string? GameTitle { get; set; }
    public string? AuthorName { get; set; }
    public int LoadOrder { get; set; } = 1;
}

// 4. MOD İLİŞKİSİ MODELİ (mod_relations tablosu - M:N Öz-İlişki)
public class ModRelation
{
    public int SourceModId { get; set; }
    public int TargetModId { get; set; }
    public string RelationType { get; set; } = "REQUIRES"; // REQUIRES, CONFLICTS
    public string? Note { get; set; }

    public string? SourceModName { get; set; }
    public string? TargetModName { get; set; }
}

// 5. MOD PAKETİ MODELİ (modpacks tablosu)
public class Modpack
{
    public int PackId { get; set; }
    public int UserId { get; set; }
    public int GameId { get; set; }
    public string PackName { get; set; } = string.Empty;
    public string HealthStatus { get; set; } = "HEALTHY"; // HEALTHY, WARNING, BROKEN
    public DateTime CreatedAt { get; set; }

    public string? GameTitle { get; set; }
    public string? OwnerUsername { get; set; }
    public int ModCount { get; set; }
    public int UnreadAlertCount { get; set; }
}

// 6. PAKET UYARISI MODELİ (pack_alerts tablosu - ZAYIF VARLIK)
public class PackAlert
{
    public int PackId { get; set; }
    public int AlertNo { get; set; } // Kısmi Anahtar (Partial Key)
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }

    public string? PackName { get; set; }
}

// 7. ANALİZ SONUCU MODELİ (fn_analyze_modpack fonksiyon çıktısı)
public class AnalysisResult
{
    public string IssueType { get; set; } = string.Empty; // MISSING_DEP, CONFLICT, OUTDATED_OR_BROKEN
    public string Severity { get; set; } = "WARNING"; // CRITICAL, DANGER, WARNING
    public string ModName { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
}
