using System;
using System.Linq;
using System.Web.Mvc;
using ourwebpage.Services;

namespace ourwebpage.Controllers
{
    [Authorize]
    public class RoomsController : Controller
    {
        private readonly IRoomService _roomService;
        private const int PageSize = 6;

        public RoomsController()
        {
            _roomService = new RoomService();
        }

        public RoomsController(IRoomService roomService)
        {
            _roomService = roomService ??
                throw new ArgumentNullException(nameof(roomService));
        }

        public ActionResult Index(
            string type = null,
            int? minCapacity = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string search = null,
            int page = 1)
        {
            ViewBag.RoomTypes = _roomService.GetAllFacilities()
                .Where(r => !string.IsNullOrWhiteSpace(r.Type))
                .Select(r => r.Type)
                .Distinct()
                .OrderBy(t => t)
                .ToList();

            return LoadRooms(
                type, minCapacity, minPrice,
                maxPrice, search, page, false);
        }

        public ActionResult MeetingRooms()
        {
            return RedirectToAction("Index",
                new { type = "Meeting Room" });
        }

        public ActionResult SingleDesks()
        {
            return RedirectToAction("Index",
                new { type = "Single Desk" });
        }

        public ActionResult EventHalls()
        {
            return RedirectToAction("Index",
                new { type = "Event Hall" });
        }

        [HttpGet]
        public ActionResult Filter(
            string type = null,
            int? minCapacity = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string search = null,
            int page = 1)
        {
            return LoadRooms(
                type, minCapacity, minPrice,
                maxPrice, search, page, true);
        }

        private ActionResult LoadRooms(
            string type,
            int? minCapacity,
            decimal? minPrice,
            decimal? maxPrice,
            string search,
            int page,
            bool partial)
        {
            var rooms = _roomService.FilterRooms(
                type,
                minCapacity,
                minPrice,
                maxPrice,
                search).ToList();

            int totalRooms = rooms.Count;

            int totalPages = (int)Math.Ceiling(
                (double)totalRooms / PageSize);

            page = Math.Max(1,
                Math.Min(page, Math.Max(1, totalPages)));

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalRooms = totalRooms;
            ViewBag.PageSize = PageSize;

            ViewBag.SelectedType = type;
            ViewBag.MinCapacity = minCapacity;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.Search = search;

            var pagedRooms = rooms
                .OrderBy(r => r.FacilityId)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToList();

            if (partial)
            {
                return PartialView("_RoomCardsPartial", pagedRooms);
            }

            return View("Index", pagedRooms);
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

            ViewBag.Amenities =
                _roomService.GetAmenitiesByFacilityId(id.Value);

            return View(room);
        }
    }
}