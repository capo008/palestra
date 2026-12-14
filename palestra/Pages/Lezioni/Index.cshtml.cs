using Microsoft.AspNetCore.Mvc;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Lezioni;

public class IndexModel(PalestraRepository repository) : PalestraPageModel
{
    public IReadOnlyList<LezioneListItem> Lezioni { get; private set; } = [];

    public async Task OnGetAsync() => Lezioni = await repository.GetLezioniListAsync();

    public Task<IActionResult> OnPostDeleteAsync(int id) =>
        EliminaAsync(() => repository.EliminaLezioneAsync(id), "Lezione eliminata.");
}
