# Diagrama ER — Reguemos (`dbReguemos`)

Modelo actual de la base de datos (nomenclatura `Regutb*`).
Desde la migración a ASP.NET Core Identity, `RegutbUsuario` usa `nvarchar(450)` como PK (GUID de Identity).

## Diagrama

```mermaid
erDiagram
    RegutbPais ||--o{ RegutbDepartamento : "tiene"
    RegutbDepartamento ||--o{ RegutbCiudad : "tiene"
    RegutbCiudad ||--o{ RegutbUsuario : "reside_en"
    RegutbPais ||--o{ RegutbRed : "opera_en"
    RegutbCultivo ||--o{ RegutbSensorMeta : "asocia"
    RegutbUsuario ||--o{ RegutbUsuarioRol : "tiene"
    RegutbRol ||--o{ RegutbUsuarioRol : "agrupa"

    RegutbPais {
        int Pais_Id PK
        nvarchar Pais_Nombre
        int Pais_Estado
    }

    RegutbDepartamento {
        int Depo_Id PK
        int Pais_Id FK
        nvarchar Depo_Code
        nvarchar Depo_Nombre
    }

    RegutbCiudad {
        int Ciu_Id PK
        nvarchar Ciu_Nombre
        int Depo_Id FK
        nvarchar Ciu_Cod
    }

    RegutbUsuario {
        nvarchar Usua_Id PK "GUID Identity (450)"
        nvarchar Usua_Nombre
        nvarchar UserName
        nvarchar NormalizedUserName
        nvarchar Email
        nvarchar NormalizedEmail
        nvarchar PasswordHash
        int Ciu_Id FK
        datetime2 Usua_FechaRegistro
        datetime2 Usua_FechaCreacion
        datetime2 Usua_FechaActualizacion
        bit Usua_Activo
    }

    RegutbRol {
        nvarchar Id PK
        nvarchar Name
        nvarchar NormalizedName
    }

    RegutbUsuarioRol {
        nvarchar UserId PK "FK → RegutbUsuario"
        nvarchar RoleId PK "FK → RegutbRol"
    }

    RegutbUsuarioClaim {
        int Id PK
        nvarchar UserId FK
        nvarchar ClaimType
        nvarchar ClaimValue
    }

    RegutbUsuarioLogin {
        nvarchar LoginProvider PK
        nvarchar ProviderKey PK
        nvarchar UserId FK
    }

    RegutbUsuarioToken {
        nvarchar UserId PK "FK"
        nvarchar LoginProvider PK
        nvarchar Name PK
        nvarchar Value
    }

    RegutbRolClaim {
        int Id PK
        nvarchar RoleId FK
        nvarchar ClaimType
        nvarchar ClaimValue
    }

    RegutbRed {
        int Red_Id PK
        nvarchar Red_Nombre
        int Pais_Id FK
    }

    RegutbCultivo {
        int Cult_Id PK
        nvarchar Cult_Nombre
        decimal Cult_CapacidadCampo
        decimal Cult_PorcentajeMaximo
        decimal Cult_DecisionRiego
        bit Cult_Activo
    }

    RegutbSensorMeta {
        int Meta_Id PK
        nvarchar Sens_Nombre UK "serial Visualiti M###"
        int Cult_Id FK
        nvarchar Sens_Finca
        decimal Sens_CCEstimado
        nvarchar Sens_MetodoCC
        datetime2 Sens_FechaEstimacionCC
        bit Meta_Activo
    }

    RegutbLog {
        int Id PK
        nvarchar Message
        nvarchar Level
        datetime TimeStamp
    }
```

## Explicación

### Geografía
- **RegutbPais**: catálogo de países (Colombia, Ecuador, Honduras).
- **RegutbDepartamento**: provincias/departamentos; pertenece a un país (`Pais_Id`).
- **RegutbCiudad**: municipios/cantones; pertenece solo al departamento (`Depo_Id`). El país se obtiene vía Departamento → País.

### Usuarios e Identity
- **RegutbUsuario**: usuario de la app; mapeado a `ApplicationUser : IdentityUser`. La PK `Usua_Id` es un GUID `nvarchar(450)` generado por Identity. Su ubicación es la ciudad (`Ciu_Id`).
- **RegutbRol / RegutbUsuarioRol**: roles Identity (`Admin`, `User`). Sembrados al inicio en `Program.cs`.
- **RegutbUsuarioClaim / RegutbUsuarioLogin / RegutbUsuarioToken / RegutbRolClaim**: tablas auxiliares de Identity.

### Sensores y riego
- **RegutbRed**: red de referencia ligada a un país (p. ej. RED ASORUT, RED ECUADOR, RED HONDURA). El inventario vivo de estaciones está en Visualiti.
- **RegutbCultivo**: parámetros de riego (capacidad de campo, % máximo, % decisión).
- **RegutbSensorMeta**: metadatos Reguemos por serial Visualiti (cultivo, finca, CC estimada). Coordenadas, canales y estado operativo vienen de la API Visualiti.

### Soporte
- **RegutbLog**: logs de aplicación (Serilog).

### Relaciones (FK)
| Desde | Hacia | Columna |
|-------|-------|---------|
| Departamento | País | `Pais_Id` |
| Ciudad | Departamento | `Depo_Id` |
| Usuario | Ciudad | `Ciu_Id` |
| UsuarioRol | Usuario | `UserId` |
| UsuarioRol | Rol | `RoleId` |
| Red | País | `Pais_Id` |
| SensorMeta | Cultivo | `Cult_Id` (nullable) |
