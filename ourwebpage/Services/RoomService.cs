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
            return _context.Facilities
                .Include(f => f.FacilityImages)
                .Include(f => f.Amenities)
                .Where(f => f.Status == null ||
                           (f.Status.ToLower() != "inactive" && f.Status.ToLower() != "pasif"))
                .OrderBy(f => f.FacilityId)
                .ToList();
        }

        // Get facility by ID
        public Facility GetFacilityById(int facilityId)
        {
            return _context.Facilities
                .Include(f => f.FacilityImages)
                .Include(f => f.Amenities)
                .FirstOrDefault(f => f.FacilityId == facilityId);
        }

        // Get facility amenities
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