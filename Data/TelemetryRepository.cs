
using IoTTelemetryLab.Models;
using IoTTelemetryLab.Contracts;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace IoTTelemetryLab.Data;

public class TelemetryRepository : ITelemetryRepository
{
    private readonly AppDbContext _context;

    public TelemetryRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Device> AddDeviceAsync(
        string name,
        CancellationToken ct = default)
    {
        var device = new Device { Name = name };

        _context.Devices.Add(device);
        await _context.SaveChangesAsync(ct);

        return device;
    }

    // Додавання одного показу з обов'язковим зазначенням кола.
    public async Task<TelemetryRecord> AddReadingAsync(
        int deviceId,
        double value,
        DateTime timestamp,
        string circuit,
        CancellationToken ct = default)
    {
        var record = new TelemetryRecord
        {
            DeviceId = deviceId,
            Value = value,
            Timestamp = timestamp,
            Circuit = circuit
        };

        _context.Records.Add(record);
        await _context.SaveChangesAsync(ct);

        return record;
    }

    // Додавання декількох показів.
    public async Task AddReadingsAsync(
        int deviceId,
        IEnumerable<TelemetryRecord> readings,
        CancellationToken ct = default)
    {
        foreach (var reading in readings)
        {
            reading.DeviceId = deviceId;
            _context.Records.Add(reading);
        }

        await _context.SaveChangesAsync(ct);
    }

    public async Task<List<Device>> GetAllDevicesAsync(
        CancellationToken ct = default)
        => await _context.Devices
            .AsNoTracking()
            .OrderBy(d => d.Id)
            .ToListAsync(ct);

    public async Task<Device?> GetDeviceWithRecordsAsync(
        int id,
        CancellationToken ct = default)
        => await _context.Devices
            .Include(d => d.Records)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<int> CountRecordsAsync(
        int deviceId,
        CancellationToken ct = default)
        => await _context.Records
            .CountAsync(r => r.DeviceId == deviceId, ct);

    public async Task<List<DeviceSummary>> GetSummariesAsync(
        CancellationToken ct = default)
        => await _context.Devices
            .OrderBy(d => d.Id)
            .Select(d => new DeviceSummary(
                d.Id,
                d.Name,
                d.Records.Count))
            .ToListAsync(ct);

    public async Task<bool> RenameDeviceAsync(
        int id,
        string newName,
        CancellationToken ct = default)
    {
        var device = await _context.Devices
            .FirstOrDefaultAsync(d => d.Id == id, ct);

        if (device is null)
            return false;

        device.Name = newName;

        await _context.SaveChangesAsync(ct);

        return true;
    }

    public async Task<bool> DeleteDeviceAsync(
        int id,
        CancellationToken ct = default)
    {
        var device = await _context.Devices
            .FirstOrDefaultAsync(d => d.Id == id, ct);

        if (device is null)
            return false;

        _context.Devices.Remove(device);

        await _context.SaveChangesAsync(ct);

        return true;
    }

    // Основне завдання А: п'ять найбільших показів.
    public async Task<List<double>> GetTopFiveReadingsAsync(
        CancellationToken ct = default)
        => await _context.Records
            .AsNoTracking()
            .OrderByDescending(r => r.Value)
            .Select(r => r.Value)
            .Take(5)
            .ToListAsync(ct);

    // Основне завдання Б: статистика за пристроями та колами.
    public async Task<List<DeviceCircuitSummary>> GetCircuitSummariesAsync(
        CancellationToken ct = default)
        => await _context.Devices
            .AsNoTracking()
            .OrderBy(d => d.Id)
            .Select(d => new DeviceCircuitSummary(
                d.Name,
                d.Records.Count,

                d.Records
                    .Where(r => r.Circuit == "C1")
                    .Select(r => (double?)r.Value)
                    .Average(),

                d.Records
                    .Where(r => r.Circuit == "C2")
                    .Select(r => (double?)r.Value)
                    .Average(),

                d.Records
                    .Where(r => r.Circuit == "C3")
                    .Select(r => (double?)r.Value)
                    .Average()
            ))
            .ToListAsync(ct);

    // Варіант 4, ендпоінт А:
    // найбільші покази для заданого кола.
    public async Task<List<CircuitTopResponse>> GetTopCircuitReadingsAsync(
        string circuit,
        int take,
        CancellationToken ct = default)
    {
        return await (
            from r in _context.Records.AsNoTracking()
            join d in _context.Devices.AsNoTracking()
                on r.DeviceId equals d.Id
            where r.Circuit == circuit
            orderby r.Value descending
            select new CircuitTopResponse(
                r.Id,
                r.DeviceId,
                d.Name,
                r.Circuit,
                r.Value,
                r.Timestamp
            )
        )
        .Take(take)
        .ToListAsync(ct);
    }

    // Варіант 4, ендпоінт Б:
    // статистика всіх пристроїв за заданим колом.
    public async Task<List<DeviceCircuitStatResponse>> GetDeviceCircuitStatsAsync(
        string circuit,
        CancellationToken ct = default)
    {
        return await _context.Devices
            .AsNoTracking()
            .OrderBy(d => d.Id)
            .Select(d => new DeviceCircuitStatResponse(
                d.Id,
                d.Name,
                d.Records.Count(r => r.Circuit == circuit),
                d.Records
                    .Where(r => r.Circuit == circuit)
                    .Select(r => (double?)r.Value)
                    .Average()
            ))
            .ToListAsync(ct);
    }

    public async Task<bool> DeviceExistsAsync(
        int id,
        CancellationToken ct = default)
        => await _context.Devices
            .AnyAsync(d => d.Id == id, ct);

    public async Task<bool> DeviceNameExistsAsync(
        string name,
        int? exceptId = null,
        CancellationToken ct = default)
    {
        var query = _context.Devices
            .Where(d => d.Name == name);

        if (exceptId is not null)
            query = query.Where(d => d.Id != exceptId.Value);

        return await query.AnyAsync(ct);
    }

    public async Task<DeviceSummary?> GetSummaryAsync(
        int id,
        CancellationToken ct = default)
        => await _context.Devices
            .Where(d => d.Id == id)
            .Select(d => new DeviceSummary(
                d.Id,
                d.Name,
                d.Records.Count))
            .FirstOrDefaultAsync(ct);

    public async Task<List<TelemetryRecord>> GetReadingsAsync(
        int deviceId,
        int take,
        CancellationToken ct = default)
        => await _context.Records
            .AsNoTracking()
            .Where(r => r.DeviceId == deviceId)
            .OrderByDescending(r => r.Timestamp)
            .Take(take)
            .ToListAsync(ct);

    public async Task<TelemetryRecord?> GetReadingAsync(
        int deviceId,
        int readingId,
        CancellationToken ct = default)
        => await _context.Records
            .AsNoTracking()
            .FirstOrDefaultAsync(
                r => r.DeviceId == deviceId && r.Id == readingId,
                ct);
}
