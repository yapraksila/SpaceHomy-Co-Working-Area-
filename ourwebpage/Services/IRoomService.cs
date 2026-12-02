using System.Collections.Generic;
using ourwebpage.Models;

namespace ourwebpage.Services
{
    public interface IRoomService
    {
        IEnumerable<Facility> GetFeaturedRooms(int count = 6);

        IEnumerable<Facility> GetAllFacilities();

        Facility GetFacilityById(int facilityId);

        IEnumerable<FacilityAmenity> GetAmenitiesByFacilityId(int facilityId);

        IEnumerable<Facility> FilterRooms(
            string type = null,
            int? minCapacity = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string search = null);
    }
}