using Microsoft.AspNetCore.Mvc.RazorPages;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Abbonamenti;

public class IndexModel(PalestraRepository repository) : PageModel
{
    public IReadOnlyList<AbbonamentoListItem> Abbonamenti { get; private set; } = [];

    public async Task OnGetAsync() => Abbonamenti = await repository.GetAbbonamentiListAsync();
}
