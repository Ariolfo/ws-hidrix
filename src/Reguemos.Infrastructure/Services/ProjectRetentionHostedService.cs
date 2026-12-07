using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Reguemos.Application.Common.Interfaces;

namespace Reguemos.Infrastructure.Services;

/// <summary>Borra los proyectos cuya eliminación recuperable superó 30 días.</summary>
public sealed class ProjectRetentionHostedService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ProjectRetentionHostedService> _logger;

    /// <summary>Inicializa el servicio.</summary>
    public ProjectRetentionHostedService(
        IServiceScopeFactory scopes,
        ILogger<ProjectRetentionHostedService> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await PurgeSafeAsync(stoppingToken);
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await PurgeSafeAsync(stoppingToken);
        }
    }

    private async Task PurgeSafeAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var assignments = scope.ServiceProvider.GetRequiredService<IStationAssignmentService>();
            var removed = await assignments.PurgeExpiredProjectsAsync(cancellationToken);
            if (removed > 0)
            {
                _logger.LogInformation("Proyectos eliminados de forma definitiva: {Count}", removed);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Apagado del host.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudieron purgar los proyectos vencidos");
        }
    }
}
