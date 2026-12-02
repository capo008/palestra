using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Prenotazioni;

public class CreateModel : PalestraPageModel
{
    private readonly PalestraRepository _repo;

    public CreateModel(PalestraRepository repo) => _repo = repo;

    [BindProperty]
    public PrenotazioneInput Input { get; set; } = new();

    public SelectList Iscritti { get; private set; } = default!;
    public SelectList Lezioni { get; private set; } = default!;

    private async Task CaricaAsync()
    {
        Iscritti = new SelectList(await _repo.GetIscrittiAsync(), nameof(Opzione.Id), nameof(Opzione.Testo));
        Lezioni = new SelectList(await _repo.GetLezioniAsync(), nameof(Opzione.Id), nameof(Opzione.Testo));
    }

    public async Task OnGetAsync()
    {
        Input.DataLezione = DateTime.Today;
        await CaricaAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await CaricaAsync();
        if (!ModelState.IsValid) return Page();

        // I controlli (abbonamento, posti, giorno, orario) li fa il trigger del database:
        // se la prenotazione non è valida, il suo messaggio arriva qui come MySqlException 1644.
        if (!await TryAsync(() => _repo.PrenotaAsync(
                Input.IdIscritto!.Value, Input.IdLezione!.Value, Input.DataLezione!.Value),
                ("id_iscritto", "L'iscritto ha già una prenotazione attiva per questa lezione.")))
            return Page();

        TempData["Ok"] = "Prenotazione confermata.";
        return RedirectToPage();
    }
}