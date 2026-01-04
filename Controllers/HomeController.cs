using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace MonApplicationAzure.Controllers
{
    public class HomeController : Controller
    {
      [Authorize]
public async Task<IActionResult> Index()
{
    var accessToken = await HttpContext.GetTokenAsync("access_token");
    if (string.IsNullOrEmpty(accessToken))
    {
        Console.WriteLine("Pas de token récupéré");
    }
    else
    {
        Console.WriteLine("Access Token complet :");
        Console.WriteLine(accessToken);
    }

    ViewBag.AccessToken = accessToken ?? "Pas de token récupéré";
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
