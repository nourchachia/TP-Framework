using System.ComponentModel.DataAnnotations;

namespace AspCoreFirstApp.Models;

public class Movie
{
    public int Id { get; set; }

    [Display(Name = "Nom")]
    [Required(ErrorMessage = "Le nom du film est obligatoire.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 100 caractères.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Genre")]
    public Guid GenreId { get; set; }
    public Genre? Genre { get; set; }

    [Display(Name = "Disponible")]
    public bool IsAvailable { get; set; } = true;
}
