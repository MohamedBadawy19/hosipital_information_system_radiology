
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Diagnostics;
using HospitalSystem.Models.ViewModels;

namespace HospitalSystem.Controllers;

public class HomeController : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Error()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        HttpContext.RequestServices.GetRequiredService<ILogger<HomeController>>()
            .LogError(feature?.Error, "Request failed at {Path}; request id {RequestId}", feature?.Path, HttpContext.TraceIdentifier);
        return View("Error", new ErrorViewModel(HttpContext.TraceIdentifier));
    }
}
