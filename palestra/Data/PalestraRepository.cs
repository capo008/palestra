using System.Data;
using Dapper;
using palestra.Models;

namespace palestra.Data;

public class PalestraRepository
{
    private readonly IDbConnectionFactory _db;

    public PalestraRepository(IDbConnectionFactory db) => _db = db;

    private const string LastId = "SELECT LAST_INSERT_ID();";

    // ------------------------------------------------------------------
    // Liste per le tendine dei form
    // ------------------------------------------------------------------
    public Task<List<Opzione>> GetIscrittiAsync() => ListaAsync(
        "SELECT id_iscritto AS Id, CONCAT(cognome, ' ', nome, ' (', email, ')') AS Testo FROM iscritto ORDER BY cognome, nome");

    public Task<List<Opzione>> GetCorsiAsync() => ListaAsync(
        "SELECT id_corso AS Id, nome AS Testo FROM corso ORDER BY nome");

    public Task<List<Opzione>> GetSaleAsync() => ListaAsync(
        "SELECT id_sala AS Id, CONCAT(nome, ' (', capienza, ' posti)') AS Testo FROM sala ORDER BY nome");

    public Task<List<Opzione>> GetIstruttoriAsync() => ListaAsync(
        "SELECT id_istruttore AS Id, CONCAT(cognome, ' ', nome) AS Testo FROM istruttore ORDER BY cognome, nome");

    public Task<List<Opzione>> GetLezioniAsync() => ListaAsync(@"
        SELECT l.id_lezione AS Id,
               CONCAT(c.nome, ' - ',
                      ELT(l.giorno_settimana, 'Lun', 'Mar', 'Mer', 'Gio', 'Ven', 'Sab', 'Dom'), ' ',
                      TIME_FORMAT(l.ora_inizio, '%H:%i'), ' - ',
                      s.nome, ' (', i.cognome, ')') AS Testo
        FROM lezione l
        JOIN corso c       ON c.id_corso = l.id_corso
        JOIN sala s        ON s.id_sala = l.id_sala
        JOIN istruttore i  ON i.id_istruttore = l.id_istruttore
        ORDER BY l.giorno_settimana, l.ora_inizio, c.nome");

    public Task<List<IscrittoListItem>> GetIscrittiListAsync() => QueryListAsync<IscrittoListItem>(@"
        SELECT id_iscritto AS Id, nome AS Nome, cognome AS Cognome, email AS Email
        FROM iscritto
        ORDER BY cognome, nome");

    public Task<List<CorsoListItem>> GetCorsiListAsync() => QueryListAsync<CorsoListItem>(@"
        SELECT id_corso AS Id, nome AS Nome
        FROM corso
        ORDER BY nome");

    public Task<List<SalaListItem>> GetSaleListAsync() => QueryListAsync<SalaListItem>(@"
        SELECT id_sala AS Id, nome AS Nome, capienza AS Capienza
        FROM sala
        ORDER BY nome");

    public Task<List<IstruttoreListItem>> GetIstruttoriListAsync() => QueryListAsync<IstruttoreListItem>(@"
        SELECT id_istruttore AS Id, nome AS Nome, cognome AS Cognome
        FROM istruttore
        ORDER BY cognome, nome");

    public Task<List<LezioneListItem>> GetLezioniListAsync() => QueryListAsync<LezioneListItem>(@"
        SELECT l.id_lezione AS Id,
               c.nome AS Corso,
               s.nome AS Sala,
               CONCAT(i.nome, ' ', i.cognome) AS Istruttore,
               ELT(l.giorno_settimana, 'Lunedì', 'Martedì', 'Mercoledì', 'Giovedì', 'Venerdì', 'Sabato', 'Domenica') AS Giorno,
               l.ora_inizio AS OraInizio
        FROM lezione l
        JOIN corso c ON c.id_corso = l.id_corso
        JOIN sala s ON s.id_sala = l.id_sala
        JOIN istruttore i ON i.id_istruttore = l.id_istruttore
        ORDER BY l.giorno_settimana, l.ora_inizio, c.nome");

    public Task<List<AbbonamentoListItem>> GetAbbonamentiListAsync() => QueryListAsync<AbbonamentoListItem>(@"
        SELECT a.id_abbonamento AS Id,
               CONCAT(i.nome, ' ', i.cognome) AS Iscritto,
               a.tipo AS Tipo,
               a.data_inizio AS DataInizio,
               a.data_fine AS DataFine
        FROM abbonamento a
        JOIN iscritto i ON i.id_iscritto = a.id_iscritto
        ORDER BY a.data_inizio DESC, i.cognome, i.nome");

    public Task<List<PrenotazioneListItem>> GetPrenotazioniListAsync() => QueryListAsync<PrenotazioneListItem>(@"
        SELECT p.id_prenotazione AS Id,
               CONCAT(i.nome, ' ', i.cognome) AS Iscritto,
               c.nome AS Corso,
               p.data_lezione AS DataLezione,
               p.stato AS Stato,
               p.presente AS Presente
        FROM prenotazione p
        JOIN iscritto i ON i.id_iscritto = p.id_iscritto
        JOIN lezione l ON l.id_lezione = p.id_lezione
        JOIN corso c ON c.id_corso = l.id_corso
        ORDER BY p.data_lezione DESC, p.id_prenotazione DESC");

    // ------------------------------------------------------------------
    // Check-in, disdette e statistiche (i controlli su date e stato
    // sono nel trigger trg_prenotazione_bu)
    // ------------------------------------------------------------------
    public async Task<List<CheckInItem>> GetCheckInAsync(DateTime data)
    {
        await using var c = await _db.OpenAsync();
        return (await c.QueryAsync<CheckInItem>(@"
            SELECT p.id_prenotazione AS Id,
                   CONCAT(i.cognome, ' ', i.nome) AS Iscritto,
                   co.nome AS Corso, s.nome AS Sala,
                   l.ora_inizio AS OraInizio, p.presente AS Presente
            FROM prenotazione p
            JOIN iscritto i ON i.id_iscritto = p.id_iscritto
            JOIN lezione l  ON l.id_lezione = p.id_lezione
            JOIN corso co   ON co.id_corso = l.id_corso
            JOIN sala s     ON s.id_sala = l.id_sala
            WHERE p.data_lezione = @data AND p.stato = 'attiva'
            ORDER BY l.ora_inizio, co.nome, i.cognome, i.nome",
            new { data = data.Date })).ToList();
    }

    public Task SegnaPresenzaAsync(int id, bool presente) => AggiornaPrenotazioneAsync(
        "UPDATE prenotazione SET presente = @presente WHERE id_prenotazione = @id AND stato = 'attiva'",
        new { id, presente });

    public Task DisdiciAsync(int id) => AggiornaPrenotazioneAsync(
        "UPDATE prenotazione SET stato = 'annullata', data_disdetta = NOW() WHERE id_prenotazione = @id AND stato = 'attiva'",
        new { id });

    private async Task AggiornaPrenotazioneAsync(string sql, object parametri)
    {
        await using var c = await _db.OpenAsync();
        if (await c.ExecuteAsync(sql, parametri) == 0)
            throw new RegolaDiBusinessException("La prenotazione non esiste più o è stata annullata.");
    }

    public Task<List<CorsoStatistica>> GetStatisticheCorsiAsync() => QueryListAsync<CorsoStatistica>(@"
        SELECT c.nome AS Corso,
               CAST(COALESCE(SUM(p.stato = 'attiva'), 0) AS SIGNED) AS Prenotazioni,
               CAST(COALESCE(SUM(p.presente = 1), 0) AS SIGNED) AS Presenze,
               CAST(COALESCE(SUM(p.stato = 'annullata'), 0) AS SIGNED) AS Disdette
        FROM corso c
        LEFT JOIN lezione l      ON l.id_corso = c.id_corso
        LEFT JOIN prenotazione p ON p.id_lezione = l.id_lezione
        GROUP BY c.id_corso, c.nome
        ORDER BY Prenotazioni DESC, c.nome");

    public Task<List<DisdettaItem>> GetDisdetteAsync() => QueryListAsync<DisdettaItem>(@"
        SELECT CONCAT(i.nome, ' ', i.cognome) AS Iscritto, c.nome AS Corso,
               p.data_lezione AS DataLezione, l.ora_inizio AS OraInizio,
               p.data_disdetta AS DataDisdetta
        FROM prenotazione p
        JOIN iscritto i ON i.id_iscritto = p.id_iscritto
        JOIN lezione l  ON l.id_lezione = p.id_lezione
        JOIN corso c    ON c.id_corso = l.id_corso
        WHERE p.stato = 'annullata'
        ORDER BY p.data_disdetta DESC");

    private async Task<List<T>> QueryListAsync<T>(string sql)
    {
        await using var c = await _db.OpenAsync();
        return (await c.QueryAsync<T>(sql)).ToList();
    }

    private async Task<List<Opzione>> ListaAsync(string sql)
    {
        await using var c = await _db.OpenAsync();
        return (await c.QueryAsync<Opzione>(sql)).ToList();
    }

    // ------------------------------------------------------------------
    // Inserimenti semplici (i vincoli UNIQUE/CHECK/FK sono nel database)
    // ------------------------------------------------------------------
    public async Task<int> CreaSalaAsync(SalaInput m)
    {
        await using var c = await _db.OpenAsync();
        return await c.ExecuteScalarAsync<int>(
            "INSERT INTO sala (nome, capienza) VALUES (@Nome, @Capienza); " + LastId, m);
    }

    public async Task<int> CreaIstruttoreAsync(IstruttoreInput m)
    {
        await using var c = await _db.OpenAsync();
        return await c.ExecuteScalarAsync<int>(
            "INSERT INTO istruttore (nome, cognome) VALUES (@Nome, @Cognome); " + LastId, m);
    }

    public async Task<int> CreaCorsoAsync(CorsoInput m)
    {
        await using var c = await _db.OpenAsync();
        return await c.ExecuteScalarAsync<int>(
            "INSERT INTO corso (nome) VALUES (@Nome); " + LastId, m);
    }

    public async Task<int> CreaIscrittoAsync(IscrittoInput m)
    {
        await using var c = await _db.OpenAsync();
        return await c.ExecuteScalarAsync<int>(
            "INSERT INTO iscritto (nome, cognome, email) VALUES (@Nome, @Cognome, @Email); " + LastId, m);
    }

    // ------------------------------------------------------------------
    // Lezione: oltre a UNIQUE(sala, giorno, ora) impediamo che lo stesso
    // istruttore tenga due lezioni alla stessa ora (ipotesi aggiuntiva).
    // ------------------------------------------------------------------
    public async Task<int> CreaLezioneAsync(LezioneInput m)
    {
        await using var c = await _db.OpenAsync();

        var istruttoreOccupato = await c.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM lezione
            WHERE id_istruttore = @IdIstruttore
              AND giorno_settimana = @GiornoSettimana
              AND ora_inizio = @OraInizio", m);
        if (istruttoreOccupato > 0)
            throw new RegolaDiBusinessException("L'istruttore ha già una lezione in quel giorno e a quell'ora.");

        return await c.ExecuteScalarAsync<int>(@"
            INSERT INTO lezione (id_corso, id_sala, id_istruttore, giorno_settimana, ora_inizio)
            VALUES (@IdCorso, @IdSala, @IdIstruttore, @GiornoSettimana, @OraInizio); " + LastId, m);
    }

    // ------------------------------------------------------------------
    // Abbonamento: data_fine calcolata dal tipo (ultimo giorno incluso) e
    // niente periodi sovrapposti per lo stesso iscritto. Tutto in transazione,
    // con la riga dell'iscritto bloccata per evitare inserimenti concorrenti.
    // ------------------------------------------------------------------
    public static DateTime CalcolaDataFine(string tipo, DateTime inizio) => tipo switch
    {
        "mensile"     => inizio.Date.AddMonths(1).AddDays(-1),
        "trimestrale" => inizio.Date.AddMonths(3).AddDays(-1),
        "annuale"     => inizio.Date.AddYears(1).AddDays(-1),
        _ => throw new RegolaDiBusinessException("Tipo di abbonamento non valido.")
    };

    public async Task<AbbonamentoCreato> CreaAbbonamentoAsync(AbbonamentoInput m)
    {
        var inizio = m.DataInizio!.Value.Date;
        var fine = CalcolaDataFine(m.Tipo!, inizio);

        await using var c = await _db.OpenAsync();
        await using var tx = await c.BeginTransactionAsync();

        var iscritto = await c.ExecuteScalarAsync<int?>(
            "SELECT id_iscritto FROM iscritto WHERE id_iscritto = @IdIscritto FOR UPDATE",
            new { m.IdIscritto }, tx);
        if (iscritto is null)
            throw new RegolaDiBusinessException("L'iscritto selezionato non esiste.");

        var sovrapposti = await c.ExecuteScalarAsync<int>(@"
            SELECT COUNT(*) FROM abbonamento
            WHERE id_iscritto = @IdIscritto
              AND data_inizio <= @Fine AND data_fine >= @Inizio",
            new { m.IdIscritto, Inizio = inizio, Fine = fine }, tx);
        if (sovrapposti > 0)
            throw new RegolaDiBusinessException("L'iscritto ha già un abbonamento che si sovrappone a questo periodo.");

        var id = await c.ExecuteScalarAsync<int>(@"
            INSERT INTO abbonamento (id_iscritto, tipo, data_inizio, data_fine)
            VALUES (@IdIscritto, @Tipo, @Inizio, @Fine); " + LastId,
            new { m.IdIscritto, m.Tipo, Inizio = inizio, Fine = fine }, tx);

        await tx.CommitAsync();
        return new AbbonamentoCreato(id, fine);
    }

    // ------------------------------------------------------------------
    // Prenotazione: INSERT semplice. I controlli (abbonamento valido, posti,
    // giorno e orario coerenti) li fa il trigger trg_prenotazione_bi; il suo
    // messaggio d'errore viene mostrato all'utente. In DB/procedure.sql c'è
    // anche la stored procedure sp_prenota, che restituisce esito e messaggio.
    // ------------------------------------------------------------------
    public async Task<int> PrenotaAsync(int idIscritto, int idLezione, DateTime dataLezione)
    {
        await using var c = await _db.OpenAsync();
        return await c.ExecuteScalarAsync<int>(
            "INSERT INTO prenotazione (id_iscritto, id_lezione, data_lezione) " +
            "VALUES (@idIscritto, @idLezione, @data); " + LastId,
            new { idIscritto, idLezione, data = dataLezione.Date });
    }

    // ------------------------------------------------------------------
    // Eliminazioni: le regole sono nel database.
    //  - iscritto      -> CASCADE su abbonamenti e prenotazioni
    //  - lezione       -> CASCADE sulle prenotazioni; il trigger trg_lezione_bd
    //                     blocca se ci sono prenotazioni attive future
    //  - abbonamento   -> il trigger trg_abbonamento_bd blocca se copre
    //                     prenotazioni attive future
    //  - corso/sala/istruttore -> FK RESTRICT: bloccate se hanno lezioni
    //  - prenotazione  -> eliminazione semplice
    // I nomi di tabella e colonna sono costanti del codice, mai input utente.
    // ------------------------------------------------------------------
    public Task EliminaIscrittoAsync(int id) => EliminaAsync("iscritto", "id_iscritto", id, "L'iscritto");
    public Task EliminaCorsoAsync(int id) => EliminaAsync("corso", "id_corso", id, "Il corso");
    public Task EliminaSalaAsync(int id) => EliminaAsync("sala", "id_sala", id, "La sala");
    public Task EliminaIstruttoreAsync(int id) => EliminaAsync("istruttore", "id_istruttore", id, "L'istruttore");
    public Task EliminaLezioneAsync(int id) => EliminaAsync("lezione", "id_lezione", id, "La lezione");
    public Task EliminaAbbonamentoAsync(int id) => EliminaAsync("abbonamento", "id_abbonamento", id, "L'abbonamento");
    public Task EliminaPrenotazioneAsync(int id) => EliminaAsync("prenotazione", "id_prenotazione", id, "La prenotazione");

    private async Task EliminaAsync(string tabella, string colonna, int id, string soggetto)
    {
        await using var c = await _db.OpenAsync();
        var eliminate = await c.ExecuteAsync($"DELETE FROM {tabella} WHERE {colonna} = @id", new { id });
        if (eliminate == 0)
            throw new RegolaDiBusinessException($"{soggetto} non esiste più: forse è già stato eliminato.");
    }
}
