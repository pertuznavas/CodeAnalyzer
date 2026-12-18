# CodeAnalyzer Rules

Este sitio documenta las reglas `CA` del analizador `CodeAnalyzer`.

## Uso desde el analizador

Cada diagnóstico incluye un `helpLinkUri` que apunta a la página de su regla en este repositorio:

```csharp
helpLinkUri: $"https://github.com/pertuznavas/CodeAnalyzer/blob/main/CodeAnalyzer/Docs/Rules/{RuleId}.md"
```

## Reglas

- [CA001](Rules/CA001.md) Nombre de variable sin significado
- [CA002](Rules/CA002.md) Método asíncrono sin sufijo `Async`
- [CA003](Rules/CA003.md) Usar `DateTimeOffset` en lugar de `DateTime` o `DateOnly`
- [CA004](Rules/CA004.md) Convención de nombres para DTOs
- [CA005](Rules/CA005.md) Propiedades de fecha en Request DTO deben tener `[Iso8601UtcDateTime]`
- [CA006](Rules/CA006.md) Tipo de colección incorrecto para la capa
- [CA007](Rules/CA007.md) Estructura de módulo inconsistente
- [CA008](Rules/CA008.md) Falta línea en blanco después del bloque
- [CA009](Rules/CA009.md) Falta línea en blanco antes del atributo
- [CA010](Rules/CA010.md) Más de una línea en blanco consecutiva
- [CA011](Rules/CA011.md) DTO sin herencia de `DtoBase`
- [CA012](Rules/CA012.md) El nombre del archivo debe coincidir con el nombre de la clase
- [CA013](Rules/CA013.md) Ubicación incorrecta de atributos
- [CA014](Rules/CA014.md) El namespace debe declararse con punto y coma
- [CA015](Rules/CA015.md) El archivo debe terminar con una línea en blanco
- [CA016](Rules/CA016.md) DTO auditable sin herencia de `AuditableDtoBase`
- [CA017](Rules/CA017.md) No debe haber líneas en blanco entre llaves de namespace y clase
- [CA018](Rules/CA018.md) El namespace debe estar aislado
- [CA019](Rules/CA019.md) El método debe usar cuerpo de expresión
- [CA020](Rules/CA020.md) En DTOs y Domain se debe usar `List` en lugar de arrays
- [CA021](Rules/CA021.md) La firma del método debe iniciar en una sola línea
- [CA022](Rules/CA022.md) Debe existir una línea en blanco antes de un `return`
- [CA023](Rules/CA023.md) El tipo vacío debe declararse con `;`
- [CA024](Rules/CA024.md) Tipo vacío sin utilidad
- [CA025](Rules/CA025.md) Debe usar extensiones personalizadas del logger
- [CA026](Rules/CA026.md) Using innecesario
- [CA027](Rules/CA027.md) Los endpoints que devuelven colecciones deben usar `Response<TData>`
- [CA028](Rules/CA028.md) Propiedad decimal en entidad sin atributo de columna
- [CA029](Rules/CA029.md) La autorización debe usar `[Auth]` y permisos centralizados
- [CA030](Rules/CA030.md) Use `EnumerableExtensions.IsNullOrEmpty` para validar colecciones
- [CA031](Rules/CA031.md) Búsqueda lineal repetida dentro de loop
- [CA032](Rules/CA032.md) Strings repetidos dentro del mismo módulo
- [CA033](Rules/CA033.md) Tipos sin referencias dentro del ensamblado
- [CA034](Rules/CA034.md) Nombre de símbolo sin significado
- [CA035](Rules/CA035.md) Convención general de nombres para símbolos

## Publicación

La guía paso a paso está en [DeployPackageCodeAnalyzer.md](../../CodeAnalyzer.Pack/DeployPackageCodeAnalyzer.md).
