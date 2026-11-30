using Microsoft.AspNetCore.Mvc.RazorPages;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Sale;

public class IndexModel(PalestraRepository repository) : PageModel
{
    public IReadOnlyList<SalaListItem> Sale { get; private set; } = [];

    public async Task OnGetAsync() => Sale = await repository.GetSaleListAsync();
}
