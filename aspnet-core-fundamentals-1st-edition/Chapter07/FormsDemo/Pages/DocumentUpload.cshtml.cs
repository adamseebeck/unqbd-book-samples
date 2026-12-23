public class DocumentUploadModel : PageModel
{
    [BindProperty]
    [Display(Name = "Document")]
    [Required]
    public IFormFile? Upload { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        // Never use the browser's file name in a path: it can contain ".." and escape the folder
        Directory.CreateDirectory("uploads");
        var filePath = Path.Combine("uploads", Path.GetRandomFileName());
        await using var stream = System.IO.File.Create(filePath);
        await Upload!.CopyToAsync(stream);

        return RedirectToPage("Index");
    }
}
