-- temizlik
DROP TABLE IF EXISTS pack_alerts CASCADE;
DROP TABLE IF EXISTS modpack_items CASCADE;
DROP TABLE IF EXISTS modpacks CASCADE;
DROP TABLE IF EXISTS mod_relations CASCADE;
DROP TABLE IF EXISTS mods CASCADE;
DROP TABLE IF EXISTS games CASCADE;
DROP TABLE IF EXISTS users CASCADE;

DROP FUNCTION IF EXISTS fn_trg_on_mod_status_change() CASCADE;
DROP FUNCTION IF EXISTS fn_trg_prevent_invalid_relation() CASCADE;
DROP FUNCTION IF EXISTS fn_trg_validate_pack_item_game() CASCADE;
DROP PROCEDURE IF EXISTS sp_update_game_patch(INT, VARCHAR) CASCADE;
DROP FUNCTION IF EXISTS fn_analyze_modpack(INT) CASCADE;

-- tablolar
CREATE TABLE users (
    user_id       SERIAL PRIMARY KEY,
    username      VARCHAR(40) UNIQUE NOT NULL,
    email         VARCHAR(100) UNIQUE NOT NULL,
    password_hash TEXT NOT NULL,
    role          VARCHAR(15) NOT NULL DEFAULT 'USER'
                  CHECK (role IN ('USER', 'DEVELOPER', 'ADMIN')),
    created_at    TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE games (
    game_id       SERIAL PRIMARY KEY,
    title         VARCHAR(100) UNIQUE NOT NULL,
    studio        VARCHAR(80) NOT NULL,
    current_patch VARCHAR(20) NOT NULL,
    release_year  INT CHECK (release_year BETWEEN 1990 AND 2035)
);

CREATE TABLE mods (
    mod_id          SERIAL PRIMARY KEY,
    game_id         INT NOT NULL REFERENCES games(game_id) ON DELETE CASCADE,
    author_id       INT NOT NULL REFERENCES users(user_id) ON DELETE RESTRICT,
    name            VARCHAR(100) NOT NULL,
    category        VARCHAR(30) NOT NULL
                    CHECK (category IN ('Grafik', 'Oynanis', 'Arayuz', 'Arac', 'Ses')),
    version_no      VARCHAR(20) NOT NULL,
    supported_patch VARCHAR(20) NOT NULL,
    status          VARCHAR(15) NOT NULL DEFAULT 'ACTIVE'
                    CHECK (status IN ('ACTIVE', 'OUTDATED', 'BROKEN')),
    description     TEXT,
    UNIQUE (game_id, name)
);

CREATE TABLE mod_relations (
    source_mod_id INT NOT NULL REFERENCES mods(mod_id) ON DELETE CASCADE,
    target_mod_id INT NOT NULL REFERENCES mods(mod_id) ON DELETE CASCADE,
    relation_type VARCHAR(15) NOT NULL
                  CHECK (relation_type IN ('REQUIRES', 'CONFLICTS')),
    note          VARCHAR(200),
    PRIMARY KEY (source_mod_id, target_mod_id),
    CHECK (source_mod_id <> target_mod_id)
);

CREATE TABLE modpacks (
    pack_id       SERIAL PRIMARY KEY,
    user_id       INT NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
    game_id       INT NOT NULL REFERENCES games(game_id) ON DELETE CASCADE,
    pack_name     VARCHAR(100) NOT NULL,
    health_status VARCHAR(15) NOT NULL DEFAULT 'HEALTHY'
                  CHECK (health_status IN ('HEALTHY', 'WARNING', 'BROKEN')),
    created_at    TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE modpack_items (
    pack_id    INT NOT NULL REFERENCES modpacks(pack_id) ON DELETE CASCADE,
    mod_id     INT NOT NULL REFERENCES mods(mod_id) ON DELETE CASCADE,
    load_order INT NOT NULL DEFAULT 1 CHECK (load_order >= 1),
    added_at   TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (pack_id, mod_id)
);

CREATE TABLE pack_alerts (
    pack_id    INT NOT NULL REFERENCES modpacks(pack_id) ON DELETE CASCADE,
    alert_no   INT NOT NULL,
    message    TEXT NOT NULL,
    is_read    BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (pack_id, alert_no)
);

-- indeksler
CREATE INDEX idx_mods_game_status ON mods (game_id, status);
CREATE INDEX idx_mods_name ON mods (name);
CREATE INDEX idx_modpacks_user_id ON modpacks (user_id);
CREATE INDEX idx_pack_alerts_unread ON pack_alerts (pack_id, is_read);

-- trigger 1
CREATE OR REPLACE FUNCTION fn_trg_on_mod_status_change()
RETURNS TRIGGER AS $$
DECLARE
    rec RECORD;
    v_has_broken BOOLEAN;
    v_has_outdated BOOLEAN;
    v_new_health VARCHAR(15);
    v_next_alert_no INT;
BEGIN
    IF OLD.status IS NOT DISTINCT FROM NEW.status THEN
        RETURN NEW;
    END IF;

    FOR rec IN
        SELECT DISTINCT p.pack_id, p.pack_name
        FROM modpacks p
        JOIN modpack_items pi ON p.pack_id = pi.pack_id
        WHERE pi.mod_id = NEW.mod_id
    LOOP
        SELECT
            EXISTS(
                SELECT 1
                FROM modpack_items pi2
                JOIN mods m2 ON pi2.mod_id = m2.mod_id
                WHERE pi2.pack_id = rec.pack_id AND m2.status = 'BROKEN'
            ),
            EXISTS(
                SELECT 1
                FROM modpack_items pi2
                JOIN mods m2 ON pi2.mod_id = m2.mod_id
                WHERE pi2.pack_id = rec.pack_id AND m2.status = 'OUTDATED'
            )
        INTO v_has_broken, v_has_outdated;

        IF v_has_broken THEN
            v_new_health := 'BROKEN';
        ELSIF v_has_outdated THEN
            v_new_health := 'WARNING';
        ELSE
            v_new_health := 'HEALTHY';
        END IF;

        UPDATE modpacks
        SET health_status = v_new_health
        WHERE pack_id = rec.pack_id;

        IF NEW.status IN ('OUTDATED', 'BROKEN') THEN
            SELECT COALESCE(MAX(alert_no), 0) + 1
            INTO v_next_alert_no
            FROM pack_alerts
            WHERE pack_id = rec.pack_id;

            INSERT INTO pack_alerts (pack_id, alert_no, message, is_read, created_at)
            VALUES (
                rec.pack_id,
                v_next_alert_no,
                'Paketinizdeki "' || NEW.name || '" modunun durumu "' || NEW.status || '" oldu. Paket sağlığı: ' || v_new_health,
                FALSE,
                CURRENT_TIMESTAMP
            );
        END IF;
    END LOOP;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_on_mod_status_change
AFTER UPDATE OF status ON mods
FOR EACH ROW
EXECUTE FUNCTION fn_trg_on_mod_status_change();

-- trigger 2
CREATE OR REPLACE FUNCTION fn_trg_prevent_invalid_relation()
RETURNS TRIGGER AS $$
DECLARE
    v_source_game INT;
    v_target_game INT;
    v_existing_rel VARCHAR(15);
    v_cycle_detected BOOLEAN;
BEGIN
    SELECT game_id INTO v_source_game FROM mods WHERE mod_id = NEW.source_mod_id;
    SELECT game_id INTO v_target_game FROM mods WHERE mod_id = NEW.target_mod_id;

    IF v_source_game IS NULL OR v_target_game IS NULL THEN
        RAISE EXCEPTION 'İlişkilendirilmek istenen mod sistemde bulunamadı!';
    END IF;

    IF v_source_game <> v_target_game THEN
        RAISE EXCEPTION 'Farklı oyunlara ait modlar arasında ilişki kurulamaz! (Kaynak Oyun ID: %, Hedef Oyun ID: %)',
            v_source_game, v_target_game;
    END IF;

    SELECT relation_type INTO v_existing_rel
    FROM mod_relations
    WHERE source_mod_id = NEW.target_mod_id AND target_mod_id = NEW.source_mod_id;

    IF v_existing_rel IS NOT NULL THEN
        IF NEW.relation_type = 'CONFLICTS' AND v_existing_rel = 'CONFLICTS' THEN
            RAISE EXCEPTION 'Bu iki mod arasında zaten çakışma (CONFLICTS) kuralı mevcuttur.';
        ELSIF (NEW.relation_type = 'REQUIRES' AND v_existing_rel = 'CONFLICTS') OR
              (NEW.relation_type = 'CONFLICTS' AND v_existing_rel = 'REQUIRES') THEN
            RAISE EXCEPTION 'İki mod arasında aynı anda hem zorunlu bağımlılık hem çakışma kuralı bulunamaz!';
        END IF;
    END IF;

    IF NEW.relation_type = 'REQUIRES' THEN
        WITH RECURSIVE dep_graph AS (
            SELECT r.target_mod_id
            FROM mod_relations r
            WHERE r.source_mod_id = NEW.target_mod_id
              AND r.relation_type = 'REQUIRES'
              AND (TG_OP <> 'UPDATE' OR NOT (r.source_mod_id = OLD.source_mod_id AND r.target_mod_id = OLD.target_mod_id))
            UNION
            SELECT r.target_mod_id
            FROM mod_relations r
            JOIN dep_graph d ON r.source_mod_id = d.target_mod_id
            WHERE r.relation_type = 'REQUIRES'
              AND (TG_OP <> 'UPDATE' OR NOT (r.source_mod_id = OLD.source_mod_id AND r.target_mod_id = OLD.target_mod_id))
        )
        SELECT EXISTS(
            SELECT 1 FROM dep_graph WHERE target_mod_id = NEW.source_mod_id
        ) INTO v_cycle_detected;

        IF v_cycle_detected THEN
            RAISE EXCEPTION 'Döngüsel bağımlılık tespit edildi! Bu kural eklenirse sistemde bir kısırdöngü (A -> B -> ... -> A) oluşacaktır.';
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_prevent_invalid_relation
BEFORE INSERT OR UPDATE ON mod_relations
FOR EACH ROW
EXECUTE FUNCTION fn_trg_prevent_invalid_relation();

-- trigger 3
CREATE OR REPLACE FUNCTION fn_trg_validate_pack_item_game()
RETURNS TRIGGER AS $$
DECLARE
    v_pack_game INT;
    v_mod_game INT;
BEGIN
    SELECT game_id INTO v_pack_game FROM modpacks WHERE pack_id = NEW.pack_id;
    SELECT game_id INTO v_mod_game FROM mods WHERE mod_id = NEW.mod_id;

    IF v_pack_game IS NULL OR v_mod_game IS NULL THEN
        RAISE EXCEPTION 'Mod veya mod paketi bulunamadı!';
    END IF;

    IF v_pack_game <> v_mod_game THEN
        RAISE EXCEPTION 'Veri bütünlüğü hatası: Eklenmek istenen mod, paketin ait olduğu oyuna ait değildir!';
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_validate_pack_item_game
BEFORE INSERT OR UPDATE ON modpack_items
FOR EACH ROW
EXECUTE FUNCTION fn_trg_validate_pack_item_game();

-- procedure
CREATE OR REPLACE PROCEDURE sp_update_game_patch(
    p_game_id INT,
    p_new_patch VARCHAR(20)
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_clean_patch VARCHAR(20);
BEGIN
    v_clean_patch := TRIM(COALESCE(p_new_patch, ''));
    IF v_clean_patch = '' THEN
        RAISE EXCEPTION 'Yeni yama kodu boş olamaz!';
    END IF;

    UPDATE games
    SET current_patch = v_clean_patch
    WHERE game_id = p_game_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Güncellenmek istenen oyun (ID: %) bulunamadı!', p_game_id;
    END IF;

    UPDATE mods
    SET status = 'OUTDATED'
    WHERE game_id = p_game_id
      AND supported_patch <> v_clean_patch
      AND status = 'ACTIVE';
END;
$$;

-- fonksiyon
CREATE OR REPLACE FUNCTION fn_analyze_modpack(p_pack_id INT)
RETURNS TABLE (
    issue_type VARCHAR(25),
    severity VARCHAR(10),
    mod_name VARCHAR(100),
    detail TEXT
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_pack_game_id INT;
    v_current_patch VARCHAR(20);
BEGIN
    SELECT p.game_id, g.current_patch
    INTO v_pack_game_id, v_current_patch
    FROM modpacks p
    JOIN games g ON p.game_id = g.game_id
    WHERE p.pack_id = p_pack_id;

    IF v_pack_game_id IS NULL THEN
        RETURN;
    END IF;

    RETURN QUERY
    SELECT
        'MISSING_DEP'::VARCHAR(25),
        'CRITICAL'::VARCHAR(10),
        m_src.name,
        ('Zorunlu bağımlılık eksik: "' || m_tgt.name || '" (v' || m_tgt.version_no || ') modunun pakete eklenmesi şarttır.')::TEXT
    FROM modpack_items pi
    JOIN mods m_src ON pi.mod_id = m_src.mod_id
    JOIN mod_relations r ON r.source_mod_id = m_src.mod_id AND r.relation_type = 'REQUIRES'
    JOIN mods m_tgt ON r.target_mod_id = m_tgt.mod_id
    WHERE pi.pack_id = p_pack_id
      AND NOT EXISTS (
          SELECT 1
          FROM modpack_items pi_sub
          WHERE pi_sub.pack_id = p_pack_id AND pi_sub.mod_id = r.target_mod_id
      );

    RETURN QUERY
    SELECT
        'CONFLICT'::VARCHAR(25),
        'DANGER'::VARCHAR(10),
        m1.name,
        ('"' || m1.name || '" ile "' || m2.name || '" modları aynı oyun kaynaklarını değiştirdiği için çakışmaktadır! Biri paketten çıkarılmalıdır.')::TEXT
    FROM modpack_items pi1
    JOIN modpack_items pi2 ON pi1.pack_id = pi2.pack_id AND pi1.mod_id < pi2.mod_id
    JOIN mods m1 ON pi1.mod_id = m1.mod_id
    JOIN mods m2 ON pi2.mod_id = m2.mod_id
    JOIN mod_relations r ON
        (r.source_mod_id = pi1.mod_id AND r.target_mod_id = pi2.mod_id AND r.relation_type = 'CONFLICTS')
        OR
        (r.source_mod_id = pi2.mod_id AND r.target_mod_id = pi1.mod_id AND r.relation_type = 'CONFLICTS')
    WHERE pi1.pack_id = p_pack_id;

    RETURN QUERY
    SELECT
        'OUTDATED_OR_BROKEN'::VARCHAR(25),
        (CASE WHEN m.status = 'BROKEN' THEN 'CRITICAL' ELSE 'WARNING' END)::VARCHAR(10),
        m.name,
        (CASE
            WHEN m.status = 'BROKEN' THEN 'Mod geliştiricisi tarafından BOZUK (BROKEN) olarak işaretlenmiştir.'
            WHEN m.status = 'OUTDATED' THEN 'Mod güncel oyun yamasıyla (v' || v_current_patch || ') uyumsuz kalmıştır (Desteklenen yama: v' || m.supported_patch || ').'
            ELSE 'Modun desteklediği yama (v' || m.supported_patch || ') oyunun güncel yamasıyla (v' || v_current_patch || ') eşleşmiyor.'
         END)::TEXT
    FROM modpack_items pi
    JOIN mods m ON pi.mod_id = m.mod_id
    WHERE pi.pack_id = p_pack_id
      AND (m.status IN ('OUTDATED', 'BROKEN') OR m.supported_patch <> v_current_patch);
END;
$$;
