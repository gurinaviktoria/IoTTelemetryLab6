using System;

namespace IoTTelemetryLab.Contracts;

public record CreateReadingRequest(
    double? Value,
    DateTime? Timestamp,
    string? Circuit);

public record ReadingResponse(
    int Id,
    int DeviceId,
    double Value,
    DateTime Timestamp,
    string Circuit);

// Найбільші покази заданого кола
public record CircuitTopResponse(
    int Id,
    int DeviceId,
    string DeviceName,
    string Circuit,
    double Value,
    DateTime Timestamp);

// Статистика пристрою за заданим колом
public record DeviceCircuitStatResponse(
    int DeviceId,
    string DeviceName,
    int Count,
    double? Average);