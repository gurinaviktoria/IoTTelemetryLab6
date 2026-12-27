namespace IoTTelemetryLab.Models;

public record DeviceCircuitSummary(
    string Name,
    int RecordsCount,
    double? AverageC1,
    double? AverageC2,
    double? AverageC3
);