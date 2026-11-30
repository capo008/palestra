using Microsoft.AspNetCore.Mvc.RazorPages;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Lezioni;

public class IndexModel(PalestraRepository repository) : PageModel
{
    public IReadOnlyList<LezioneListItem> Lezioni { get; private set; } = [];

    public async Task OnGetAsync() => Lezioni = await repository.GetLezioniListAsync();
}
