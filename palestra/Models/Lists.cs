namespace palestra.Models;

public sealed record IscrittoListItem(int Id, string Nome, string Cognome, string Email);
public sealed record CorsoListItem(int Id, string Nome);
public sealed record SalaListItem(int Id, string Nome, int Capienza);
public sealed record IstruttoreListItem(int Id, string Nome, string Cognome);
public sealed record LezioneListItem(int Id, string Corso, string Sala, string Istruttore, string Giorno, TimeSpan OraInizio);
public sealed record AbbonamentoListItem(int Id, string Iscritto, string Tipo, DateTime DataInizio, DateTime DataFine);
public sealed record PrenotazioneListItem(int Id, string Iscritto, string Corso, DateTime DataLezione, string Stato, bool? Presente);

public sealed record CheckInItem(int Id, string Iscritto, string Corso, string Sala, TimeSpan OraInizio, bool? Presente);
public sealed record CorsoStatistica(string Corso, long Prenotazioni, long Presenze, long Disdette);
public sealed record DisdettaItem(string Iscritto, string Corso, DateTime DataLezione, TimeSpan OraInizio, DateTime DataDisdetta);
