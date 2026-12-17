using Microsoft.AspNetCore.Mvc;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Prenotazioni;

public class IndexModel(PalestraRepository repository) : PalestraPageModel
{
    public IReadOnlyList<PrenotazioneListItem> Prenotazioni { get; private set; } = [];

    public async Task OnGetAsync() => Prenotazioni = await repository.GetPrenotazioniListAsync();

    public async Task<IActionResult> OnPostDisdiciAsync(int id)
    {
        var errore = await EseguiAsync(() => repository.DisdiciAsync(id));
        if (errore is null) TempData["Ok"] = "Prenotazione disdetta.";
        else TempData["Errore"] = errore;
        return RedirectToPage();
    }

    public Task<IActionResult> OnPostDeleteAsync(int id) =>
        EliminaAsync(() => repository.EliminaPrenotazioneAsync(id), "Prenotazione eliminata.");
}
