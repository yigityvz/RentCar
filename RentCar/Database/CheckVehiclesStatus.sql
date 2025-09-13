-- Vehicles tablosunun mevcut durumunu kontrol et
SELECT 
    Id,
    Plate,
    Brand,
    Model,
    Status,
    CurrentBranchId
FROM Vehicles
LIMIT 10;

-- Vehicles tablosunun sütun yapısını kontrol et
DESCRIBE Vehicles;
