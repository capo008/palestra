using Microsoft.AspNetCore.Mvc.RazorPages;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Corsi;

public class IndexModel(PalestraRepository repository) : PageModel
{
    public IReadOnlyList<CorsoListItem> Corsi { get; private set; } = [];

    public async Task OnGetAsync() => Corsi = await repository.GetCorsiListAsync();
}
