namespace AspCoreFirstApp.ViewModels;

// Projection : seules les colonnes utiles à la liste des clients
public class CustomerListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Email { get; set; }
    public string MembershipName { get; set; } = "";
    public int DiscountPercent { get; set; }
}
