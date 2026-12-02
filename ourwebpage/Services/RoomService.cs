using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using ourwebpage.Models;

namespace ourwebpage.Services
{
    public class RoomService : IRoomService
    {
        private readonly ApplicationDbContext _context;

        public RoomService()
        {
            _context = new ApplicationDbContext();
        }

        public RoomService(ApplicationDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public IEnumerable<Facility> GetAllFacilities()
        {
            return FilterRooms();
        }

        public IEnumerable<Facility> FilterRooms(
            string type = null,
            int? minCapacity = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string search = null)
        {
            var rooms = _context.Facilities
                .Include(f => f.FacilityImages)
                .Include(f => f.Amenities)
                .Where(f => f.Status == null ||
                    (f.Status.ToLower() != "inactive" &&
                     f.Status.ToLower() != "pasif"));

            if (!string.IsNullOrWhiteSpace(type) &&
                !type.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                string typeLower = type.Trim().ToLower();

                rooms = rooms.Where(r =>
                    r.Type != null &&
                    r.Type.ToLower().Contains(typeLower));
            }

            if (minCapacity.HasValue && minCapacity.Value > 0)
            {
                rooms = rooms.Where(r =>
                    r.Capacity >= minCapacity.Value);
            }

            if (minPrice.HasValue && minPrice.Value >= 0)
            {
                rooms = rooms.Where(r =>
                    r.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue && maxPrice.Value >= 0)
            {
                rooms = rooms.Where(r =>
                    r.Price <= maxPrice.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim().ToLower();

                rooms = rooms.Where(r =>
                    (r.Name != null && r.Name.ToLower().Contains(term)) ||
                    (r.Type != null && r.Type.ToLower().Contains(term)));
            }

            return rooms
                .OrderBy(f => f.FacilityId)
                .ToList();
        }

        public Facility GetFacilityById(int facilityId)
        {
            return _context.Facilities
                .Include(f => f.FacilityImages)
                .Include(f => f.Amenities)
                .FirstOrDefault(f =>
                    f.FacilityId == facilityId &&
                    (f.Status == null ||
                    (f.Status.ToLower() != "inactive" &&
                     f.Status.ToLower() != "pasif")));
        }

        public IEnumerable<FacilityAmenity> GetAmenitiesByFacilityId(int facilityId)
        {
            var facility = _context.Facilities
                .Include(f => f.Amenities)
                .FirstOrDefault(f => f.FacilityId == facilityId);

            if (facility == null || facility.Amenities == null)
            {
                return Enumerable.Empty<FacilityAmenity>();
            }

            return facility.Amenities
                .OrderBy(a => a.AmenityName)
                .ToList();
        }

        public IEnumerable<Facility> GetFeaturedRooms(int count = 6)
        {
            int takeCount = count > 0 ? count : 6;

            return _context.Facilities
                .Include(f => f.FacilityImages)
                .Include(f => f.Amenities)
                .Where(f => f.Status == "available")
                .OrderByDescending(f => f.FacilityId)
                .Take(takeCount)
                .ToList();
        }
    }
}