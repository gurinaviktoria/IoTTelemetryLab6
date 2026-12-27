
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using IoTTelemetryLab.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/devices/{deviceId:int}/readings")]
[Authorize]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryRepository _repository;
    private readonly IValidator<CreateReadingRequest> _validator;
    private readonly ILogger<TelemetryController> _logger;

    public TelemetryController(
        ITelemetryRepository repository,
        IValidator<CreateReadingRequest> validator,
        ILogger<TelemetryController> logger)
    {
        _repository = repository;
        _validator = validator;
        _logger = logger;
    }

    // GET api/devices/1/readings?take=20
    [HttpGet]
    public async Task<ActionResult<List<ReadingResponse>>> GetAll(
        int deviceId,
        [Range(1, 500, ErrorMessage = "Параметр take має бути в межах від 1 до 500.")]
        int take = 50,
        CancellationToken ct = default)
    {
        if (!await _repository.DeviceExistsAsync(deviceId, ct))
        {
            return NotFound();
        }

        var records = await _repository.GetReadingsAsync(
            deviceId,
            take,
            ct);

        return records.Select(ToResponse).ToList();
    }

    // GET api/devices/1/readings/42
    [HttpGet("{readingId:int}")]
    public async Task<ActionResult<ReadingResponse>> GetById(
        int deviceId,
        int readingId,
        CancellationToken ct)
    {
        var record = await _repository.GetReadingAsync(
            deviceId,
            readingId,
            ct);

        if (record is null)
        {
            return NotFound();
        }

        return ToResponse(record);
    }

    // POST api/devices/1/readings
    [HttpPost]
    [Authorize(Policy = Policies.CanWriteReadings)]
    public async Task<ActionResult<ReadingResponse>> Create(
        int deviceId,
        CreateReadingRequest request,
        CancellationToken ct)
    {
        // 1. Перевірка вхідних даних через FluentValidation.
        var validation = await _validator.ValidateAsync(request, ct);

        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
            {
                ModelState.AddModelError(
                    error.PropertyName,
                    error.ErrorMessage);
            }

            return ValidationProblem(ModelState);
        }

        // 2. Перевірка доступу користувача до конкретного кола.
        // Адміністратор може додавати покази для будь-якого дозволеного кола.
        // Оператор може працювати лише з колами, зазначеними в його JWT.
        if (!User.IsInRole(Roles.Admin) &&
            !User.HasClaim("circuit", request.Circuit!))
        {
            _logger.LogWarning(
                "Користувач {UserName} не має доступу до кола {Circuit}",
                User.Identity?.Name,
                request.Circuit);

            return Forbid();
        }

        // 3. Перевірка існування пристрою.
        if (!await _repository.DeviceExistsAsync(deviceId, ct))
        {
            return NotFound();
        }

        // 4. Збереження показу.
        var timestamp = request.Timestamp ?? DateTime.UtcNow;

        var record = await _repository.AddReadingAsync(
            deviceId,
            request.Value!.Value,
            timestamp,
            request.Circuit!,
            ct);

        _logger.LogInformation(
            "Додано показ {ReadingId} пристрою {DeviceId} для кола {Circuit}",
            record.Id,
            deviceId,
            record.Circuit);

        // 5. Повернення HTTP 201 Created.
        return CreatedAtAction(
            nameof(GetById),
            new
            {
                deviceId,
                readingId = record.Id
            },
            ToResponse(record));
    }

    // Перетворення сутності TelemetryRecord на ReadingResponse.
    private static ReadingResponse ToResponse(TelemetryRecord r)
    {
        return new ReadingResponse(
            r.Id,
            r.DeviceId,
            r.Value,
            r.Timestamp,
            r.Circuit);
    }
}
