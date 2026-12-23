public class CartModel : PageModel
{
    [BindProperty]
    public Dictionary<int, int> Quantities { get; set; } = new();
}
