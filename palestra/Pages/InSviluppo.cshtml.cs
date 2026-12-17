using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace palestra.Pages;

public class InSviluppoModel : PageModel
{
    public record Funzione(string Titolo, string Icona, string Descrizione);

    // Funzionalità previste ma non ancora realizzate: ogni pulsante rimanda qui con il proprio slug.
    public static readonly IReadOnlyDictionary<string, Funzione> Funzioni = new Dictionary<string, Funzione>
    {
        ["schede"]        = new("Schede allenamento", "📋", "Schede personalizzate assegnate dagli istruttori."),
        ["comunicazioni"] = new("Comunicazioni", "📣", "Avvisi e messaggi ai soci."),
        ["impostazioni"]  = new("Impostazioni", "⚙️", "Configurazione generale dell'applicazione."),
    };

    public Funzione Corrente { get; private set; } = new("Pagina", "🚧", "Questa sezione non è ancora disponibile.");

    public void OnGet(string? slug)
    {
        if (slug is not null && Funzioni.TryGetValue(slug, out var f))
            Corrente = f;
    }
}
