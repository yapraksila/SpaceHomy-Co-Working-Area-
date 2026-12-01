using System.Collections.Generic;
using System.Linq;
using System.Data.Entity;
using ourwebpage.Models;

namespace ourwebpage.Services
{
    public class RoomService : IRoomService
    {
        // Get all facilities
        public IEnumerable<Facility> GetAllFacilities()
        {
            using (var db = new ApplicationDbContext())
            {
                return db.Facilities
                    .Include(f => f.FacilityImages)
                    .Include(f => f.Amenities)
                    .ToList();
            }
        }

        // Get facility by ID
        public Facility GetFacilityById(int facilityId)
        {
            using (var db = new ApplicationDbContext())
            {
                return db.Facilities
                    .Include(f => f.FacilityImages)
                    .Include(f => f.Amenities)
                    .FirstOrDefault(f => f.FacilityId == facilityId);
            }
        }

        // Get facility amenities
        public IEnumerable<FacilityAmenity> GetAmenitiesByFacilityId(int facilityId)
        {
            using (var db = new ApplicationDbContext())
            {
                return db.Facilities
                    .Where(f => f.FacilityId == facilityId)
                    .SelectMany(f => f.Amenities)
                    .ToList();
            }
        }
    }
}