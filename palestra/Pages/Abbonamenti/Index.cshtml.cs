using Microsoft.AspNetCore.Mvc;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Abbonamenti;

public class IndexModel(PalestraRepository repository) : PalestraPageModel
{
    public IReadOnlyList<AbbonamentoListItem> Abbonamenti { get; private set; } = [];

    public async Task OnGetAsync() => Abbonamenti = await repository.GetAbbonamentiListAsync();

    public Task<IActionResult> OnPostDeleteAsync(int id) =>
        EliminaAsync(() => repository.EliminaAbbonamentoAsync(id), "Abbonamento eliminato.");
}
