[Route("alcohol")]
[Authorize(Policy = "AtLeast21")]
public class AlcoholController : Controller
{
    public IActionResult Index()
    {
        return Content("Adults only");
    }
}
