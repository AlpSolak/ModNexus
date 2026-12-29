-- temizlik
TRUNCATE TABLE pack_alerts, modpack_items, modpacks, mod_relations, mods, games, users
RESTART IDENTITY CASCADE;

-- kullanicilar
INSERT INTO users (user_id, username, email, password_hash, role, created_at) VALUES
(1, 'admin',     'admin@modnexus.org',     '$2a$11$SV8a6IKcNufdYyPOtPWTI.4OuU51UF/3htYh5bTQ7yJD5obo4hx..', 'ADMIN',     CURRENT_TIMESTAMP),
(2, 'developer', 'developer@modnexus.org', '$2a$11$bTjGNPUbgUrj0ypoM3YO4OH.Ed9muNQyO1E9oEXfx/glgQwflvj16', 'DEVELOPER', CURRENT_TIMESTAMP),
(3, 'user',      'user@modnexus.org',      '$2a$11$6mBp3pufwJMjAlhA.imxYuhL2yki/PH6sNNCWRjesGjF.gBCUqc16', 'USER',      CURRENT_TIMESTAMP);

-- oyunlar
INSERT INTO games (game_id, title, studio, current_patch, release_year) VALUES
(1, 'The Witcher 3: Wild Hunt',                   'CD Projekt Red',        '4.04',     2015),
(2, 'The Elder Scrolls V: Skyrim Special Edition', 'Bethesda Game Studios', '1.6.1170', 2016),
(3, 'Cyberpunk 2077',                             'CD Projekt Red',        '2.12',     2020),
(4, 'Baldur''s Gate 3',                           'Larian Studios',        '4.1.1',    2023);

-- modlar
INSERT INTO mods (mod_id, game_id, author_id, name, category, version_no, supported_patch, status, description) VALUES
(1, 1, 2, 'HD Reworked Project',       'Grafik',  '12.0', '4.04', 'ACTIVE',   'Tüm çevre ve karakter kaplamalarını yüksek çözünürlüklü 4K kalitesine yükseltir.'),
(2, 1, 2, 'Friendly HUD',              'Arayuz',  '2.1',  '4.04', 'ACTIVE',   'Kullanıcı arayüzünü dinamik pusula ve özelleştirilebilir 3D işaretçilerle geliştirir.'),
(3, 1, 2, 'Fast Travel From Anywhere', 'Oynanis', '1.32', '4.04', 'ACTIVE',   'Yol tabelası aramadan haritanın herhangi bir noktasından hızlı seyahat sağlar.'),
(4, 1, 2, 'Auto Apply Oils',           'Oynanis', '1.0',  '4.01', 'OUTDATED', 'Düşman türüne göre kılıç yağlarını otomatik uygular (eski 4.01 yaması için).');

INSERT INTO mods (mod_id, game_id, author_id, name, category, version_no, supported_patch, status, description) VALUES
(5, 2, 2, 'Skyrim Script Extender (SKSE64)',  'Arac',   '2.2.6', '1.6.1170', 'ACTIVE', 'Gelişmiş modların ve arayüz eklentilerinin çalışması için temel script motoru.'),
(6, 2, 2, 'SkyUI',                            'Arayuz', '5.2',   '1.6.1170', 'ACTIVE', 'Bilgisayar kullanıcıları için arama ve sıralama özellikli gelişmiş envanter menüsü.'),
(7, 2, 2, 'Enhanced Lights and FX (ELFX)',    'Grafik', '3.06',  '1.6.1170', 'ACTIVE', 'İç ve dış mekan aydınlatmalarını gerçekçi dinamik gölgelerle yeniler.'),
(8, 2, 2, 'Realistic Lighting Overhaul (RLO)','Grafik', '5.0.4', '1.6.1170', 'ACTIVE', 'Hücre bazlı ışıklandırma düzenlemesi (ELFX ile aynı hücreleri değiştirdiği için çakışır).'),
(9, 2, 2, 'Immersive Sounds Compendium',      'Ses',    '3.0',   '1.6.1170', 'ACTIVE', 'Silah, büyü, zırh ve ortam ses efektlerini yüksek kaliteli kayıtlarla değiştirir.');

INSERT INTO mods (mod_id, game_id, author_id, name, category, version_no, supported_patch, status, description) VALUES
(10, 3, 2, 'Cyber Engine Tweaks (CET)', 'Arac',    '1.32', '2.12', 'ACTIVE', 'Konsol komutları, Lua script altyapısı ve performans düzeltmeleri sağlar.'),
(11, 3, 2, 'Native Settings UI',        'Arayuz',  '1.96', '2.12', 'ACTIVE', 'Modların oyun ana menüsünde kendi ayar sekmelerini göstermesini sağlar.'),
(12, 3, 2, 'RadioExt',                  'Ses',     '2.3',  '2.12', 'ACTIVE', 'Araç içi radyo kanallarına özel ses akışı ve MP3 istasyonları ekler.'),
(13, 3, 2, 'Vehicle Combat Overhaul',   'Oynanis', '0.8',  '2.01', 'BROKEN', 'Araç içi çatışma mekanikleri (2.12 yamasıyla uyumsuz olduğu için bozuk işaretlendi).');

INSERT INTO mods (mod_id, game_id, author_id, name, category, version_no, supported_patch, status, description) VALUES
(14, 4, 2, 'Norbyte Script Extender', 'Arac',    '18.0', '4.1.1', 'ACTIVE', 'Oyun içi Lua betiklerini ve gelişmiş büyü mekaniklerini çalıştıran temel eklenti.'),
(15, 4, 2, 'ImprovedUI',              'Arayuz',  '3.18', '4.1.1', 'ACTIVE', 'Karakter oluşturma ve envanter ekranlarındaki arayüz sınırlarını genişletir.'),
(16, 4, 2, '5e Spells',               'Oynanis', '1.25', '4.1.1', 'ACTIVE', 'D&D 5. Edisyon kural kitabındaki eksik büyüleri oyuna ekler.'),
(17, 4, 2, 'Party Limit Begone',      'Oynanis', '2.1',  '4.1.1', 'ACTIVE', 'Grup üye sınırını 4 kişiden 16 kişiye çıkarır.'),
(18, 4, 2, 'Alternate Party XP',      'Oynanis', '1.1',  '4.1.1', 'ACTIVE', 'Parti deneyim puanı paylaşımını değiştirir (Party Limit Begone ile çakışır).');

-- iliskiler
INSERT INTO mod_relations (source_mod_id, target_mod_id, relation_type, note) VALUES
(6,  5,  'REQUIRES',  'SkyUI menülerinin çalışması için SKSE64 script motoru zorunludur.'),
(7,  8,  'CONFLICTS', 'ELFX ve RLO aynı mekan aydınlatma verilerini değiştirdiği için çakışır.'),
(11, 10, 'REQUIRES',  'Native Settings UI arayüz kancaları için Cyber Engine Tweaks gerektirir.'),
(12, 11, 'REQUIRES',  'RadioExt kanal ayarları için Native Settings UI menüsüne ihtiyaç duyar.'),
(15, 14, 'REQUIRES',  'ImprovedUI bileşenleri Norbyte Script Extender altyapısını kullanır.'),
(16, 14, 'REQUIRES',  '5e Spells büyü betikleri Norbyte Script Extender olmadan çalışmaz.'),
(17, 18, 'CONFLICTS', 'Her iki mod da aynı parti yönetim tablosunu değiştirdiği için çakışır.');

-- paketler
INSERT INTO modpacks (pack_id, user_id, game_id, pack_name, health_status, created_at) VALUES
(1, 3, 2, 'Skyrim SE Görsel & Arayüz Koleksiyonu', 'HEALTHY', CURRENT_TIMESTAMP),
(2, 3, 1, 'Witcher 3 Next-Gen Stabil Paket',       'HEALTHY', CURRENT_TIMESTAMP),
(3, 3, 3, 'Night City Yenileme Paketi',            'BROKEN',  CURRENT_TIMESTAMP),
(4, 3, 4, 'BG3 Genişletilmiş Parti & Büyü Paketi', 'HEALTHY', CURRENT_TIMESTAMP),
(5, 2, 1, 'Witcher 3 Oynanış Revizyonu',           'WARNING', CURRENT_TIMESTAMP),
(6, 1, 3, 'Cyberpunk 2077 Temel Altyapı',          'HEALTHY', CURRENT_TIMESTAMP);

-- paket icerigi
INSERT INTO modpack_items (pack_id, mod_id, load_order) VALUES
(1, 6, 1),
(1, 7, 2),
(1, 8, 3),
(1, 9, 4);

INSERT INTO modpack_items (pack_id, mod_id, load_order) VALUES
(2, 1, 1),
(2, 2, 2),
(2, 3, 3);

INSERT INTO modpack_items (pack_id, mod_id, load_order) VALUES
(3, 10, 1),
(3, 12, 2),
(3, 13, 3);

INSERT INTO modpack_items (pack_id, mod_id, load_order) VALUES
(4, 15, 1),
(4, 16, 2),
(4, 17, 3),
(4, 18, 4);

INSERT INTO modpack_items (pack_id, mod_id, load_order) VALUES
(5, 1, 1),
(5, 4, 2);

INSERT INTO modpack_items (pack_id, mod_id, load_order) VALUES
(6, 10, 1),
(6, 11, 2),
(6, 12, 3);

-- uyarilar
INSERT INTO pack_alerts (pack_id, alert_no, message, is_read, created_at) VALUES
(3, 1, 'Paketinizdeki "Vehicle Combat Overhaul" modunun durumu "BROKEN" oldu. Paket sağlığı: BROKEN', FALSE, CURRENT_TIMESTAMP),
(5, 1, 'Paketinizdeki "Auto Apply Oils" modunun durumu "OUTDATED" oldu. Paket sağlığı: WARNING', FALSE, CURRENT_TIMESTAMP);

-- sekanslar
SELECT setval('users_user_id_seq',    (SELECT COALESCE(MAX(user_id), 1) FROM users));
SELECT setval('games_game_id_seq',    (SELECT COALESCE(MAX(game_id), 1) FROM games));
SELECT setval('mods_mod_id_seq',      (SELECT COALESCE(MAX(mod_id),  1) FROM mods));
SELECT setval('modpacks_pack_id_seq', (SELECT COALESCE(MAX(pack_id), 1) FROM modpacks));
