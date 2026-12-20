using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace AspCoreFirstApp.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string City { get; set; } = "";

    // Id du client dans CinemaRentalDb. Pas de clé étrangère possible entre deux bases.
    public int? CustomerId { get; set; }
}
