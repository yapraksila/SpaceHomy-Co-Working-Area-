namespace ourwebpage.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    using System.Linq;
    using ourwebpage.Models;

    internal sealed class Configuration :
        DbMigrationsConfiguration<ApplicationDbContext>
    {
        public Configuration()
        {
            AutomaticMigrationsEnabled = false;
        }

        protected override void Seed(ApplicationDbContext context)
        {
            // 1. Test user
            if (!context.Roles.Any(r =>
                r.Email == "testuser@spacehomy.com"))
            {
                context.Roles.Add(new Role
                {
                    Name = "Test User",
                    Email = "testuser@spacehomy.com",
                    Password = "SeedPassword123!",
                    RoleName = "User"
                });

                context.SaveChanges();
            }

            var roleId = context.Roles
                .Where(r => r.Email == "testuser@spacehomy.com")
                .Select(r => r.RoleId)
                .FirstOrDefault();

            // 2. Rooms and workspaces
            // 2. Rooms and workspaces
            var roomData = new[]
            {
    new { OldName = "Bosphorus Meeting Room", Name = "Botanical Meeting Room", Image = "room1.jpeg", Type = "Meeting Room", Capacity = 6, Price = 1800m },

    new { OldName = "Galata Focus Room", Name = "Executive Presentation Room", Image = "room2.jpeg", Type = "Meeting Room", Capacity = 8, Price = 2500m },

    new { OldName = "Karakoy Quiet Desk", Name = "Amber Focus Room", Image = "room3.jpeg", Type = "Meeting Room", Capacity = 4, Price = 1200m },

    new { OldName = "Kadikoy Studio Desk", Name = "Creative Studio Room", Image = "room4.jpeg", Type = "Meeting Room", Capacity = 4, Price = 1400m },

    new { OldName = "Taksim Seminar Hall", Name = "Galata Business Room", Image = "room5.jpeg", Type = "Meeting Room", Capacity = 8, Price = 2000m },

    new { OldName = "Moda Workshop Lounge", Name = "Karakoy Meeting Room", Image = "room6.jpeg", Type = "Meeting Room", Capacity = 6, Price = 1500m },

    new { OldName = "Room 204", Name = "Room 204", Image = "room7.jpeg", Type = "Meeting Room", Capacity = 10, Price = 1500m },

    new { OldName = "", Name = "Taksim Conference Hall", Image = "room8.jpeg", Type = "Event Hall", Capacity = 20, Price = 5000m },

    new { OldName = "", Name = "Moda Executive Room", Image = "room9.jpeg", Type = "Meeting Room", Capacity = 6, Price = 1800m },

    new { OldName = "", Name = "Marble Conference Room", Image = "room10.jpeg", Type = "Event Hall", Capacity = 12, Price = 3500m }
};

            foreach (var item in roomData)
            {
                var room = context.Facilities
                    .FirstOrDefault(f => f.Name == item.Name);

                if (room == null && !string.IsNullOrEmpty(item.OldName))
                {
                    room = context.Facilities
                        .FirstOrDefault(f => f.Name == item.OldName);
                }

                if (room == null)
                {
                    room = new Facility
                    {
                        Status = "available"
                    };

                    context.Facilities.Add(room);
                }

                room.Name = item.Name;
                room.Type = item.Type;
                room.Capacity = item.Capacity;
                room.Price = item.Price;
                room.Currency = "TRY";
            }

            context.SaveChanges();

            // 3. Room images
            foreach (var item in roomData)
            {
                var room = context.Facilities
                    .FirstOrDefault(f => f.Name == item.Name);

                string imageUrl =
                    "/Content/images/rooms/" + item.Image;

                var wrongImages = context.FacilityImages
                    .Where(i => i.FacilityId == room.FacilityId &&
                                i.ImageUrl != imageUrl)
                    .ToList();

                context.FacilityImages.RemoveRange(wrongImages);

                if (!context.FacilityImages.Any(i =>
                    i.FacilityId == room.FacilityId &&
                    i.ImageUrl == imageUrl))
                {
                    context.FacilityImages.Add(new FacilityImage
                    {
                        FacilityId = room.FacilityId,
                        ImageUrl = imageUrl
                    });
                }
            }

            context.SaveChanges();

            // 4. Amenities
            context.FacilityAmenities.AddOrUpdate(
                a => a.AmenityName,

                new FacilityAmenity
                {
                    AmenityName = "High-Speed Wi-Fi",
                    ExtraPrice = 0m,
                    Currency = "TRY"
                },

                new FacilityAmenity
                {
                    AmenityName = "Whiteboard",
                    ExtraPrice = 0m,
                    Currency = "TRY"
                },

                new FacilityAmenity
                {
                    AmenityName = "Flipchart",
                    ExtraPrice = 150m,
                    Currency = "TRY"
                },

                new FacilityAmenity
                {
                    AmenityName = "Printer",
                    ExtraPrice = 100m,
                    Currency = "TRY"
                },

                new FacilityAmenity
                {
                    AmenityName = "Extra Monitor",
                    ExtraPrice = 300m,
                    Currency = "TRY"
                },

                new FacilityAmenity
                {
                    AmenityName = "Coffee Service",
                    ExtraPrice = 250m,
                    Currency = "TRY"
                },

                new FacilityAmenity
                {
                    AmenityName = "Microphone",
                    ExtraPrice = 350m,
                    Currency = "TRY"
                },

                new FacilityAmenity
                {
                    AmenityName = "Projector",
                    ExtraPrice = 500m,
                    Currency = "TRY"
                },

                new FacilityAmenity
                {
                    AmenityName = "Speaker System",
                    ExtraPrice = 600m,
                    Currency = "TRY"
                },

                new FacilityAmenity
                {
                    AmenityName = "Smart Board",
                    ExtraPrice = 750m,
                    Currency = "TRY"
                },

                new FacilityAmenity
                {
                    AmenityName = "Video Conference System",
                    ExtraPrice = 900m,
                    Currency = "TRY"
                },

                new FacilityAmenity
                {
                    AmenityName = "Laptop",
                    ExtraPrice = 850m,
                    Currency = "TRY"
                }
            );

            context.SaveChanges();

            // 5. Assign amenities to rooms
            // 5. Assign amenities to rooms
            var rooms = context.Facilities.ToList();

            foreach (var room in rooms)
            {
                string[] amenityNames;

                switch (room.Name)
                {
                    case "Botanical Meeting Room":
                        amenityNames = new[]
                        {
                "High-Speed Wi-Fi",
                "Coffee Service",
                "Video Conference System",
                "Laptop"
            };
                        break;

                    case "Executive Presentation Room":
                        amenityNames = new[]
                        {
                "High-Speed Wi-Fi",
                "Smart Board",
                "Video Conference System",
                "Speaker System",
                "Coffee Service"
            };
                        break;

                    case "Amber Focus Room":
                        amenityNames = new[]
                        {
                "High-Speed Wi-Fi",
                "Whiteboard",
                "Coffee Service",
                "Laptop"
            };
                        break;

                    case "Creative Studio Room":
                        amenityNames = new[]
                        {
                "High-Speed Wi-Fi",
                "Whiteboard",
                "Flipchart",
                "Coffee Service"
            };
                        break;

                    case "Galata Business Room":
                        amenityNames = new[]
                        {
                "High-Speed Wi-Fi",
                "Smart Board",
                "Video Conference System",
                "Coffee Service"
            };
                        break;

                    case "Karakoy Meeting Room":
                        amenityNames = new[]
                        {
                "High-Speed Wi-Fi",
                "Whiteboard",
                "Flipchart",
                "Laptop"
            };
                        break;

                    case "Room 204":
                        amenityNames = new[]
                        {
                "High-Speed Wi-Fi",
                "Smart Board",
                "Video Conference System",
                "Coffee Service",
                "Laptop"
            };
                        break;

                    case "Taksim Conference Hall":
                        amenityNames = new[]
                        {
                "High-Speed Wi-Fi",
                "Projector",
                "Microphone",
                "Speaker System",
                "Flipchart",
                "Coffee Service"
            };
                        break;

                    case "Moda Executive Room":
                        amenityNames = new[]
                        {
                "High-Speed Wi-Fi",
                "Smart Board",
                "Coffee Service",
                "Laptop"
            };
                        break;

                    case "Marble Conference Room":
                        amenityNames = new[]
                        {
                "High-Speed Wi-Fi",
                "Projector",
                "Microphone",
                "Video Conference System",
                "Coffee Service"
            };
                        break;

                    default:
                        continue;
                }

                var amenities = context.FacilityAmenities
                    .Where(a => amenityNames.Contains(a.AmenityName))
                    .ToList();

                var oldAmenities = room.Amenities.ToList();

                foreach (var amenity in oldAmenities)
                {
                    if (!amenityNames.Contains(amenity.AmenityName))
                    {
                        room.Amenities.Remove(amenity);
                    }
                }

                foreach (var amenity in amenities)
                {
                    if (!room.Amenities.Any(a =>
                        a.AmenityId == amenity.AmenityId))
                    {
                        room.Amenities.Add(amenity);
                    }
                }
            }

            context.SaveChanges();
            // 6. Operating hours
            var days = new[]
            {
                "Monday",
                "Tuesday",
                "Wednesday",
                "Thursday",
                "Friday",
                "Saturday",
                "Sunday"
            };

            foreach (var room in rooms)
            {
                foreach (var day in days)
                {
                    bool exists = context.OperatingHours.Any(o =>
                        o.FacilityId == room.FacilityId &&
                        o.DayOfWeek == day);

                    if (!exists)
                    {
                        context.OperatingHours.Add(new OperatingHour
                        {
                            FacilityId = room.FacilityId,
                            DayOfWeek = day,
                            OpenTime = new TimeSpan(8, 0, 0),
                            CloseTime = new TimeSpan(20, 0, 0),
                            IsClosed = false
                        });
                    }
                }
            }

            context.SaveChanges();

            // 7. Sample payment
            var paymentDate = new DateTime(2026, 11, 20, 10, 0, 0);

            if (!context.Payments.Any(p =>
                p.RoleId == roleId &&
                p.CreatedAt == paymentDate))
            {
                context.Payments.Add(new Payment
                {
                    RoleId = roleId,
                    Amount = 3000m,
                    Currency = "TRY",
                    PaymentMethod = "Credit Card",
                    Status = "Paid",
                    CreatedAt = paymentDate
                });

                context.SaveChanges();
            }

            var paymentId = context.Payments
                .Where(p => p.RoleId == roleId &&
                            p.CreatedAt == paymentDate)
                .Select(p => p.PaymentId)
                .FirstOrDefault();

            var facilityId = context.Facilities
                .Where(f => f.Name == "Room 204")
                .Select(f => f.FacilityId)
                .FirstOrDefault();

            // 8. Sample bookings
            var activeDay = new DateTime(2026, 12, 10);
            var oldDay = new DateTime(2026, 10, 15);

            if (!context.Bookings.Any(b =>
                b.RoleId == roleId &&
                b.FacilityId == facilityId &&
                b.BookingDay == activeDay &&
                b.StartTime == new TimeSpan(9, 0, 0)))
            {
                context.Bookings.Add(new Booking
                {
                    RoleId = roleId,
                    FacilityId = facilityId,
                    PaymentId = paymentId,
                    BookingDay = activeDay,
                    StartTime = new TimeSpan(9, 0, 0),
                    EndTime = new TimeSpan(11, 0, 0),
                    Status = "Confirmed"
                });
            }

            if (!context.Bookings.Any(b =>
                b.RoleId == roleId &&
                b.FacilityId == facilityId &&
                b.BookingDay == oldDay &&
                b.StartTime == new TimeSpan(14, 0, 0)))
            {
                context.Bookings.Add(new Booking
                {
                    RoleId = roleId,
                    FacilityId = facilityId,
                    PaymentId = paymentId,
                    BookingDay = oldDay,
                    StartTime = new TimeSpan(14, 0, 0),
                    EndTime = new TimeSpan(16, 0, 0),
                    Status = "Completed"
                });
            }

            context.SaveChanges();
        }
    }
}