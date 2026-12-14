using Microsoft.AspNetCore.Mvc;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Corsi;

public class IndexModel(PalestraRepository repository) : PalestraPageModel
{
    public IReadOnlyList<CorsoListItem> Corsi { get; private set; } = [];

    public async Task OnGetAsync() => Corsi = await repository.GetCorsiListAsync();

    public Task<IActionResult> OnPostDeleteAsync(int id) =>
        EliminaAsync(() => repository.EliminaCorsoAsync(id), "Corso eliminato.", ("fk_lezione_corso", "Impossibile eliminare il corso: ha delle lezioni collegate. Elimina prima le lezioni."));
}
