SELECT Type, COUNT(*) AS RoomCount
FROM dbo.Facility
GROUP BY Type;