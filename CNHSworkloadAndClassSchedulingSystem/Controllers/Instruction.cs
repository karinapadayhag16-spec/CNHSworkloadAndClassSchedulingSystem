using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    [AllowAnonymous]
    public class InstructionController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}