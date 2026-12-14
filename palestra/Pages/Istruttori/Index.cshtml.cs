using Microsoft.AspNetCore.Mvc;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Istruttori;

public class IndexModel(PalestraRepository repository) : PalestraPageModel
{
    public IReadOnlyList<IstruttoreListItem> Istruttori { get; private set; } = [];

    public async Task OnGetAsync() => Istruttori = await repository.GetIstruttoriListAsync();

    public Task<IActionResult> OnPostDeleteAsync(int id) =>
        EliminaAsync(() => repository.EliminaIstruttoreAsync(id), "Istruttore eliminato.", ("fk_lezione_istruttore", "Impossibile eliminare l'istruttore: ha delle lezioni collegate. Elimina prima le lezioni."));
}
