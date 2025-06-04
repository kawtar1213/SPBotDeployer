using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace MonApplicationAzure.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            // Récupérer toutes les revendications de l'utilisateur
            var userClaims = User.Claims.ToList();

            // Récupérer des informations spécifiques 
            var userEmail = User.Claims.FirstOrDefault(c => c.Type == "preferred_username")?.Value; // l'email
            var userName = User.Identity?.Name; // Nom de l'utilisateur

            // Passer les informations à la vue
            ViewBag.UserName = userName;
            ViewBag.UserEmail = userEmail;
            ViewBag.UserClaims = userClaims;

            return View();
        }

        [Authorize]
        public IActionResult dashboard()
        {
            return View();
        }

        [Authorize]
        public IActionResult App1()
        {
            return View();
        }

        [Authorize]
        public IActionResult App2()
        {
            return View();
        }
    }
}
