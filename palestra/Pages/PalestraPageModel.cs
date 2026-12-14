using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySqlConnector;
using palestra.Data;

namespace palestra.Pages;

public abstract class PalestraPageModel : PageModel
{
    /// <summary>
    /// Esegue l'azione e restituisce il messaggio d'errore (regole applicative o del database),
    /// oppure null se è andata a buon fine.
    /// </summary>
    protected async Task<string?> EseguiAsync(Func<Task> azione, params (string Chiave, string Messaggio)[] duplicati)
    {
        try
        {
            await azione();
            return null;
        }
        catch (RegolaDiBusinessException ex)
        {
            return ex.Message;
        }
        catch (MySqlException ex)
        {
            var log = HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(GetType());
            log.LogError(ex, "Errore database {Numero}", ex.Number);
            return DbErrors.Translate(ex, duplicati);
        }
    }

    /// <summary>
    /// Come <see cref="EseguiAsync"/>, ma l'errore finisce nel riepilogo errori del form.
    /// Restituisce true se è andata a buon fine.
    /// </summary>
    protected async Task<bool> TryAsync(Func<Task> azione, params (string Chiave, string Messaggio)[] duplicati)
    {
        var errore = await EseguiAsync(azione, duplicati);
        if (errore is null) return true;
        ModelState.AddModelError(string.Empty, errore);
        return false;
    }

    /// <summary>
    /// Handler di eliminazione per le pagine elenco: esito (o errore del database) in un
    /// messaggio mostrato dal layout, poi ricarica l'elenco.
    /// </summary>
    protected async Task<IActionResult> EliminaAsync(Func<Task> azione, string messaggioOk, params (string Chiave, string Messaggio)[] vincoli)
    {
        var errore = await EseguiAsync(azione, vincoli);
        if (errore is null) TempData["Ok"] = messaggioOk;
        else TempData["Errore"] = errore;
        return RedirectToPage();
    }
}
