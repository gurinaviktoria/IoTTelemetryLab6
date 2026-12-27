
using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using System;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/stats/circuits")]
public class CircuitController : ControllerBase
{
    private readonly ITelemetryRepository _repository;

    public CircuitController(ITelemetryRepository repository)
    {
        _repository = repository;
    }

    // GET api/stats/circuits/C1/top?take=5
    [HttpGet("{circuit:length(2)}/top")]
    public async Task<ActionResult<List<CircuitTopResponse>>> GetTop(
        string circuit,
        int take = 5,
        CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 500);

        var result = await _repository.GetTopCircuitReadingsAsync(
            circuit, take, ct);

        return Ok(result);
    }
}
