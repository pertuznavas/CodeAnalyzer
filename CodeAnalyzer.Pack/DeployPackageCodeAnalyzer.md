# Publicación del paquete `CodeAnalyzer`

## Propósito

Este documento deja el paso a paso completo para publicar el paquete privado `CodeAnalyzer` en GitHub Packages, de forma que cualquier persona que reciba el proyecto pueda repetir el proceso sin depender de conocimiento previo.

## Datos base

- **Repositorio:** `https://github.com/pertuznavas/CodeAnalyzer`
- **Owner del feed:** `pertuznavas`
- **Feed NuGet privado:** `https://nuget.pkg.github.com/pertuznavas/index.json`
- **Paquete publicado:** `CodeAnalyzer`

---

## 1. Estructura del repositorio

Los proyectos involucrados son:

- `CodeAnalyzer/CodeAnalyzer.csproj`
- `CodeAnalyzer.CodeFixes/CodeAnalyzer.CodeFixes.csproj`
- `CodeAnalyzer.Pack/CodeAnalyzer.Pack.csproj`

### Qué hace cada uno

- `CodeAnalyzer`: contiene los analyzers.
- `CodeAnalyzer.CodeFixes`: contiene los code fixes.
- `CodeAnalyzer.Pack`: empaqueta las DLL anteriores como paquete NuGet.

---

## 2. Configuración del proyecto de empaque

El archivo `CodeAnalyzer.Pack/CodeAnalyzer.Pack.csproj` debe tener esta lógica:

- `IncludeBuildOutput=false`
- `IsPackable=true`
- `GeneratePackageOnBuild=false`
- incluir `README.md`
- incluir manualmente las DLL del analyzer y code fixes en `analyzers/dotnet/cs`

### Ejemplo de `CodeAnalyzer.Pack.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <IncludeBuildOutput>false</IncludeBuildOutput>
    <IsPackable>true</IsPackable>

    <PackageId>CodeAnalyzer</PackageId>
    <Version>1.0.0</Version>
    <Authors>OPertuz</Authors>
    <Description>Roslyn analyzers and code fixes for backend conventions.</Description>
    <PackageTags>roslyn analyzer codefix csharp</PackageTags>
    <PackageReadmeFile>README.md</PackageReadmeFile>
    <PackageLicenseExpression>MIT</PackageLicenseExpression>
    <DevelopmentDependency>true</DevelopmentDependency>
    <GeneratePackageOnBuild>false</GeneratePackageOnBuild>
    <NoWarn>$(NoWarn);NU5128</NoWarn>
    <RepositoryUrl>https://github.com/pertuznavas/CodeAnalyzer</RepositoryUrl>
    <RepositoryType>git</RepositoryType>
  </PropertyGroup>

  <ItemGroup>
    <None Include="README.md" Pack="true" PackagePath="\" />

    <None Include="..\CodeAnalyzer\bin\$(Configuration)\netstandard2.0\CodeAnalyzer.dll"
          Pack="true"
          PackagePath="analyzers/dotnet/cs" />

    <None Include="..\CodeAnalyzer.CodeFixes\bin\$(Configuration)\netstandard2.0\CodeAnalyzer.CodeFixes.dll"
          Pack="true"
          PackagePath="analyzers/dotnet/cs" />
  </ItemGroup>

</Project>
```

---

## 3. Workflow de publicación

Crear el archivo:

`.github/workflows/publish-analyzer.yml`

### Contenido

```yaml
name: Publish CodeAnalyzer Package

on:
  push:
    tags:
      - 'v*.*.*'

permissions:
  contents: read
  packages: write

jobs:
  publish:
    runs-on: ubuntu-latest

    steps:
      - name: Checkout repository
        uses: actions/checkout@v5

      - name: Setup .NET SDK
        uses: actions/setup-dotnet@v5
        with:
          dotnet-version: '10.0.x'

      - name: Restore solution
        run: dotnet restore

      - name: Run tests
        run: dotnet test CodeAnalyzer.Tests/CodeAnalyzer.Tests.csproj --configuration Release --no-restore

      - name: Build analyzer project
        run: dotnet build CodeAnalyzer/CodeAnalyzer.csproj --configuration Release --no-restore

      - name: Build code fixes project
        run: dotnet build CodeAnalyzer.CodeFixes/CodeAnalyzer.CodeFixes.csproj --configuration Release --no-restore

      - name: Build pack project
        run: dotnet build CodeAnalyzer.Pack/CodeAnalyzer.Pack.csproj --configuration Release --no-restore

      - name: Show analyzer outputs
        run: |
          ls -R CodeAnalyzer/bin/Release || true
          ls -R CodeAnalyzer.CodeFixes/bin/Release || true
          ls -R CodeAnalyzer.Pack/bin/Release || true

      - name: Pack NuGet package
        run: dotnet pack CodeAnalyzer.Pack/CodeAnalyzer.Pack.csproj --configuration Release --no-build --output ./artifacts /p:Version=${GITHUB_REF_NAME#v}

      - name: Show generated package
        run: ls -R ./artifacts

      - name: Add GitHub Packages source
        run: dotnet nuget add source --username ${{ github.actor }} --password ${{ secrets.GITHUB_TOKEN }} --store-password-in-clear-text --name github "https://nuget.pkg.github.com/pertuznavas/index.json"

      - name: Publish package to GitHub Packages
        run: dotnet nuget push "./artifacts/*.nupkg" --source github --skip-duplicate
```

---

## 4. Por qué `GeneratePackageOnBuild` debe estar en `false`

Si `GeneratePackageOnBuild=true`, el `dotnet build` del proyecto de empaque puede intentar empaquetar antes de que existan las DLL de:

- `CodeAnalyzer`
- `CodeAnalyzer.CodeFixes`

Eso provoca errores como:

- rutas inexistentes en `bin/Release/...`
- fallos durante `pack` en el paso de `build`

Por eso se separa:

1. restore
2. tests
3. build de proyectos fuente
4. build del proyecto pack
5. `dotnet pack`

---

## 5. Subir cambios del proyecto y del workflow

```bash
git add CodeAnalyzer.Pack/CodeAnalyzer.Pack.csproj .github/workflows/publish-analyzer.yml
git commit -m "Configure analyzer package publishing"
git push
```

---

## 6. Publicar una nueva versión

La forma normal de publicar es creando un **tag nuevo**.

### Ejemplo

```bash
git tag v1.0.2
git push origin v1.0.2
```

Esto dispara el workflow y publica la versión `1.0.2`.

---

## 7. Si no se quiere cambiar la versión: borrar y recrear el mismo tag

> Esto es posible, pero no es lo ideal si esa versión ya fue usada por otras personas o entornos.

### Borrar tag local

```bash
git tag -d v1.0.2
```

### Borrar tag remoto

```bash
git push origin :refs/tags/v1.0.2
```

### Crear el mismo tag otra vez

```bash
git tag v1.0.2
git push origin v1.0.2
```

### Recomendación

Si el paquete ya fue consumido, es mejor publicar una nueva versión, por ejemplo:

```bash
git tag v1.0.3
git push origin v1.0.3
```

---

## 8. Verificar publicación

Después de que el workflow termine correctamente:

1. ir a GitHub
2. abrir el owner `pertuznavas`
3. abrir la sección **Packages**
4. verificar que exista `CodeAnalyzer`
5. validar la versión publicada

---

## 9. Problemas comunes

### Error: no encuentra rutas en `bin/Release/...`

Causa probable:
- no se compiló `CodeAnalyzer`
- no se compiló `CodeAnalyzer.CodeFixes`
- `GeneratePackageOnBuild` estaba en `true`

### Error: 401 o problemas al publicar

Causa probable:
- permisos faltantes en el workflow
- no está `packages: write`
- feed incorrecto
- token no disponible en Actions

### Warning sobre Node.js 20 en Actions

No era la causa principal del error de publicación, pero se corrigió usando:

- `actions/checkout@v5`
- `actions/setup-dotnet@v5`

---

## 10. Resumen corto del flujo final

1. Configurar `CodeAnalyzer.Pack.csproj`
2. Asegurar `GeneratePackageOnBuild=false`
3. Crear workflow de publicación
4. Hacer `push` del workflow y cambios del proyecto
5. Crear tag `vX.Y.Z`
6. Hacer `push` del tag
7. Verificar el paquete en GitHub Packages

---

## 11. Comandos rápidos

### Publicar nueva versión

```bash
git add .
git commit -m "Cambios previos a publicación"
git push
git tag v1.0.2
git push origin v1.0.2
```

### Recrear mismo tag

```bash
git tag -d v1.0.2
git push origin :refs/tags/v1.0.2
git tag v1.0.2
git push origin v1.0.2
```
