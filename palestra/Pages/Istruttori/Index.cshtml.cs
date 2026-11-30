using Microsoft.AspNetCore.Mvc.RazorPages;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Istruttori;

public class IndexModel(PalestraRepository repository) : PageModel
{
    public IReadOnlyList<IstruttoreListItem> Istruttori { get; private set; } = [];

    public async Task OnGetAsync() => Istruttori = await repository.GetIstruttoriListAsync();
}
