
using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using IoTTelemetryLab.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // Будь-який автентифікований користувач
public class DevicesController : ControllerBase
{
    private readonly ITelemetryRepository _repository;
    private readonly ILogger<DevicesController> _logger;

    public DevicesController(
        ITelemetryRepository repository,
        ILogger<DevicesController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    // GET api/devices
    [HttpGet]
    public async Task<ActionResult<List<DeviceSummary>>> GetAll(
        CancellationToken ct)
    {
        return await _repository.GetSummariesAsync(ct);
    }

    // GET api/devices/circuit-stats?circuit=C1
    // Статистика всіх пристроїв за заданим колом
    [HttpGet("circuit-stats")]
    public async Task<ActionResult<List<DeviceCircuitStatResponse>>> GetCircuitStats(
        [FromQuery] string? circuit,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(circuit))
        {
            return BadRequest("Необхідно вказати коло (circuit).");
        }

        var result = await _repository.GetDeviceCircuitStatsAsync(
            circuit.Trim(), ct);

        return Ok(result);
    }

    // GET api/devices/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DeviceSummary>> GetById(
        int id,
        CancellationToken ct)
    {
        var summary = await _repository.GetSummaryAsync(id, ct);

        if (summary is null)
        {
            return NotFound();
        }

        return summary;
    }

    // POST api/devices
    // Тіло: { "name": "sensor-21" }
    [HttpPost]
    [Authorize(Roles = Roles.Admin)] // Лише адміністратор
    public async Task<ActionResult<DeviceSummary>> Create(
        DeviceNameRequest request,
        CancellationToken ct)
    {
        var name = request.Name.Trim();

        if (await _repository.DeviceNameExistsAsync(name, ct: ct))
        {
            _logger.LogWarning(
                "Спроба створити пристрій із наявною назвою {DeviceName}",
                name);

            return Problem(
                title: "Конфлікт даних",
                detail: $"Пристрій '{name}' уже існує.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var device = await _repository.AddDeviceAsync(name, ct);

        _logger.LogInformation(
            "Створено пристрій {DeviceId} з назвою {DeviceName}",
            device.Id,
            device.Name);

        var response = new DeviceSummary(
            device.Id,
            device.Name,
            0);

        return CreatedAtAction(
            nameof(GetById),
            new { id = device.Id },
            response);
    }

    // PUT api/devices/5
    // Тіло: { "name": "new-name" }
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)] // Лише адміністратор
    public async Task<IActionResult> Rename(
        int id,
        DeviceNameRequest request,
        CancellationToken ct)
    {
        var name = request.Name.Trim();

        if (await _repository.DeviceNameExistsAsync(name, id, ct))
        {
            _logger.LogWarning(
                "Спроба перейменувати пристрій {DeviceId} у наявну назву {DeviceName}",
                id,
                name);

            return Problem(
                title: "Конфлікт даних",
                detail: $"Пристрій '{name}' уже існує.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var found = await _repository.RenameDeviceAsync(id, name, ct);

        if (!found)
        {
            return NotFound();
        }

        _logger.LogInformation(
            "Пристрій {DeviceId} перейменовано на {DeviceName}",
            id,
            name);

        return NoContent();
    }

    // DELETE api/devices/5
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)] // Лише адміністратор
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken ct)
    {
        var deleted = await _repository.DeleteDeviceAsync(id, ct);

        if (!deleted)
        {
            return NotFound();
        }

        _logger.LogInformation(
            "Видалено пристрій {DeviceId} разом з його показами",
            id);

        return NoContent();
    }
}
