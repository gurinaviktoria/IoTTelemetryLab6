// Data/IUserRepository.cs
using IoTTelemetryLab.Models;
using System.Threading.Tasks;
using System.Threading;

namespace IoTTelemetryLab.Data;

public interface IUserRepository
{
    Task<AppUser?> FindByUserNameAsync(string userName, CancellationToken ct = default);
    Task<bool> UserNameExistsAsync(string userName, CancellationToken ct = default);
    Task AddAsync(AppUser user, CancellationToken ct = default);
}