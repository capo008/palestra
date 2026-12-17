using palestra.Data;
using palestra.Models;

namespace palestra.Pages.Report;

public class IndexModel(PalestraRepository repository) : PalestraPageModel
{
    public IReadOnlyList<CorsoStatistica> Corsi { get; private set; } = [];
    public IReadOnlyList<DisdettaItem> Disdette { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Corsi = await repository.GetStatisticheCorsiAsync();
        Disdette = await repository.GetDisdetteAsync();
    }
}
