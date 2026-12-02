using System;
using System.Linq;
using System.Web.Mvc;
using ourwebpage.Services;

namespace ourwebpage.Controllers
{
    public class RoomsController : Controller
    {
        private readonly IRoomService _roomService;

        public RoomsController()
        {
            _roomService = new RoomService();
        }

        public RoomsController(IRoomService roomService)
        {
            _roomService = roomService ?? throw new ArgumentNullException(nameof(roomService));
        }

        public ActionResult Index(string type = null, int? minCapacity = null, decimal? maxPrice = null, string search = null)
        {
            var rooms = _roomService.GetAllFacilities().AsQueryable();

            if (!string.IsNullOrWhiteSpace(type) && !type.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                string typeLower = type.Trim().ToLower();
                rooms = rooms.Where(r => r.Type != null && r.Type.ToLower().Contains(typeLower));
            }

            if (minCapacity.HasValue && minCapacity.Value > 0)
            {
                rooms = rooms.Where(r => r.Capacity >= minCapacity.Value);
            }

            if (maxPrice.HasValue && maxPrice.Value > 0)
            {
                rooms = rooms.Where(r => r.Price <= maxPrice.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim().ToLower();
                rooms = rooms.Where(r =>
                    (r.Name != null && r.Name.ToLower().Contains(term)) ||
                    (r.Type != null && r.Type.ToLower().Contains(term)));
            }

            ViewBag.SelectedType = type;
            ViewBag.MinCapacity = minCapacity;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.Search = search;

            return View(rooms.ToList());
        }

        public ActionResult MeetingRooms()
        {
            return RedirectToAction("Index", new { type = "Meeting Room" });
        }

        public ActionResult SingleDesks()
        {
            return RedirectToAction("Index", new { type = "Single Desk" });
        }

        public ActionResult EventHalls()
        {
            return RedirectToAction("Index", new { type = "Event Hall" });
        }

        [HttpGet]
        public ActionResult Filter(string type = null, int? minCapacity = null, decimal? maxPrice = null, string search = null)
        {
            var rooms = _roomService.GetAllFacilities().AsQueryable();

            if (!string.IsNullOrWhiteSpace(type) && !type.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                string typeLower = type.Trim().ToLower();
                rooms = rooms.Where(r => r.Type != null && r.Type.ToLower().Contains(typeLower));
            }

            if (minCapacity.HasValue && minCapacity.Value > 0)
            {
                rooms = rooms.Where(r => r.Capacity >= minCapacity.Value);
            }

            if (maxPrice.HasValue && maxPrice.Value > 0)
            {
                rooms = rooms.Where(r => r.Price <= maxPrice.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim().ToLower();
                rooms = rooms.Where(r =>
                    (r.Name != null && r.Name.ToLower().Contains(term)) ||
                    (r.Type != null && r.Type.ToLower().Contains(term)));
            }

            return PartialView("_RoomCardsPartial", rooms.ToList());
        }

        public ActionResult Details(int? id)
        {
            if (!id.HasValue || id.Value <= 0)
            {
                return HttpNotFound();
            }

            var room = _roomService.GetFacilityById(id.Value);
            if (room == null)
            {
                return HttpNotFound();
            }

            ViewBag.Amenities = _roomService.GetAmenitiesByFacilityId(id.Value);
            return View(room);
        }
    }
}