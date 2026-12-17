using Microsoft.AspNetCore.Mvc;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.CheckIn;

public class IndexModel(PalestraRepository repository) : PalestraPageModel
{
    [BindProperty(SupportsGet = true)]
    public DateTime? Data { get; set; }

    public DateTime Giorno => Data?.Date ?? DateTime.Today;
    public IReadOnlyList<CheckInItem> Righe { get; private set; } = [];

    public async Task OnGetAsync() => Righe = await repository.GetCheckInAsync(Giorno);

    public async Task<IActionResult> OnPostAsync(int id, bool presente)
    {
        var errore = await EseguiAsync(() => repository.SegnaPresenzaAsync(id, presente));
        if (errore is null) TempData["Ok"] = "Presenza registrata.";
        else TempData["Errore"] = errore;
        return RedirectToPage(new { data = Giorno.ToString("yyyy-MM-dd") });
    }
}
