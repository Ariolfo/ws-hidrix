using Reguemos.Application.Common.Interfaces;
using Reguemos.Application.DTOs;
using Reguemos.Application.Services;

namespace Reguemos.Application.Services;

/// <summary>
/// Mapeo de sensores del catálogo a DTOs de API.
/// </summary>
public static class SensorMapper
{
    private static readonly Dictionary<int, int> ChannelDepthCm = new() { { 1, 10 }, { 2, 30 } };

    /// <summary>
    /// Formatea la ubicación textual del sensor.
    /// </summary>
    public static string FormatLocation(PhysicalSensor sensor)
    {
        if (!string.IsNullOrWhiteSpace(sensor.Pais))
        {
            return sensor.Pais;
        }

        var finca = (sensor.Finca ?? string.Empty).Trim();
        return string.IsNullOrEmpty(finca) ? "Ubicación no disponible" : finca;
    }

    /// <summary>
    /// Formatea el nombre del sensor físico.
    /// </summary>
    public static string FormatSensorName(PhysicalSensor sensor) =>
        FormatStationCode(sensor.Serial, sensor.Cultivo, sensor.Pais);

    /// <summary>Código de estación, cultivo y país.</summary>
    public static string FormatStationCode(string code, string? cultivo, string? pais)
    {
        var crop = string.IsNullOrWhiteSpace(cultivo) || cultivo is "No aplica" or "Todos"
            ? "Sin cultivo"
            : cultivo.Trim();
        var country = string.IsNullOrWhiteSpace(pais) ? "Sin país" : pais.Trim();
        return $"{code} · {crop} · {country}";
    }

    /// <summary>
    /// Construye lecturas DTO desde Visualiti.
    /// </summary>
    public static List<ReadingDto> ReadingsFrom(VisualitiReading? reading)
    {
        if (reading is null)
        {
            return [];
        }

        var result = new List<ReadingDto>();
        foreach (var channel in reading.Channels)
        {
            if (!ChannelDepthCm.TryGetValue(channel, out var depth))
            {
                continue;
            }

            result.Add(new ReadingDto
            {
                DepthCm = depth,
                Value = reading.Valores[channel],
                Timestamp = reading.FechaHora,
                Unit = "%",
            });
        }

        return result;
    }

    /// <summary>
    /// Arma la respuesta del sensor físico o lógico.
    /// </summary>
    public static SensorDto ToSensorDto(
        PhysicalSensor sensor,
        string stationId,
        VisualitiReading? reading,
        int? channel = null)
    {
        string sensorId;
        string name;
        double? value;
        List<ReadingDto> readings;

        if (channel is not null)
        {
            sensorId = SensorCatalog.LogicalSensorId(sensor.Serial, channel.Value);
            value = reading?.ValueForChannel(channel.Value);
            readings = ReadingsFrom(reading)
                .Where(r => r.DepthCm == ChannelDepthCm.GetValueOrDefault(channel.Value))
                .ToList();
            name = FormatStationCode(sensorId, sensor.Cultivo, sensor.Pais);
        }
        else
        {
            sensorId = sensor.Serial;
            value = reading?.Volumetrico1;
            readings = ReadingsFrom(reading);
            name = FormatSensorName(sensor);
        }

        var (status, alert) = MoistureStatusInterpreter.Interpret(value, sensor.Cultivo);

        return new SensorDto
        {
            Id = sensorId,
            StationId = stationId,
            Name = name,
            Location = FormatLocation(sensor),
            Status = status,
            Connectivity = sensor.Connectivity,
            Online = sensor.Online,
            HardwareStatus = sensor.HardwareStatus,
            LastReadingAt = reading?.FechaHora ?? DateTimeOffset.UtcNow,
            Readings = readings,
            AlertMessage = alert,
            Latitude = sensor.Latitud,
            Longitude = sensor.Longitud,
            TimeZoneId = sensor.TimeZoneId,
            CropName = string.IsNullOrWhiteSpace(sensor.Cultivo) ? null : sensor.Cultivo,
            CountryName = string.IsNullOrWhiteSpace(sensor.Pais) ? null : sensor.Pais,
        };
    }

    /// <summary>
    /// Expande un sensor físico en sus canales lógicos (M###-1, M###-2, …).
    /// </summary>
    public static IReadOnlyList<SensorDto> ToLogicalSensorDtos(
        PhysicalSensor sensor,
        string stationId,
        VisualitiReading? reading,
        IReadOnlyList<int>? channels = null)
    {
        var channelList = channels;
        IEnumerable<int> sequence;
        if (channelList is { Count: > 0 })
        {
            sequence = channelList;
        }
        else if (sensor.Canales > 0)
        {
            sequence = Enumerable.Range(1, sensor.Canales);
        }
        else
        {
            sequence = Enumerable.Range(1, SensorCatalog.DefaultChannels);
        }

        return sequence.Select(ch => ToSensorDto(sensor, stationId, reading, ch)).ToList();
    }
}
