using Microsoft.EntityFrameworkCore;
using Zgjedhjet.Api.Models;

namespace Zgjedhjet.Api.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ZgjedhjetDbContext>();

        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        if (await dbContext.Zgjedhjet.AnyAsync(cancellationToken))
        {
            return;
        }

        var seedData = new List<ZgjedhjaRecord>
        {
            new() { Viti = 2021, Komuna = "Prishtinë", Subjekti = "Levizja Vetevendosje", Kandidati = "Albin Kurti", Gjinia = "M", Vota = 121543 },
            new() { Viti = 2021, Komuna = "Prishtinë", Subjekti = "LDK", Kandidati = "Lumir Abdixhiku", Gjinia = "M", Vota = 54421 },
            new() { Viti = 2021, Komuna = "Prishtinë", Subjekti = "PDK", Kandidati = "Memli Krasniqi", Gjinia = "M", Vota = 48712 },
            new() { Viti = 2021, Komuna = "Prizren", Subjekti = "Levizja Vetevendosje", Kandidati = "Mytaher Haskuka", Gjinia = "M", Vota = 45510 },
            new() { Viti = 2021, Komuna = "Prizren", Subjekti = "LDK", Kandidati = "Anton Quni", Gjinia = "M", Vota = 19320 },
            new() { Viti = 2021, Komuna = "Prizren", Subjekti = "PDK", Kandidati = "Shaqir Totaj", Gjinia = "M", Vota = 38240 },
            new() { Viti = 2021, Komuna = "Fushë Kosovë", Subjekti = "Levizja Vetevendosje", Kandidati = "Avni Zogiani", Gjinia = "M", Vota = 16032 },
            new() { Viti = 2021, Komuna = "Fushë Kosovë", Subjekti = "LDK", Kandidati = "Sokol Havolli", Gjinia = "M", Vota = 12011 },
            new() { Viti = 2021, Komuna = "Fushë Kosovë", Subjekti = "PDK", Kandidati = "Mergim Lushtaku", Gjinia = "M", Vota = 8345 },
            new() { Viti = 2021, Komuna = "Deçan", Subjekti = "AAK", Kandidati = "Ramush Haradinaj", Gjinia = "M", Vota = 14302 },
            new() { Viti = 2021, Komuna = "Deçan", Subjekti = "Levizja Vetevendosje", Kandidati = "Driton Hyseni", Gjinia = "M", Vota = 7912 },
            new() { Viti = 2021, Komuna = "Pejë", Subjekti = "Levizja Vetevendosje", Kandidati = "Shpetim Bulliqi", Gjinia = "M", Vota = 21550 },
            new() { Viti = 2021, Komuna = "Pejë", Subjekti = "AAK", Kandidati = "Gazmend Muhaxheri", Gjinia = "M", Vota = 17610 },
            new() { Viti = 2021, Komuna = "Gjakovë", Subjekti = "Levizja Vetevendosje", Kandidati = "Mimoza Kusari", Gjinia = "F", Vota = 22900 },
            new() { Viti = 2021, Komuna = "Gjakovë", Subjekti = "AAK", Kandidati = "Ardian Gjini", Gjinia = "M", Vota = 19920 },
            new() { Viti = 2021, Komuna = "Mitrovicë", Subjekti = "Levizja Vetevendosje", Kandidati = "Armend Muja", Gjinia = "M", Vota = 33110 },
            new() { Viti = 2021, Komuna = "Mitrovice", Subjekti = "PDK", Kandidati = "Bedri Hamza", Gjinia = "M", Vota = 29302 },
            new() { Viti = 2021, Komuna = "Gjilan", Subjekti = "Levizja Vetevendosje", Kandidati = "Alban Hyseni", Gjinia = "M", Vota = 27580 },
            new() { Viti = 2021, Komuna = "Gjilan", Subjekti = "LDK", Kandidati = "Lutfi Haziri", Gjinia = "M", Vota = 25030 },
            new() { Viti = 2021, Komuna = "Ferizaj", Subjekti = "PDK", Kandidati = "Agim Aliu", Gjinia = "M", Vota = 30222 },
            new() { Viti = 2021, Komuna = "Ferizaj", Subjekti = "Levizja Vetevendosje", Kandidati = "Valon Ramadani", Gjinia = "M", Vota = 18840 },
            new() { Viti = 2019, Komuna = "Prishtinë", Subjekti = "Levizja Vetevendosje", Kandidati = "Albin Kurti", Gjinia = "M", Vota = 105201 },
            new() { Viti = 2019, Komuna = "Prizren", Subjekti = "PDK", Kandidati = "Kadri Veseli", Gjinia = "M", Vota = 36402 },
            new() { Viti = 2019, Komuna = "Fushë Kosovë", Subjekti = "LDK", Kandidati = "Vjosa Osmani", Gjinia = "F", Vota = 10991 }
        };

        await dbContext.Zgjedhjet.AddRangeAsync(seedData, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
