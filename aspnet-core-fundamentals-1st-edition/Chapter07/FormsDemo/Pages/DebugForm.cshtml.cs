public class DebugFormModel : PageModel
{
    [BindProperty]
    public LineItemModel Item { get; set; } = new();

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            foreach (var entry in ModelState)
            {
                if (entry.Value.Errors.Any())
                {
                    // Log: entry.Key (property name) and entry.Value.Errors.Select(e => e.ErrorMessage)
                }
            }
            return Page();
        }
        return RedirectToPage("Index");
    }
}
