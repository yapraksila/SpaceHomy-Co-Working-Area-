-- 1. Ornek Ekipmanlar (dbo.FacilityAmenity)
IF NOT EXISTS (SELECT 1 FROM [dbo].[FacilityAmenity] WHERE [AmenityName] = N'Projector')
    INSERT INTO [dbo].[FacilityAmenity] ([AmenityName], [extra_price], [Currency]) VALUES (N'Projector', 50.00, N'TRY');

IF NOT EXISTS (SELECT 1 FROM [dbo].[FacilityAmenity] WHERE [AmenityName] = N'Whiteboard')
    INSERT INTO [dbo].[FacilityAmenity] ([AmenityName], [extra_price], [Currency]) VALUES (N'Whiteboard', 20.00, N'TRY');

IF NOT EXISTS (SELECT 1 FROM [dbo].[FacilityAmenity] WHERE [AmenityName] = N'Smart Board')
    INSERT INTO [dbo].[FacilityAmenity] ([AmenityName], [extra_price], [Currency]) VALUES (N'Smart Board', 75.00, N'TRY');

IF NOT EXISTS (SELECT 1 FROM [dbo].[FacilityAmenity] WHERE [AmenityName] = N'High-Speed Wi-Fi')
    INSERT INTO [dbo].[FacilityAmenity] ([AmenityName], [extra_price], [Currency]) VALUES (N'High-Speed Wi-Fi', 0.00, N'TRY');

-- 2. Ornek Odalar (dbo.Facility: Meeting Room, Single Desk, Event Hall)
IF NOT EXISTS (SELECT 1 FROM [dbo].[Facility] WHERE [Name] = N'Bosphorus Meeting Room')
    INSERT INTO [dbo].[Facility] ([Name], [Type], [Capacity], [Price], [Currency], [Status])
    VALUES (N'Bosphorus Meeting Room', N'Meeting Room', 8, 450.00, N'TRY', N'available');

IF NOT EXISTS (SELECT 1 FROM [dbo].[Facility] WHERE [Name] = N'Galata Focus Room')
    INSERT INTO [dbo].[Facility] ([Name], [Type], [Capacity], [Price], [Currency], [Status])
    VALUES (N'Galata Focus Room', N'Meeting Room', 4, 280.00, N'TRY', N'available');

IF NOT EXISTS (SELECT 1 FROM [dbo].[Facility] WHERE [Name] = N'Karakoy Quiet Desk')
    INSERT INTO [dbo].[Facility] ([Name], [Type], [Capacity], [Price], [Currency], [Status])
    VALUES (N'Karakoy Quiet Desk', N'Single Desk', 1, 90.00, N'TRY', N'available');

IF NOT EXISTS (SELECT 1 FROM [dbo].[Facility] WHERE [Name] = N'Kadikoy Studio Desk')
    INSERT INTO [dbo].[Facility] ([Name], [Type], [Capacity], [Price], [Currency], [Status])
    VALUES (N'Kadikoy Studio Desk', N'Single Desk', 1, 110.00, N'TRY', N'available');

IF NOT EXISTS (SELECT 1 FROM [dbo].[Facility] WHERE [Name] = N'Taksim Seminar Hall')
    INSERT INTO [dbo].[Facility] ([Name], [Type], [Capacity], [Price], [Currency], [Status])
    VALUES (N'Taksim Seminar Hall', N'Event Hall', 40, 1600.00, N'TRY', N'available');

IF NOT EXISTS (SELECT 1 FROM [dbo].[Facility] WHERE [Name] = N'Moda Workshop Lounge')
    INSERT INTO [dbo].[Facility] ([Name], [Type], [Capacity], [Price], [Currency], [Status])
    VALUES (N'Moda Workshop Lounge', N'Event Hall', 20, 950.00, N'TRY', N'available');

-- 3. Oda Gorselleri (dbo.FacilityImage)
DECLARE @Room1Id INT = (SELECT TOP 1 [FacilityId] FROM [dbo].[Facility] WHERE [Name] = N'Bosphorus Meeting Room');
DECLARE @Room2Id INT = (SELECT TOP 1 [FacilityId] FROM [dbo].[Facility] WHERE [Name] = N'Galata Focus Room');
DECLARE @Room3Id INT = (SELECT TOP 1 [FacilityId] FROM [dbo].[Facility] WHERE [Name] = N'Karakoy Quiet Desk');
DECLARE @Room4Id INT = (SELECT TOP 1 [FacilityId] FROM [dbo].[Facility] WHERE [Name] = N'Kadikoy Studio Desk');
DECLARE @Room5Id INT = (SELECT TOP 1 [FacilityId] FROM [dbo].[Facility] WHERE [Name] = N'Taksim Seminar Hall');
DECLARE @Room6Id INT = (SELECT TOP 1 [FacilityId] FROM [dbo].[Facility] WHERE [Name] = N'Moda Workshop Lounge');

IF @Room1Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[FacilityImage] WHERE [FacilityId] = @Room1Id AND [ImageUrl] = N'/Content/images/rooms/room1.jpeg')
    INSERT INTO [dbo].[FacilityImage] ([FacilityId], [ImageUrl]) VALUES (@Room1Id, N'/Content/images/rooms/room1.jpeg');

IF @Room2Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[FacilityImage] WHERE [FacilityId] = @Room2Id AND [ImageUrl] = N'/Content/images/rooms/room2.jpeg')
    INSERT INTO [dbo].[FacilityImage] ([FacilityId], [ImageUrl]) VALUES (@Room2Id, N'/Content/images/rooms/room2.jpeg');

IF @Room3Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[FacilityImage] WHERE [FacilityId] = @Room3Id AND [ImageUrl] = N'/Content/images/rooms/room3.jpeg')
    INSERT INTO [dbo].[FacilityImage] ([FacilityId], [ImageUrl]) VALUES (@Room3Id, N'/Content/images/rooms/room3.jpeg');

IF @Room4Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[FacilityImage] WHERE [FacilityId] = @Room4Id AND [ImageUrl] = N'/Content/images/rooms/room4.jpeg')
    INSERT INTO [dbo].[FacilityImage] ([FacilityId], [ImageUrl]) VALUES (@Room4Id, N'/Content/images/rooms/room4.jpeg');

IF @Room5Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[FacilityImage] WHERE [FacilityId] = @Room5Id AND [ImageUrl] = N'/Content/images/rooms/room5.jpeg')
    INSERT INTO [dbo].[FacilityImage] ([FacilityId], [ImageUrl]) VALUES (@Room5Id, N'/Content/images/rooms/room5.jpeg');

IF @Room6Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[FacilityImage] WHERE [FacilityId] = @Room6Id AND [ImageUrl] = N'/Content/images/rooms/room6.jpeg')
    INSERT INTO [dbo].[FacilityImage] ([FacilityId], [ImageUrl]) VALUES (@Room6Id, N'/Content/images/rooms/room6.jpeg');