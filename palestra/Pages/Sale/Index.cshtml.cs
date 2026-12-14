using Microsoft.AspNetCore.Mvc;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Sale;

public class IndexModel(PalestraRepository repository) : PalestraPageModel
{
    public IReadOnlyList<SalaListItem> Sale { get; private set; } = [];

    public async Task OnGetAsync() => Sale = await repository.GetSaleListAsync();

    public Task<IActionResult> OnPostDeleteAsync(int id) =>
        EliminaAsync(() => repository.EliminaSalaAsync(id), "Sala eliminata.", ("fk_lezione_sala", "Impossibile eliminare la sala: ha delle lezioni collegate. Elimina prima le lezioni."));
}
