using Microsoft.AspNetCore.Mvc;

namespace Order.API.Controllers;

public class OrderController : Controller
{
    // GET
    public IActionResult Index()
    {
        return View();
    }
}