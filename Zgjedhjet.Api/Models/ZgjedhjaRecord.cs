using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Zgjedhjet.Api.Models;

[Table("Zgjedhjet")]
public sealed class ZgjedhjaRecord
{
    public int Id { get; set; }

    [Range(1900, 3000)]
    public int Viti { get; set; }

    [Required]
    [MaxLength(120)]
    public string Komuna { get; set; } = string.Empty;

    [Required]
    [MaxLength(180)]
    public string Subjekti { get; set; } = string.Empty;

    [Required]
    [MaxLength(180)]
    public string Kandidati { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Gjinia { get; set; }

    [Range(0, int.MaxValue)]
    public int Vota { get; set; }
}
