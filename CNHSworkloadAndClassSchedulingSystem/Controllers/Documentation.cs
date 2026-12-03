using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    [AllowAnonymous]
    public class DocumentationController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}