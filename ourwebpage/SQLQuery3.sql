SELECT
    f.FacilityId,
    f.Name,
    COUNT(o.HourId) AS OperatingHourCount
FROM dbo.Facility f
LEFT JOIN dbo.OperatingHour o
    ON f.FacilityId = o.FacilityId
GROUP BY f.FacilityId, f.Name
ORDER BY f.FacilityId;