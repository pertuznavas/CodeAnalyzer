# CodeAnalyzer

Analizadores Roslyn y *code fixes* para C# que validan convenciones de backend en proyectos ASP.NET Core: nomenclatura, formato, estructura de módulos, DTOs, fechas, colecciones, autorización y algunos problemas de rendimiento.

Se distribuye como paquete NuGet de desarrollo: las reglas se ejecutan al compilar y en el IDE, sin agregar dependencias en tiempo de ejecución.

## Características

- 35 reglas (`CA001` a `CA035`), agrupadas en nomenclatura, formato, estilo, convención, arquitectura, diseño y rendimiento.
- 11 reglas con corrección automática desde el IDE (bombillo / `Ctrl+.`).
- Configuración por proyecto con `analyzer-config.json`: activar o desactivar reglas, severidad, rutas incluidas y excluidas (con globs), y opciones avanzadas por regla.
- Documentación de cada regla en [`CodeAnalyzer/Docs/Rules`](CodeAnalyzer/Docs/Rules).

## Estructura del repositorio

```text
CodeAnalyzer/            Analizadores (netstandard2.0)
├── Base/                Clase base e interfaz de las reglas
├── Configuration/       Carga de analyzer-config.json
├── Docs/                Documentación de cada regla
├── Registry/            Registro de reglas
├── Rules/               R001…R035
├── RuleIds.cs           IDs de diagnóstico (CA001…CA035)
└── analyzer-config.json Configuración de ejemplo
CodeAnalyzer.CodeFixes/  Code fixes (netstandard2.0)
CodeAnalyzer.Pack/       Proyecto que empaqueta las DLL como NuGet
CodeAnalyzer.Tests/      Pruebas con xUnit y Microsoft.CodeAnalysis.Testing (net10.0)
```

## Instalación

El paquete se publica en GitHub Packages. Agrega el feed (una sola vez por máquina):

```bash
dotnet nuget add source "https://nuget.pkg.github.com/pertuznavas/index.json" --name github-pertuznavas --username <usuario-github> --password <token-con-read:packages>
```

Luego referencia el paquete en el `.csproj` del proyecto a analizar:

```xml
<PackageReference Include="CodeAnalyzer" Version="1.0.7">
  <PrivateAssets>all</PrivateAssets>
  <IncludeAssets>runtime; build; native; contentfiles; analyzers</IncludeAssets>
</PackageReference>
```

## Configuración

Copia [`CodeAnalyzer/analyzer-config.json`](CodeAnalyzer/analyzer-config.json) a la raíz del proyecto y decláralo como `AdditionalFiles`:

```xml
<ItemGroup>
  <AdditionalFiles Include="analyzer-config.json" />
</ItemGroup>
```

Si el archivo no existe o no es válido, todas las reglas quedan activas con severidad `Warning`.

Ejemplo mínimo:

```jsonc
{
  "Enabled": true,
  "DefaultSeverity": "Warning",          // Hidden | Suggestion | Warning | Error
  "IncludePaths": [],                     // vacío = todo el proyecto
  "ExcludePaths": [ "Migrations", "Modules/**/*DependencyInjector.cs" ],
  "Rules": [
    { "RuleId": "CA002", "Severity": "Error" },
    { "RuleId": "CA019", "Enabled": false },
    { "RuleId": "CA033", "ExcludePaths": [ "Config/Database/Configurations" ] }
  ],
  "RuleOptions": {
    "CA001": { "UseDefaultForbiddenNames": true, "ForbiddenNames": [ "tmp" ] }
  }
}
```

El archivo de ejemplo del repositorio documenta todas las opciones con comentarios.

## Reglas

| ID | Regla | Code fix |
| --- | --- | --- |
| [CA001](CodeAnalyzer/Docs/Rules/CA001.md) | Nombre de variable sin significado |  |
| [CA002](CodeAnalyzer/Docs/Rules/CA002.md) | Método asíncrono sin sufijo `Async` | Sí |
| [CA003](CodeAnalyzer/Docs/Rules/CA003.md) | Usar `DateTimeOffset` en lugar de `DateTime` o `DateOnly` |  |
| [CA004](CodeAnalyzer/Docs/Rules/CA004.md) | Convención de nombres para DTOs |  |
| [CA005](CodeAnalyzer/Docs/Rules/CA005.md) | Propiedades de fecha en Request DTO deben tener `[Iso8601UtcDateTime]` |  |
| [CA006](CodeAnalyzer/Docs/Rules/CA006.md) | Tipo de colección incorrecto para la capa |  |
| [CA007](CodeAnalyzer/Docs/Rules/CA007.md) | Estructura de módulo inconsistente |  |
| [CA008](CodeAnalyzer/Docs/Rules/CA008.md) | Falta línea en blanco después del bloque | Sí |
| [CA009](CodeAnalyzer/Docs/Rules/CA009.md) | Falta línea en blanco antes del atributo | Sí |
| [CA010](CodeAnalyzer/Docs/Rules/CA010.md) | Más de una línea en blanco consecutiva |  |
| [CA011](CodeAnalyzer/Docs/Rules/CA011.md) | DTO sin herencia de `DtoBase` |  |
| [CA012](CodeAnalyzer/Docs/Rules/CA012.md) | El nombre del archivo debe coincidir con el nombre de la clase |  |
| [CA013](CodeAnalyzer/Docs/Rules/CA013.md) | Ubicación incorrecta de atributos | Sí |
| [CA014](CodeAnalyzer/Docs/Rules/CA014.md) | El namespace debe declararse con punto y coma | Sí |
| [CA015](CodeAnalyzer/Docs/Rules/CA015.md) | El archivo debe terminar con una línea en blanco | Sí |
| [CA016](CodeAnalyzer/Docs/Rules/CA016.md) | DTO auditable sin herencia de `AuditableDtoBase` |  |
| [CA017](CodeAnalyzer/Docs/Rules/CA017.md) | No debe haber líneas en blanco entre llaves de namespace y clase |  |
| [CA018](CodeAnalyzer/Docs/Rules/CA018.md) | El namespace debe estar aislado | Sí |
| [CA019](CodeAnalyzer/Docs/Rules/CA019.md) | El método debe usar cuerpo de expresión | Sí |
| [CA020](CodeAnalyzer/Docs/Rules/CA020.md) | En DTOs y Domain se debe usar `List` en lugar de arrays |  |
| [CA021](CodeAnalyzer/Docs/Rules/CA021.md) | La firma del método debe iniciar en una sola línea | Sí |
| [CA022](CodeAnalyzer/Docs/Rules/CA022.md) | Debe existir una línea en blanco antes de un `return` |  |
| [CA023](CodeAnalyzer/Docs/Rules/CA023.md) | El tipo vacío debe declararse con `;` | Sí |
| [CA024](CodeAnalyzer/Docs/Rules/CA024.md) | Tipo vacío sin utilidad |  |
| [CA025](CodeAnalyzer/Docs/Rules/CA025.md) | Debe usar extensiones personalizadas del logger | Sí |
| [CA026](CodeAnalyzer/Docs/Rules/CA026.md) | Using innecesario |  |
| [CA027](CodeAnalyzer/Docs/Rules/CA027.md) | Los endpoints que devuelven colecciones deben usar `Response<TData>` |  |
| [CA028](CodeAnalyzer/Docs/Rules/CA028.md) | Propiedad decimal en entidad sin atributo de columna |  |
| [CA029](CodeAnalyzer/Docs/Rules/CA029.md) | La autorización debe usar `[Auth]` y permisos centralizados |  |
| [CA030](CodeAnalyzer/Docs/Rules/CA030.md) | Use `EnumerableExtensions.IsNullOrEmpty` para validar colecciones |  |
| [CA031](CodeAnalyzer/Docs/Rules/CA031.md) | Búsqueda lineal repetida dentro de loop |  |
| [CA032](CodeAnalyzer/Docs/Rules/CA032.md) | Strings repetidos dentro del mismo módulo |  |
| [CA033](CodeAnalyzer/Docs/Rules/CA033.md) | Tipos sin referencias dentro del ensamblado |  |
| [CA034](CodeAnalyzer/Docs/Rules/CA034.md) | Nombre de símbolo sin significado |  |
| [CA035](CodeAnalyzer/Docs/Rules/CA035.md) | Convención general de nombres para símbolos |  |

## Desarrollo

Requisitos: .NET SDK 10.

```bash
dotnet build CodeAnalyzer.slnx
dotnet test CodeAnalyzer.Tests/CodeAnalyzer.Tests.csproj
```

Para agregar una regla:

1. Agrega el ID en `CodeAnalyzer/RuleIds.cs`.
2. Crea la clase en `CodeAnalyzer/Rules/` heredando de `BaseAnalyzerRule`. `RuleRegistry` la descubre automáticamente por reflexión.
3. Si tiene corrección automática, crea el provider en `CodeAnalyzer.CodeFixes/Rules/`.
4. Agrega pruebas en `CodeAnalyzer.Tests/Rules/` y la documentación en `CodeAnalyzer/Docs/Rules/<ID>.md`.

## Publicación

Al subir un tag `vX.Y.Z`, el workflow [`publish-analyzer.yml`](.github/workflows/publish-analyzer.yml) compila, empaqueta y publica esa versión en GitHub Packages:

```bash
git tag v1.0.8
git push origin v1.0.8
```

El paso a paso completo está en [`CodeAnalyzer.Pack/DeployPackageCodeAnalyzer.md`](CodeAnalyzer.Pack/DeployPackageCodeAnalyzer.md).

## Licencia

[MIT](LICENSE)
