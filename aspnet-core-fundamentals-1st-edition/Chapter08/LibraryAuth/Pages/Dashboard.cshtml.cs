[Authorize(AuthenticationSchemes = "Identity.Application")]
public class DashboardModel : PageModel
{
    public void OnGet()
    {
        // Only accessible with valid cookie
    }
}
