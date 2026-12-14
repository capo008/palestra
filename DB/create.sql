-- =========================================
-- SCHEMA DATABASE PALESTRA - MYSQL 8.0+
-- =========================================

CREATE TABLE sala (
    id_sala INTEGER AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(50) NOT NULL UNIQUE,
    capienza INTEGER NOT NULL CHECK (capienza > 0)
) ENGINE=InnoDB;

CREATE TABLE istruttore (
    id_istruttore INTEGER AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(50) NOT NULL,
    cognome VARCHAR(50) NOT NULL
) ENGINE=InnoDB;

CREATE TABLE corso (
    id_corso INTEGER AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(50) NOT NULL UNIQUE
) ENGINE=InnoDB;

CREATE TABLE lezione (
    id_lezione INTEGER AUTO_INCREMENT PRIMARY KEY,
    id_corso INTEGER NOT NULL,
    id_sala INTEGER NOT NULL,
    id_istruttore INTEGER NOT NULL,
    giorno_settimana SMALLINT NOT NULL
        CHECK (giorno_settimana BETWEEN 1 AND 7),   -- 1 = lunedì ... 7 = domenica
    ora_inizio TIME NOT NULL,

    CONSTRAINT fk_lezione_corso
        FOREIGN KEY (id_corso) REFERENCES corso (id_corso)
        ON UPDATE CASCADE ON DELETE RESTRICT,

    CONSTRAINT fk_lezione_sala
        FOREIGN KEY (id_sala) REFERENCES sala (id_sala)
        ON UPDATE CASCADE ON DELETE RESTRICT,

    CONSTRAINT fk_lezione_istruttore
        FOREIGN KEY (id_istruttore) REFERENCES istruttore (id_istruttore)
        ON UPDATE CASCADE ON DELETE RESTRICT,

    UNIQUE (id_sala, giorno_settimana, ora_inizio),
    -- un istruttore non può fare due lezioni nello stesso momento
    UNIQUE (id_istruttore, giorno_settimana, ora_inizio)
) ENGINE=InnoDB;

CREATE TABLE iscritto (
    id_iscritto INTEGER AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(50) NOT NULL,
    cognome VARCHAR(50) NOT NULL,
    email VARCHAR(100) NOT NULL UNIQUE
) ENGINE=InnoDB;

CREATE TABLE abbonamento (
    id_abbonamento INTEGER AUTO_INCREMENT PRIMARY KEY,
    id_iscritto INTEGER NOT NULL,
    tipo VARCHAR(12) NOT NULL
        CHECK (tipo IN ('mensile', 'trimestrale', 'annuale')),
    data_inizio DATE NOT NULL,
    data_fine DATE NOT NULL,

    CONSTRAINT fk_abbonamento_iscritto
        FOREIGN KEY (id_iscritto) REFERENCES iscritto (id_iscritto)
        ON UPDATE CASCADE ON DELETE CASCADE,

    CHECK (data_fine > data_inizio)
) ENGINE=InnoDB;

CREATE TABLE prenotazione (
    id_prenotazione INTEGER AUTO_INCREMENT PRIMARY KEY,
    id_iscritto INTEGER NOT NULL,
    id_lezione INTEGER NOT NULL,
    data_lezione DATE NOT NULL,
    data_prenotazione TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    stato VARCHAR(10) NOT NULL DEFAULT 'attiva'
        CHECK (stato IN ('attiva', 'annullata')),
    presente BOOLEAN,
    data_disdetta TIMESTAMP NULL,

    prenotazione_attiva TINYINT
        GENERATED ALWAYS AS (
            CASE WHEN stato = 'attiva' THEN 1 ELSE NULL END
        ) STORED,

    CONSTRAINT fk_prenotazione_iscritto
        FOREIGN KEY (id_iscritto) REFERENCES iscritto (id_iscritto)
        ON UPDATE CASCADE ON DELETE CASCADE,

    -- eliminando una lezione si eliminano in cascata le sue prenotazioni
    -- (il trigger trg_lezione_bd blocca la delete se ci sono prenotazioni attive future)
    CONSTRAINT fk_prenotazione_lezione
        FOREIGN KEY (id_lezione) REFERENCES lezione (id_lezione)
        ON UPDATE CASCADE ON DELETE CASCADE,

    CHECK (
        (stato = 'annullata' AND data_disdetta IS NOT NULL)
        OR
        (stato = 'attiva' AND data_disdetta IS NULL)
    ),

    CHECK (presente IS NULL OR stato = 'attiva'),

    UNIQUE (id_iscritto, id_lezione, data_lezione, prenotazione_attiva),

    INDEX idx_prenotazione_lezione_data (id_lezione, data_lezione, stato)
) ENGINE=InnoDB;


-- =========================================
-- TRIGGER
-- =========================================
DELIMITER $$

-- ---------- ABBONAMENTO: niente periodi sovrapposti ----------
CREATE TRIGGER trg_abbonamento_bi
BEFORE INSERT ON abbonamento
FOR EACH ROW
BEGIN
    IF EXISTS (SELECT 1 FROM abbonamento
               WHERE id_iscritto = NEW.id_iscritto
                 AND data_inizio <= NEW.data_fine
                 AND data_fine   >= NEW.data_inizio) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Esiste già un abbonamento che si sovrappone a questo periodo';
    END IF;
END$$

CREATE TRIGGER trg_abbonamento_bu
BEFORE UPDATE ON abbonamento
FOR EACH ROW
BEGIN
    IF NEW.id_iscritto <> OLD.id_iscritto THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Non si può cambiare l''intestatario di un abbonamento';
    END IF;

    IF EXISTS (SELECT 1 FROM abbonamento
               WHERE id_iscritto = NEW.id_iscritto
                 AND id_abbonamento <> NEW.id_abbonamento
                 AND data_inizio <= NEW.data_fine
                 AND data_fine   >= NEW.data_inizio) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Esiste già un abbonamento che si sovrappone a questo periodo';
    END IF;
END$$


-- ---------- ABBONAMENTO: non si elimina se copre prenotazioni attive future ----------
CREATE TRIGGER trg_abbonamento_bd
BEFORE DELETE ON abbonamento
FOR EACH ROW
BEGIN
    -- Il controllo vale solo se l'iscritto esiste ancora: quando è l'iscritto
    -- a essere eliminato (cascade), abbonamenti e prenotazioni vanno via insieme.
    IF EXISTS (SELECT 1 FROM iscritto WHERE id_iscritto = OLD.id_iscritto)
       AND EXISTS (SELECT 1
                     FROM prenotazione p
                     JOIN lezione l ON l.id_lezione = p.id_lezione
                    WHERE p.id_iscritto = OLD.id_iscritto
                      AND p.stato = 'attiva'
                      AND p.data_lezione BETWEEN OLD.data_inizio AND OLD.data_fine
                      AND TIMESTAMP(p.data_lezione, l.ora_inizio) > NOW()) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Impossibile eliminare l''abbonamento: l''iscritto ha prenotazioni attive future coperte da questo abbonamento. Elimina prima le prenotazioni';
    END IF;
END$$


-- ---------- PRENOTAZIONE: inserimento ----------
CREATE TRIGGER trg_prenotazione_bi
BEFORE INSERT ON prenotazione
FOR EACH ROW
BEGIN
    DECLARE v_giorno   SMALLINT;
    DECLARE v_ora      TIME;
    DECLARE v_capienza INTEGER;
    DECLARE v_occupati INTEGER;

    IF NEW.stato = 'attiva' THEN

        -- Blocco la riga della lezione: serializza le prenotazioni concorrenti
        -- sulla stessa lezione ed evita l'overbooking
        SELECT l.giorno_settimana, l.ora_inizio, s.capienza
          INTO v_giorno, v_ora, v_capienza
          FROM lezione l
          JOIN sala s ON s.id_sala = l.id_sala
         WHERE l.id_lezione = NEW.id_lezione
         FOR UPDATE;

        -- La data deve cadere nel giorno della settimana della lezione
        -- (WEEKDAY: lunedì = 0, quindi +1)
        IF WEEKDAY(NEW.data_lezione) + 1 <> v_giorno THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'La data non corrisponde al giorno della lezione';
        END IF;

        -- Non si prenota una lezione già iniziata
        IF TIMESTAMP(NEW.data_lezione, v_ora) <= NOW() THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'La lezione è già iniziata o passata';
        END IF;

        -- Abbonamento valido alla data della lezione
        IF NOT EXISTS (SELECT 1 FROM abbonamento
                       WHERE id_iscritto = NEW.id_iscritto
                         AND NEW.data_lezione BETWEEN data_inizio AND data_fine) THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'Abbonamento non valido per la data della lezione';
        END IF;

        -- Posti disponibili
        SELECT COUNT(*) INTO v_occupati
          FROM prenotazione
         WHERE id_lezione = NEW.id_lezione
           AND data_lezione = NEW.data_lezione
           AND stato = 'attiva';

        IF v_occupati >= v_capienza THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'Lezione al completo';
        END IF;
    END IF;
END$$


-- ---------- PRENOTAZIONE: modifica (disdetta / presenza) ----------
CREATE TRIGGER trg_prenotazione_bu
BEFORE UPDATE ON prenotazione
FOR EACH ROW
BEGIN
    DECLARE v_ora TIME;

    -- Campi immutabili: per cambiare lezione si disdice e si ripronota
    IF NEW.id_iscritto  <> OLD.id_iscritto
       OR NEW.id_lezione <> OLD.id_lezione
       OR NEW.data_lezione <> OLD.data_lezione THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Iscritto, lezione e data non sono modificabili';
    END IF;

    -- Una disdetta è definitiva
    IF OLD.stato = 'annullata' AND NEW.stato = 'attiva' THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Una prenotazione annullata non può essere riattivata';
    END IF;

    SELECT ora_inizio INTO v_ora FROM lezione WHERE id_lezione = NEW.id_lezione;

    -- Disdetta: solo prima dell'inizio, data_disdetta compilata in automatico
    IF OLD.stato = 'attiva' AND NEW.stato = 'annullata' THEN
        IF TIMESTAMP(NEW.data_lezione, v_ora) <= NOW() THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'Impossibile disdire una lezione già iniziata';
        END IF;
        IF NEW.data_disdetta IS NULL THEN
            SET NEW.data_disdetta = CURRENT_TIMESTAMP;
        END IF;
        SET NEW.presente = NULL;
    END IF;

    -- Presenza: non si segna prima del giorno della lezione
    IF NEW.presente IS NOT NULL AND NEW.data_lezione > CURDATE() THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Non si può registrare la presenza per una lezione futura';
    END IF;
END$$


-- ---------- SALA: non ridurre la capienza sotto le prenotazioni esistenti ----------
CREATE TRIGGER trg_sala_bu
BEFORE UPDATE ON sala
FOR EACH ROW
BEGIN
    IF NEW.capienza < OLD.capienza THEN
        IF EXISTS (SELECT 1
                     FROM prenotazione p
                     JOIN lezione l ON l.id_lezione = p.id_lezione
                    WHERE l.id_sala = NEW.id_sala
                      AND p.stato = 'attiva'
                      AND p.data_lezione >= CURDATE()
                    GROUP BY p.id_lezione, p.data_lezione
                   HAVING COUNT(*) > NEW.capienza) THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'Capienza inferiore alle prenotazioni già presenti';
        END IF;
    END IF;
END$$

-- ---------- LEZIONE: non si elimina se ha prenotazioni attive future ----------
-- Le prenotazioni passate o annullate vengono eliminate in cascata (FK).
CREATE TRIGGER trg_lezione_bd
BEFORE DELETE ON lezione
FOR EACH ROW
BEGIN
    IF EXISTS (SELECT 1
                 FROM prenotazione
                WHERE id_lezione = OLD.id_lezione
                  AND stato = 'attiva'
                  AND TIMESTAMP(data_lezione, OLD.ora_inizio) > NOW()) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Impossibile eliminare la lezione: ci sono prenotazioni attive per lezioni future. Elimina prima le prenotazioni';
    END IF;
END$$


DELIMITER ;
