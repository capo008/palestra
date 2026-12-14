using Microsoft.AspNetCore.Mvc;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Prenotazioni;

public class IndexModel(PalestraRepository repository) : PalestraPageModel
{
    public IReadOnlyList<PrenotazioneListItem> Prenotazioni { get; private set; } = [];

    public async Task OnGetAsync() => Prenotazioni = await repository.GetPrenotazioniListAsync();

    public Task<IActionResult> OnPostDeleteAsync(int id) =>
        EliminaAsync(() => repository.EliminaPrenotazioneAsync(id), "Prenotazione eliminata.");
}
