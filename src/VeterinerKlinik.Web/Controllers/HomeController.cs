using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinik.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();

    public IActionResult Error() => View();
}
