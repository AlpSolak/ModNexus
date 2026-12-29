using System.Data;
using Dapper;
using Npgsql;

namespace WebUygulamasi;

public class VeritabaniServisi
{
    private readonly string _baglantiDizesi;

    public VeritabaniServisi(IConfiguration config)
    {
        _baglantiDizesi = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection bağlantı dizesi appsettings.json içinde tanımlı olmalıdır.");
    }

    public IDbConnection BaglantiAl() => new NpgsqlConnection(_baglantiDizesi);

    public static string HataMesajiCoz(PostgresException ex)
    {
        return ex.SqlState switch
        {
            "P0001" => ex.MessageText,
            "23505" => ex.ConstraintName switch
            {
                "users_username_key" => "Bu kullanıcı adı zaten kullanımda.",
                "users_email_key" => "Bu e-posta adresi zaten kayıtlı.",
                "games_title_key" => "Bu isimde bir oyun zaten kayıtlı.",
                "mods_game_id_name_key" => "Seçili oyunda bu isimde bir mod zaten mevcut.",
                "mod_relations_pkey" => "Bu iki mod arasında aynı yönde zaten bir ilişki kuralı tanımlı.",
                "modpack_items_pkey" => "Bu mod zaten paketinizde bulunuyor.",
                _ => "Aynı kayıt sistemde zaten mevcut."
            },
            "23503" => "İlişkili kayıtlar bulunduğu için bu işlem gerçekleştirilemedi.",
            "23514" => "Girilen değer veritabanı kurallarına uygun değil (örn. çıkış yılı 1990-2035 arası, yükleme sırası >= 1 olmalıdır).",
            _ => ex.MessageText
        };
    }

    // ============================================================
    // 1. KULLANICI İŞLEMLERİ
    // ============================================================
    public async Task<User?> KullaniciBulAsync(string kadiVeyaEmail)
    {
        using var db = BaglantiAl();
        const string sql = "SELECT * FROM users WHERE username = @K OR email = @K LIMIT 1;";
        return await db.QuerySingleOrDefaultAsync<User>(sql, new { K = kadiVeyaEmail });
    }

    public async Task<bool> KullaniciVeyaEmailVarMiAsync(string kadi, string email)
    {
        using var db = BaglantiAl();
        const string sql = "SELECT EXISTS(SELECT 1 FROM users WHERE username = @K OR email = @E);";
        return await db.ExecuteScalarAsync<bool>(sql, new { K = kadi, E = email });
    }

    public async Task<int> KullaniciKaydetAsync(string kadi, string email, string sifreHash, string rol = "USER")
    {
        using var db = BaglantiAl();
        const string sql = @"
            INSERT INTO users (username, email, password_hash, role, created_at)
            VALUES (@K, @E, @S, @R, CURRENT_TIMESTAMP)
            RETURNING user_id;";
        return await db.ExecuteScalarAsync<int>(sql, new { K = kadi, E = email, S = sifreHash, R = rol });
    }

    public async Task<IEnumerable<User>> TumKullanicilariGetirAsync()
    {
        using var db = BaglantiAl();
        return await db.QueryAsync<User>("SELECT user_id, username, email, role, created_at FROM users ORDER BY user_id ASC;");
    }

    public async Task RolGuncelleAsync(int userId, string yeniRol)
    {
        using var db = BaglantiAl();
        await db.ExecuteAsync("UPDATE users SET role = @R WHERE user_id = @Id;", new { Id = userId, R = yeniRol });
    }

    // ============================================================
    // 2. OYUNLAR VE YAMA YAYINLAMA (sp_update_game_patch)
    // ============================================================
    public async Task<IEnumerable<Game>> TumOyunlariGetirAsync()
    {
        using var db = BaglantiAl();
        return await db.QueryAsync<Game>("SELECT * FROM games ORDER BY title ASC;");
    }

    public async Task OyunEkleAsync(Game oyun)
    {
        using var db = BaglantiAl();
        const string sql = @"
            INSERT INTO games (title, studio, current_patch, release_year)
            VALUES (@Title, @Studio, @CurrentPatch, @ReleaseYear);";
        await db.ExecuteAsync(sql, oyun);
    }

    public async Task OyunGuncelleAsync(Game oyun)
    {
        using var db = BaglantiAl();
        // Yama kodu yalnızca sp_update_game_patch prosedürü üzerinden güncellenir.
        const string sql = @"
            UPDATE games
            SET title = @Title,
                studio = @Studio,
                release_year = @ReleaseYear
            WHERE game_id = @GameId;";
        await db.ExecuteAsync(sql, oyun);
    }

    public async Task OyunSilAsync(int gameId)
    {
        using var db = BaglantiAl();
        await db.ExecuteAsync("DELETE FROM games WHERE game_id = @Id;", new { Id = gameId });
    }

    // PL/pgSQL Stored Procedure Çağrısı
    public async Task YamaYayinlaProcedureAsync(int gameId, string yeniYama)
    {
        using var db = BaglantiAl();
        await db.ExecuteAsync("CALL sp_update_game_patch(@GameId, @YeniYama);", new { GameId = gameId, YeniYama = yeniYama });
    }

    // ============================================================
    // 3. MOD İŞLEMLERİ, ÇOKLU FİLTRELİ ARAMA VE İLİŞKİLER
    // ============================================================
    public async Task<IEnumerable<ModItem>> ModAraVeFiltreleAsync(string? aramaMetni, int? gameId, string? kategori, string? durum)
    {
        using var db = BaglantiAl();
        const string sql = @"
            SELECT m.mod_id, m.game_id, g.title AS game_title, m.author_id,
                   u.username AS author_name, m.name, m.category,
                   m.version_no, m.supported_patch, m.status, m.description
            FROM mods m
            JOIN games g ON g.game_id = m.game_id
            JOIN users u ON u.user_id = m.author_id
            WHERE (CAST(@Arama AS TEXT) IS NULL
               OR m.name ILIKE '%' || @Arama || '%'
               OR COALESCE(m.description, '') ILIKE '%' || @Arama || '%')
              AND (CAST(@GameId AS INT) IS NULL OR m.game_id = @GameId)
              AND (CAST(@Kat AS TEXT) IS NULL OR m.category = @Kat)
              AND (CAST(@Durum AS TEXT) IS NULL OR m.status = @Durum)
            ORDER BY g.title, m.name;";

        return await db.QueryAsync<ModItem>(sql, new
        {
            Arama = string.IsNullOrWhiteSpace(aramaMetni) ? null : aramaMetni.Trim(),
            GameId = gameId,
            Kat = string.IsNullOrWhiteSpace(kategori) ? null : kategori.Trim(),
            Durum = string.IsNullOrWhiteSpace(durum) ? null : durum.Trim()
        });
    }

    public async Task<IEnumerable<ModItem>> TumModlariOzetGetirAsync()
    {
        using var db = BaglantiAl();
        const string sql = @"
            SELECT m.mod_id, m.game_id, g.title AS game_title, m.name, m.category,
                   m.version_no, m.supported_patch, m.status, m.description
            FROM mods m
            JOIN games g ON g.game_id = m.game_id
            ORDER BY g.title, m.name;";
        return await db.QueryAsync<ModItem>(sql);
    }

    public async Task ModEkleAsync(ModItem mod)
    {
        using var db = BaglantiAl();
        const string sql = @"
            INSERT INTO mods (game_id, author_id, name, category, version_no, supported_patch, status, description)
            VALUES (@GameId, @AuthorId, @Name, @Category, @VersionNo, @SupportedPatch, @Status, @Description);";
        await db.ExecuteAsync(sql, mod);
    }

    public async Task ModGuncelleAsync(ModItem mod)
    {
        using var db = BaglantiAl();
        // Mevcut modun game_id değeri paket/ilişki bütünlüğünü bozmamak için değiştirilmez.
        const string sql = @"
            UPDATE mods
            SET name = @Name, category = @Category,
                version_no = @VersionNo, supported_patch = @SupportedPatch,
                status = @Status, description = @Description
            WHERE mod_id = @ModId;";
        await db.ExecuteAsync(sql, mod);
    }

    public async Task ModSilAsync(int modId)
    {
        using var db = BaglantiAl();
        var etkilenenPaketler = (await db.QueryAsync<int>(
            "SELECT DISTINCT pack_id FROM modpack_items WHERE mod_id = @Id;",
            new { Id = modId })).ToList();

        await db.ExecuteAsync("DELETE FROM mods WHERE mod_id = @Id;", new { Id = modId });

        foreach (var packId in etkilenenPaketler)
        {
            await PaketSagliginiYenileAsync(packId);
        }
    }

    public async Task<IEnumerable<ModItem>> OyunaAitModlariGetirAsync(int gameId)
    {
        using var db = BaglantiAl();
        return await db.QueryAsync<ModItem>("SELECT * FROM mods WHERE game_id = @Id ORDER BY name ASC;", new { Id = gameId });
    }

    // MOD İLİŞKİLERİ (Trigger 2: Döngü ve Çakışma Denetimi)
    public async Task<IEnumerable<ModRelation>> ModIliskileriniGetirAsync(int modId)
    {
        using var db = BaglantiAl();
        const string sql = @"
            SELECT r.*, m_src.name AS source_mod_name, m_tgt.name AS target_mod_name
            FROM mod_relations r
            JOIN mods m_src ON r.source_mod_id = m_src.mod_id
            JOIN mods m_tgt ON r.target_mod_id = m_tgt.mod_id
            WHERE r.source_mod_id = @Id OR r.target_mod_id = @Id
            ORDER BY r.relation_type, m_tgt.name;";
        return await db.QueryAsync<ModRelation>(sql, new { Id = modId });
    }

    public async Task IliskiEkleAsync(ModRelation iliski)
    {
        using var db = BaglantiAl();
        const string sql = @"
            INSERT INTO mod_relations (source_mod_id, target_mod_id, relation_type, note)
            VALUES (@SourceModId, @TargetModId, @RelationType, @Note);";
        await db.ExecuteAsync(sql, iliski);
    }

    public async Task IliskiGuncelleAsync(int kaynakModId, int hedefModId, string yeniTip, string? yeniNot)
    {
        using var db = BaglantiAl();
        const string sql = @"
            UPDATE mod_relations
            SET relation_type = @T, note = @N
            WHERE source_mod_id = @S AND target_mod_id = @H;";
        await db.ExecuteAsync(sql, new { S = kaynakModId, H = hedefModId, T = yeniTip, N = yeniNot });
    }

    public async Task IliskiSilAsync(int kaynakModId, int hedefModId)
    {
        using var db = BaglantiAl();
        await db.ExecuteAsync("DELETE FROM mod_relations WHERE source_mod_id = @S AND target_mod_id = @T;", new { S = kaynakModId, T = hedefModId });
    }

    // ============================================================
    // 4. PAKET YÖNETİMİ VE ANALİZ (fn_analyze_modpack)
    // ============================================================
    public async Task<IEnumerable<Modpack>> KullaniciPaketleriniGetirAsync(int userId)
    {
        using var db = BaglantiAl();
        const string sql = @"
            SELECT p.*, g.title AS game_title,
                   COUNT(DISTINCT pi.mod_id) AS mod_count,
                   COUNT(DISTINCT CASE WHEN pa.is_read = FALSE THEN pa.alert_no END) AS unread_alert_count
            FROM modpacks p
            JOIN games g ON p.game_id = g.game_id
            LEFT JOIN modpack_items pi ON p.pack_id = pi.pack_id
            LEFT JOIN pack_alerts pa ON p.pack_id = pa.pack_id
            WHERE p.user_id = @UserId
            GROUP BY p.pack_id, g.title
            ORDER BY p.created_at DESC;";
        return await db.QueryAsync<Modpack>(sql, new { UserId = userId });
    }

    public async Task<Modpack?> PaketBulAsync(int packId)
    {
        using var db = BaglantiAl();
        const string sql = @"
            SELECT p.*, g.title AS game_title, u.username AS owner_username
            FROM modpacks p
            JOIN games g ON p.game_id = g.game_id
            JOIN users u ON p.user_id = u.user_id
            WHERE p.pack_id = @Id;";
        return await db.QuerySingleOrDefaultAsync<Modpack>(sql, new { Id = packId });
    }

    public async Task<int> PaketOlusturAsync(Modpack paket)
    {
        using var db = BaglantiAl();
        const string sql = @"
            INSERT INTO modpacks (user_id, game_id, pack_name, health_status, created_at)
            VALUES (@UserId, @GameId, @PackName, 'HEALTHY', CURRENT_TIMESTAMP)
            RETURNING pack_id;";
        return await db.ExecuteScalarAsync<int>(sql, paket);
    }

    public async Task PaketGuncelleAsync(int packId, string yeniAd)
    {
        using var db = BaglantiAl();
        await db.ExecuteAsync("UPDATE modpacks SET pack_name = @Ad WHERE pack_id = @Id;", new { Id = packId, Ad = yeniAd });
    }

    public async Task PaketSilAsync(int packId)
    {
        using var db = BaglantiAl();
        await db.ExecuteAsync("DELETE FROM modpacks WHERE pack_id = @Id;", new { Id = packId });
    }

    public async Task PaketSagliginiYenileAsync(int packId)
    {
        using var db = BaglantiAl();
        const string sql = @"
            UPDATE modpacks
            SET health_status = CASE
                WHEN EXISTS(
                    SELECT 1 FROM modpack_items pi
                    JOIN mods m ON pi.mod_id = m.mod_id
                    WHERE pi.pack_id = @Id AND m.status = 'BROKEN'
                ) THEN 'BROKEN'
                WHEN EXISTS(
                    SELECT 1 FROM modpack_items pi
                    JOIN mods m ON pi.mod_id = m.mod_id
                    WHERE pi.pack_id = @Id AND m.status = 'OUTDATED'
                ) THEN 'WARNING'
                ELSE 'HEALTHY'
            END
            WHERE pack_id = @Id;";
        await db.ExecuteAsync(sql, new { Id = packId });
    }

    public async Task<IEnumerable<ModItem>> PakettekiModlariGetirAsync(int packId)
    {
        using var db = BaglantiAl();
        const string sql = @"
            SELECT m.*, pi.load_order
            FROM modpack_items pi
            JOIN mods m ON pi.mod_id = m.mod_id
            WHERE pi.pack_id = @Id
            ORDER BY pi.load_order ASC, m.name ASC;";
        return await db.QueryAsync<ModItem>(sql, new { Id = packId });
    }

    public async Task PaketeModEkleAsync(int packId, int modId, int sira = 1)
    {
        using var db = BaglantiAl();
        await db.ExecuteAsync("INSERT INTO modpack_items (pack_id, mod_id, load_order) VALUES (@P, @M, @L);", new { P = packId, M = modId, L = sira });
        await PaketSagliginiYenileAsync(packId);
    }

    public async Task PakettenModCikarAsync(int packId, int modId)
    {
        using var db = BaglantiAl();
        await db.ExecuteAsync("DELETE FROM modpack_items WHERE pack_id = @P AND mod_id = @M;", new { P = packId, M = modId });
        await PaketSagliginiYenileAsync(packId);
    }

    // PL/pgSQL Analiz Fonksiyonu Çağrısı (fn_analyze_modpack)
    public async Task<IEnumerable<AnalysisResult>> PaketiAnalizEtAsync(int packId)
    {
        using var db = BaglantiAl();
        return await db.QueryAsync<AnalysisResult>("SELECT * FROM fn_analyze_modpack(@Id);", new { Id = packId });
    }

    // ============================================================
    // 5. ZAYIF VARLIK UYARILARI (pack_alerts)
    // ============================================================
    public async Task<IEnumerable<PackAlert>> KullaniciUyarilariniGetirAsync(int userId)
    {
        using var db = BaglantiAl();
        const string sql = @"
            SELECT pa.*, p.pack_name
            FROM pack_alerts pa
            JOIN modpacks p ON pa.pack_id = p.pack_id
            WHERE p.user_id = @UserId
            ORDER BY pa.is_read ASC, pa.created_at DESC;";
        return await db.QueryAsync<PackAlert>(sql, new { UserId = userId });
    }

    public async Task<int> OkunmamisUyariSayisiAsync(int userId)
    {
        using var db = BaglantiAl();
        const string sql = @"
            SELECT COUNT(*)
            FROM pack_alerts pa
            JOIN modpacks p ON pa.pack_id = p.pack_id
            WHERE p.user_id = @UserId AND pa.is_read = FALSE;";
        return await db.ExecuteScalarAsync<int>(sql, new { UserId = userId });
    }

    public async Task<bool> UyariSahibiMiAsync(int packId, int userId)
    {
        using var db = BaglantiAl();
        const string sql = "SELECT EXISTS(SELECT 1 FROM modpacks WHERE pack_id = @PackId AND user_id = @UserId);";
        return await db.ExecuteScalarAsync<bool>(sql, new { PackId = packId, UserId = userId });
    }

    public async Task UyariyiOkunduYapAsync(int packId, int alertNo)
    {
        using var db = BaglantiAl();
        await db.ExecuteAsync("UPDATE pack_alerts SET is_read = TRUE WHERE pack_id = @P AND alert_no = @A;", new { P = packId, A = alertNo });
    }

    public async Task UyariSilAsync(int packId, int alertNo)
    {
        using var db = BaglantiAl();
        await db.ExecuteAsync("DELETE FROM pack_alerts WHERE pack_id = @P AND alert_no = @A;", new { P = packId, A = alertNo });
    }
}
