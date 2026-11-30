using Microsoft.AspNetCore.Mvc.RazorPages;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Prenotazioni;

public class IndexModel(PalestraRepository repository) : PageModel
{
    public IReadOnlyList<PrenotazioneListItem> Prenotazioni { get; private set; } = [];

    public async Task OnGetAsync() => Prenotazioni = await repository.GetPrenotazioniListAsync();
}
