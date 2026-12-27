using IoTTelemetryLab.Models;
using IoTTelemetryLab.Processing;

namespace IoTTelemetryLab.Data;

public static class DeviceSeeder
{
    // Індивідуальне поле варіанта 4
    private static readonly string[] Circuits = { "C1", "C2", "C3" };

    public static async Task<int> SeedAsync(
        ITelemetryRepository repository,
        string deviceName,
        int readingCount,
        double minValue,
        double maxValue,
        CancellationToken ct = default)
    {
        // 1. Створюємо пристрій через репозиторій
        var device = await repository.AddDeviceAsync(deviceName, ct);

        // 2. Генеруємо початкові покази
        var raw = TelemetryGenerator.GenerateRawBatch(
            deviceName,
            readingCount,
            minValue,
            maxValue
        );

        // 3. Очищаємо некоректні покази
        var cleaned = TelemetryCleaner.RemoveInvalid(raw).ToList();

        // 4. Створюємо записи з індивідуальним полем Circuit
        var records = cleaned.Select(r => new TelemetryRecord
        {
            Value = r.Value,
            Timestamp = r.Timestamp,
            Circuit = Circuits[Random.Shared.Next(Circuits.Length)]
        }).ToList();

        // 5. Зберігаємо покази через репозиторій
        await repository.AddReadingsAsync(device.Id, records, ct);

        // 6. Повертаємо кількість збережених показів
        return records.Count;
    }
}
