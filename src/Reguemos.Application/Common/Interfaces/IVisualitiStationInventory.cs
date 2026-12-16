using Reguemos.Application.Services;

namespace Reguemos.Application.Common.Interfaces;

/// <summary>
/// Inventario de estaciones/sensores construido desde Visualiti (GET /api/devices + meta).
/// Fusiona metadatos locales (finca, cultivo) cuando existen en RegutbSensorMeta.
/// </summary>
public interface IVisualitiStationInventory
{
    /// <summary>
    /// Lista sensores físicos enriquecidos desde Visualiti.
    /// </summary>
    Task<IReadOnlyList<PhysicalSensor>> ListSensorsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reconstruye todo el inventario contra Visualiti (admins, botón refrescar).
    /// </summary>
    Task<IReadOnlyList<PhysicalSensor>> ListSensorsFreshAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Solo las estaciones de esos seriales. No reescribe la caché completa del inventario.
    /// </summary>
    Task<IReadOnlyList<PhysicalSensor>> ListAssignedAsync(
        IReadOnlySet<string> serials,
        bool refresh,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un sensor por serial físico o lógico (M316 / M316-1).
    /// </summary>
    Task<PhysicalSensor?> GetSensorAsync(
        string sensorId,
        CancellationToken cancellationToken = default);
}
