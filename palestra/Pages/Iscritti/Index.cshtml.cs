using Microsoft.AspNetCore.Mvc.RazorPages;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Iscritti;

public class IndexModel(PalestraRepository repository) : PageModel
{
    public IReadOnlyList<IscrittoListItem> Iscritti { get; private set; } = [];

    public async Task OnGetAsync() => Iscritti = await repository.GetIscrittiListAsync();
}
