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
            return View(new ContactFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ContactPage(ContactFormViewModel form)
        {
            if (!ModelState.IsValid)
            {
                return View(form);
            }

            using (var db = new ApplicationDbContext())
            {
                db.ContactMessages.Add(new ContactMessage
                {
                    Name = form.Name,
                    Email = form.Email,
                    Subject = form.Subject,
                    Message = form.Message,
                    CreatedAt = DateTime.Now
                });
                db.SaveChanges();
            }

            TempData["ContactSuccess"] = "Thank you, " + form.Name + "! We will contact you soon.";
            return RedirectToAction("ContactPage");
        }

        public ActionResult HelpUs()
        {
            return View();
        }
    }
}