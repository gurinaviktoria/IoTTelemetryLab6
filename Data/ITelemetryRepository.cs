// Data/ITelemetryRepository.cs
using IoTTelemetryLab.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using IoTTelemetryLab.Contracts;

namespace IoTTelemetryLab.Data;

public interface ITelemetryRepository
{
    Task<Device> AddDeviceAsync(string name, CancellationToken ct = default);
    Task AddReadingsAsync(int deviceId, IEnumerable<TelemetryRecord> readings, CancellationToken ct = default);

    Task<List<Device>> GetAllDevicesAsync(CancellationToken ct = default);
    Task<Device?> GetDeviceWithRecordsAsync(int id, CancellationToken ct = default);
    Task<int> CountRecordsAsync(int deviceId, CancellationToken ct = default);
    Task<List<DeviceSummary>> GetSummariesAsync(CancellationToken ct = default);

    Task<bool> RenameDeviceAsync(int id, string newName, CancellationToken ct = default);
    Task<bool> DeleteDeviceAsync(int id, CancellationToken ct = default);

    // Завдання А: п'ять найбільших показів
    Task<List<double>> GetTopFiveReadingsAsync(CancellationToken ct = default);

    // Завдання Б: статистика за пристроями та колами
    Task<List<DeviceCircuitSummary>> GetCircuitSummariesAsync(CancellationToken ct = default);
    Task<bool> DeviceExistsAsync(int id, CancellationToken ct = default);
    Task<bool> DeviceNameExistsAsync(string name, int? exceptId = null, CancellationToken ct = default);
    Task<DeviceSummary?> GetSummaryAsync(int id, CancellationToken ct = default);
    Task<List<TelemetryRecord>> GetReadingsAsync(int deviceId, int take, CancellationToken ct = default);
    Task<TelemetryRecord?> GetReadingAsync(int deviceId, int readingId, CancellationToken ct = default);
    Task<TelemetryRecord> AddReadingAsync(
    int deviceId,
    double value,
    DateTime timestamp,
    string circuit,
    CancellationToken ct = default);
    // Варіант 4, ендпоінт А: найбільші покази заданого кола
    Task<List<CircuitTopResponse>> GetTopCircuitReadingsAsync(
        string circuit,
        int take,
        CancellationToken ct = default);

    // Варіант 4, ендпоінт Б: статистика всіх пристроїв за заданим колом
    Task<List<DeviceCircuitStatResponse>> GetDeviceCircuitStatsAsync(
        string circuit,
        CancellationToken ct = default);
}