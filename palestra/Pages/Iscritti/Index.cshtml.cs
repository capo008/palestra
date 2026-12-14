using Microsoft.AspNetCore.Mvc;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Iscritti;

public class IndexModel(PalestraRepository repository) : PalestraPageModel
{
    public IReadOnlyList<IscrittoListItem> Iscritti { get; private set; } = [];

    public async Task OnGetAsync() => Iscritti = await repository.GetIscrittiListAsync();

    public Task<IActionResult> OnPostDeleteAsync(int id) =>
        EliminaAsync(() => repository.EliminaIscrittoAsync(id), "Iscritto eliminato.");
}
