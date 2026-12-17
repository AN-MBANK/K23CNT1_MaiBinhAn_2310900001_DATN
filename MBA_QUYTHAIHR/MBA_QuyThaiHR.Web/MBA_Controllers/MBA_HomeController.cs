using MBA_QuyThaiHR.Web.MBA_Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace MBA_QuyThaiHR.Web.Controllers
{
    public class MBA_HomeController : Controller
    {
        public IActionResult mba_Index()
        {
            return View();
        }

        public IActionResult mba_About()
        {
            return View();
        }
        public IActionResult mba_Contact()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult mba_Error()
        {
            return View(new MBA_ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
       
        public IActionResult mba_Settings()
        {
            ViewData["Title"] = "Cài đặt";
            return View();
        }
       
        public IActionResult mba_Help()
        {
            ViewData["Title"] = "Trung tâm trợ giúp";
            return View();
        }
    }
}
