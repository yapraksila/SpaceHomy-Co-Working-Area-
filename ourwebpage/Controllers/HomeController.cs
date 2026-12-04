using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using ourwebpage.Models;
using ourwebpage.Services;

namespace ourwebpage.Controllers
{
    public class HomeController : Controller
    {
        public ActionResult AboutPage()
        {
            return View();
        }

                public ActionResult MainPage()
        {
            var roomService = new RoomService(new ApplicationDbContext());
            ViewBag.FeaturedRooms = roomService.GetFeaturedRooms(6).ToList();

            return View();
        }

        public ActionResult ContactPage()
        {
            return View();
        }

        public ActionResult HelpUs()
        {
            return View();
        }
    }
}