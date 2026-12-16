namespace Reguemos.Application.DTOs;

/// <summary>Proyecto / grupo de estaciones.</summary>
public sealed class ProjectDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    public string? Description { get; set; }

    /// <summary>Nombre del líder.</summary>
    public string? LeaderName { get; set; }

    /// <summary>Correo del líder.</summary>
    public string? LeaderEmail { get; set; }

    /// <summary>Id de país.</summary>
    public int? CountryId { get; set; }

    /// <summary>Nombre de país.</summary>
    public string? CountryName { get; set; }

    /// <summary>Proyecto activo.</summary>
    public bool Active { get; set; }

    /// <summary>Cantidad de estaciones activas.</summary>
    public int StationCount { get; set; }

    /// <summary>Estaciones guardadas mientras el proyecto está eliminado.</summary>
    public int RetainedStationCount { get; set; }

    /// <summary>Momento UTC en que se eliminó. Null si sigue en el catálogo.</summary>
    public DateTime? DeletedAt { get; set; }

    /// <summary>Momento UTC en que se borra de forma definitiva.</summary>
    public DateTime? PurgeAt { get; set; }
}

/// <summary>Proyecto activo que se puede elegir al registrarse.</summary>
public sealed class ProjectOptionDto
{
    /// <summary>Id.</summary>
    public int Id { get; set; }

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>País.</summary>
    public string? CountryName { get; set; }
}

/// <summary>Crea o actualiza un proyecto.</summary>
public sealed class UpsertProjectRequest
{
    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Descripción.</summary>
    public string? Description { get; set; }

    /// <summary>Nombre del líder.</summary>
    public string LeaderName { get; set; } = string.Empty;

    /// <summary>Correo del líder.</summary>
    public string LeaderEmail { get; set; } = string.Empty;

    /// <summary>Id de país.</summary>
    public int CountryId { get; set; }
}

/// <summary>Activa o inactiva un proyecto.</summary>
public sealed class SetProjectActiveRequest
{
    /// <summary>True para activar.</summary>
    public bool Active { get; set; }
}

/// <summary>Asigna o quita sensores lógicos de un proyecto.</summary>
public sealed class SetProjectStationsRequest
{
    /// <summary>Seriales lógicos Visualiti a dejar asignados (ej. M317-1).</summary>
    public List<string> Serials { get; set; } = [];
}

/// <summary>Sensor lógico con contexto de proyecto para la UI admin.</summary>
public sealed class ProjectStationDto
{
    /// <summary>Serial lógico Visualiti (M###-n).</summary>
    public string Serial { get; set; } = string.Empty;

    /// <summary>Nombre del dispositivo en Visualiti.</summary>
    public string? DeviceName { get; set; }

    /// <summary>Cultivo inferido o de metadatos.</summary>
    public string? CropName { get; set; }

    /// <summary>País.</summary>
    public string? CountryName { get; set; }

    /// <summary>Id de proyecto asignado (null = sin asignar).</summary>
    public int? ProjectId { get; set; }

    /// <summary>Nombre de proyecto.</summary>
    public string? ProjectName { get; set; }
}

/// <summary>Resumen de sensores lógicos por proyecto + sin asignar.</summary>
public sealed class ProjectStationsOverviewDto
{
    /// <summary>Proyectos con sus sensores lógicos.</summary>
    public List<ProjectStationGroupDto> Projects { get; set; } = [];

    /// <summary>Sensores lógicos Visualiti sin proyecto.</summary>
    public List<ProjectStationDto> Unassigned { get; set; } = [];
}

/// <summary>Grupo de sensores lógicos de un proyecto.</summary>
public sealed class ProjectStationGroupDto
{
    /// <summary>Id del proyecto.</summary>
    public int ProjectId { get; set; }

    /// <summary>Nombre del proyecto.</summary>
    public string ProjectName { get; set; } = string.Empty;

    /// <summary>País del proyecto (para agrupar en UI).</summary>
    public string? CountryName { get; set; }

    /// <summary>Sensores lógicos del proyecto.</summary>
    public List<ProjectStationDto> Stations { get; set; } = [];
}

/// <summary>Agricultor (rol User) para selectores admin.</summary>
public sealed class FarmerUserDto
{
    /// <summary>Id Identity.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Nombre.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Correo.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Activo.</summary>
    public bool Active { get; set; }

    /// <summary>Id del país del agricultor.</summary>
    public int? CountryId { get; set; }

    /// <summary>País del agricultor.</summary>
    public string? CountryName { get; set; }
}

/// <summary>Sensor lógico que el usuario actual puede asignar (ej. M317-1).</summary>
public sealed class AssignableStationDto
{
    /// <summary>Serial lógico Visualiti (M###-n).</summary>
    public string Serial { get; set; } = string.Empty;

    /// <summary>Nombre del dispositivo.</summary>
    public string? DeviceName { get; set; }

    /// <summary>Cultivo conocido.</summary>
    public string? CropName { get; set; }

    /// <summary>País de la estación.</summary>
    public string? CountryName { get; set; }

    /// <summary>Id del proyecto al que pertenece la estación física.</summary>
    public int? ProjectId { get; set; }

    /// <summary>Nombre del proyecto.</summary>
    public string? ProjectName { get; set; }
}

/// <summary>Opciones del formulario de asignación, ya filtradas por el líder.</summary>
public sealed class FarmerAssignOptionsDto
{
    /// <summary>True si el usuario no está limitado a un país y un proyecto.</summary>
    public bool Unrestricted { get; set; }

    /// <summary>True si el correo coincide con el líder de un proyecto activo.</summary>
    public bool IsLeader { get; set; }

    /// <summary>Países del líder.</summary>
    public List<string> CountryNames { get; set; } = [];

    /// <summary>Proyectos que lidera.</summary>
    public List<string> ProjectNames { get; set; } = [];

    /// <summary>Agricultores que puede asignar.</summary>
    public List<FarmerUserDto> Farmers { get; set; } = [];

    /// <summary>Sensores lógicos que puede asignar.</summary>
    public List<AssignableStationDto> Stations { get; set; } = [];
}

/// <summary>Listado de asignaciones con el alcance de quien consulta.</summary>
public sealed class FarmerStationListDto
{
    /// <summary>True si puede asignar en cualquier país y proyecto.</summary>
    public bool Unrestricted { get; set; }

    /// <summary>True si es líder de al menos un proyecto.</summary>
    public bool IsLeader { get; set; }

    /// <summary>Países que puede usar al asignar.</summary>
    public List<string> CountryNames { get; set; } = [];

    /// <summary>Proyectos que puede usar al asignar.</summary>
    public List<string> ProjectNames { get; set; } = [];

    /// <summary>Asignaciones visibles.</summary>
    public List<FarmerStationDto> Items { get; set; } = [];
}

/// <summary>Asignación sensor lógico → agricultor.</summary>
public sealed class FarmerStationDto
{
    /// <summary>Id de la asignación.</summary>
    public int Id { get; set; }

    /// <summary>Id del agricultor.</summary>
    public string FarmerId { get; set; } = string.Empty;

    /// <summary>Nombre del agricultor.</summary>
    public string FarmerName { get; set; } = string.Empty;

    /// <summary>Correo del agricultor.</summary>
    public string FarmerEmail { get; set; } = string.Empty;

    /// <summary>Serial lógico Visualiti (M###-n).</summary>
    public string Serial { get; set; } = string.Empty;

    /// <summary>Nombre del dispositivo.</summary>
    public string? DeviceName { get; set; }

    /// <summary>Cultivo desde Visualiti/meta (solo lectura).</summary>
    public string? VisualitiCropName { get; set; }

    /// <summary>True si Visualiti/meta ya aporta cultivo.</summary>
    public bool HasVisualitiCrop { get; set; }

    /// <summary>Cultivo asignado por el experto (si Visualiti no lo trae).</summary>
    public int? CropId { get; set; }

    /// <summary>Nombre del cultivo asignado.</summary>
    public string? CropName { get; set; }

    /// <summary>País resuelto por coordenadas.</summary>
    public string? CountryName { get; set; }

    /// <summary>Id del proyecto (estación o agricultor).</summary>
    public int? ProjectId { get; set; }

    /// <summary>Nombre del proyecto.</summary>
    public string? ProjectName { get; set; }

    /// <summary>El usuario actual puede quitar esta asignación.</summary>
    public bool CanManage { get; set; }
}

/// <summary>Asigna sensor lógico (y cultivo si hace falta) a un agricultor.</summary>
public sealed class AssignFarmerStationRequest
{
    /// <summary>Id del agricultor.</summary>
    public string FarmerId { get; set; } = string.Empty;

    /// <summary>Serial lógico Visualiti (ej. M317-1).</summary>
    public string Serial { get; set; } = string.Empty;

    /// <summary>Cultivo obligatorio si la estación no trae cultivo de Visualiti.</summary>
    public int? CropId { get; set; }
}
