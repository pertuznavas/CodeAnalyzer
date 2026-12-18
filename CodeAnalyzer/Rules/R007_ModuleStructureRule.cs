using CodeAnalyzer.Base;
using CodeAnalyzer.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CodeAnalyzer.Rules;

/// <summary>
/// R007 – Valida la estructura base de cada módulo bajo <c>Modules/{NombreModulo}/</c>,
/// distinguiendo entre carpetas obligatorias, carpetas opcionales y carpetas con nombre
/// o ubicación inválidos.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ModuleStructureRule : BaseAnalyzerRule
{
    public override string RuleId => RuleIds.R007;
    public override string Title => "Estructura de módulo inconsistente";
    public override string MessageFormat => "El módulo '{0}' tiene una inconsistencia de estructura: {1}";
    public override string Description =>
        "Cada módulo bajo Modules/ debe respetar la estructura estándar del proyecto. " +
        "La regla valida carpetas obligatorias, nombres normalizados en plural y la ubicación " +
        "correcta de carpetas utilitarias como Utils/Configs, Utils/Constants y Utils/Mocks.";
    public override string Category => "Diseño";

    private static readonly FolderRule[] RootFolderRules =
    [
        new("Contracts", true, "Contract"),
        new("Controllers", true, "Controller"),
        new("Dtos", true, "DTOs", "Dto", "DTO"),
        new("Entities", true, "Entity"),
        new("Mappers", true, "Mapper"),
        new("Repositories", true, "Repository"),
        new("Services", true, "Service"),
        new("Domains", false, "Domain"),
        new("Enums", false, "Enum"),
        new("Utils", false, "Util"),
    ];

    private static readonly FolderRule[] DtoSubfolderRules =
    [
        new("Requests", false, "Request"),
        new("Responses", false, "Response"),
    ];

    private static readonly FolderRule[] UtilsSubfolderRules =
    [
        new("Configs", false, "Config"),
        new("Constants", false, "Constant"),
        new("Mocks", false, "Mock"),
    ];

    public override void Register(CompilationStartAnalysisContext context, AnalyzerSettings settings)
    {
        // Esta regla opera a nivel de compilación completa; ver RegisterGlobal.
    }

    public override void RegisterGlobal(AnalysisContext context, AnalyzerSettings settings)
    {
        RegisterCompilationAction(context, (ctx, loadedSettings, descriptor) =>
            AnalyzeStructure(ctx, descriptor, loadedSettings));
    }

    private static void AnalyzeStructure(
        CompilationAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        AnalyzerSettings settings)
    {
        var modules = BuildModuleMap(ctx.Compilation);

        foreach (var module in FilterByConfiguredPath(modules.Values, settings, RuleIds.R007, module => module.ModulePath))
        {
            AnalyzeRootFolders(ctx, descriptor, module);
            AnalyzeDtosSubfolders(ctx, descriptor, module);
            AnalyzeUtilsSubfolders(ctx, descriptor, module);
        }
    }

    private static void AnalyzeRootFolders(
        CompilationAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        ModuleInfo module)
    {
        foreach (var rule in RootFolderRules)
        {
            var matches = module.RootDirectories
                .Where(observation => MatchFolderName(observation.Name, rule) != FolderMatch.None)
                .ToArray();

            foreach (var match in matches.Where(match => !string.Equals(match.Name, rule.CanonicalName, StringComparison.Ordinal)))
            {
                ReportRename(
                    ctx,
                    descriptor,
                    match.Location,
                    module.ModuleName,
                    match.Name,
                    rule.CanonicalName);
            }

            if (rule.IsRequired && matches.Length == 0)
            {
                ReportMissing(ctx, descriptor, module.AnchorLocation, module.ModuleName, rule.CanonicalName);
            }
        }
    }

    private static void AnalyzeDtosSubfolders(
        CompilationAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        ModuleInfo module)
    {
        var dtosRoot = module.RootDirectories
            .FirstOrDefault(observation => string.Equals(observation.Name, "Dtos", StringComparison.Ordinal));

        if (dtosRoot is null)
            return;

        var dtosChildren = module.DirectChildrenOf("Dtos").ToArray();
        var rootDtoFiles = module.DirectFilesOf("Dtos").ToArray();
        var requestFolderRequired = rootDtoFiles.Any(file => HasDtoSuffix(file.NameWithoutExtension, "Request"));
        var responseFolderRequired = rootDtoFiles.Any(file => HasDtoSuffix(file.NameWithoutExtension, "Response"));

        foreach (var rule in DtoSubfolderRules)
        {
            var matches = dtosChildren
                .Where(observation => MatchFolderName(observation.Name, rule) != FolderMatch.None)
                .ToArray();

            foreach (var match in matches.Where(match => !string.Equals(match.Name, rule.CanonicalName, StringComparison.Ordinal)))
            {
                ReportRename(
                    ctx,
                    descriptor,
                    match.Location,
                    module.ModuleName,
                    $"Dtos/{match.Name}",
                    $"Dtos/{rule.CanonicalName}");
            }

            var isConditionallyRequired =
                string.Equals(rule.CanonicalName, "Requests", StringComparison.Ordinal) && requestFolderRequired
                || string.Equals(rule.CanonicalName, "Responses", StringComparison.Ordinal) && responseFolderRequired;

            if ((rule.IsRequired || isConditionallyRequired) && matches.Length == 0)
            {
                var reason = isConditionallyRequired
                    ? $"falta la carpeta obligatoria 'Dtos/{rule.CanonicalName}' porque existen DTOs directos en 'Dtos' con sufijo '{GetDtoSuffix(rule.CanonicalName)}'."
                    : $"falta la carpeta obligatoria 'Dtos/{rule.CanonicalName}'.";

                ReportIssue(ctx, descriptor, dtosRoot.Location, module.ModuleName, reason);
            }
        }
    }

    private static void AnalyzeUtilsSubfolders(
        CompilationAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        ModuleInfo module)
    {
        var utilsRule = RootFolderRules.Single(rule => string.Equals(rule.CanonicalName, "Utils", StringComparison.Ordinal));
        var utilsLikeRoots = module.RootDirectories
            .Where(observation => MatchFolderName(observation.Name, utilsRule) != FolderMatch.None)
            .ToArray();

        foreach (var rule in UtilsSubfolderRules)
        {
            foreach (var observation in module.Directories)
            {
                if (MatchFolderName(observation.Name, rule) == FolderMatch.None)
                    continue;

                if (observation.IsDirectChildOf("Utils"))
                {
                    if (!string.Equals(observation.Name, rule.CanonicalName, StringComparison.Ordinal))
                    {
                        ReportRename(
                            ctx,
                            descriptor,
                            observation.Location,
                            module.ModuleName,
                            observation.RelativePath,
                            $"Utils/{rule.CanonicalName}");
                    }

                    continue;
                }

                if (observation.Segments.Length == 2
                    && utilsLikeRoots.Any(root => string.Equals(root.Name, observation.Segments[0], StringComparison.Ordinal))
                    && !string.Equals(observation.Name, rule.CanonicalName, StringComparison.Ordinal))
                {
                    ReportRename(
                        ctx,
                        descriptor,
                        observation.Location,
                        module.ModuleName,
                        observation.RelativePath,
                        $"Utils/{rule.CanonicalName}");
                    continue;
                }

                if (observation.Segments.Length == 2
                    && utilsLikeRoots.Any(root => string.Equals(root.Name, observation.Segments[0], StringComparison.Ordinal)))
                {
                    continue;
                }

                ReportRelocation(
                    ctx,
                    descriptor,
                    observation.Location,
                    module.ModuleName,
                    observation.RelativePath,
                    $"Utils/{rule.CanonicalName}");
            }
        }
    }

    private static void ReportMissing(
        CompilationAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        Location location,
        string moduleName,
        string expectedPath)
    {
        ReportIssue(ctx, descriptor, location, moduleName, $"falta la carpeta obligatoria '{expectedPath}'.");
    }

    private static void ReportRename(
        CompilationAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        Location location,
        string moduleName,
        string actualPath,
        string expectedPath)
    {
        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            location,
            moduleName,
            $"la carpeta '{actualPath}' debe llamarse '{expectedPath}'."));
    }

    private static void ReportRelocation(
        CompilationAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        Location location,
        string moduleName,
        string actualPath,
        string expectedPath)
    {
        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            location,
            moduleName,
            $"la carpeta '{actualPath}' debe ubicarse como '{expectedPath}'."));
    }

    private static void ReportIssue(
        CompilationAnalysisContext ctx,
        DiagnosticDescriptor descriptor,
        Location location,
        string moduleName,
        string message)
    {
        ctx.ReportDiagnostic(CreateDiagnostic(
            descriptor,
            location,
            moduleName,
            message));
    }

    private static Dictionary<string, ModuleInfo> BuildModuleMap(Compilation compilation)
    {
        var modules = new Dictionary<string, ModuleInfo>(StringComparer.Ordinal);

        foreach (var tree in compilation.SyntaxTrees)
        {
            var filePath = tree.FilePath;
            if (string.IsNullOrWhiteSpace(filePath))
                continue;

            var normalizedPath = filePath.Replace('\\', '/');
            var modulesIndex = IndexOfSegment(normalizedPath, "Modules");
            if (modulesIndex < 0)
                continue;

            var afterModules = normalizedPath.Substring(modulesIndex + "Modules/".Length);
            var parts = afterModules.Split(['/'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
                continue;

            var moduleName = parts[0];
            var modulePath = normalizedPath.Substring(0, modulesIndex + "Modules/".Length + moduleName.Length);
            if (!modules.TryGetValue(modulePath, out var module))
            {
                module = new ModuleInfo(moduleName, modulePath, tree.GetRoot().GetLocation());
                modules[modulePath] = module;
            }

            var directories = parts.Skip(1).Take(parts.Length - 2).ToArray();
            for (var i = 0; i < directories.Length; i++)
            {
                var relativePath = string.Join("/", directories.Take(i + 1));
                module.RegisterDirectory(relativePath, tree.GetRoot().GetLocation());
            }

            var relativeDirectory = directories.Length == 0
                ? string.Empty
                : string.Join("/", directories);
            module.RegisterFile(relativeDirectory, parts[parts.Length - 1], tree.GetRoot().GetLocation());
        }

        return modules;
    }

    private static FolderMatch MatchFolderName(string actualName, FolderRule rule)
    {
        if (string.Equals(actualName, rule.CanonicalName, StringComparison.Ordinal))
            return FolderMatch.Exact;

        if (string.Equals(actualName, rule.CanonicalName, StringComparison.OrdinalIgnoreCase))
            return FolderMatch.Alias;

        return rule.Aliases.Any(alias => string.Equals(actualName, alias, StringComparison.OrdinalIgnoreCase))
            ? FolderMatch.Alias
            : FolderMatch.None;
    }

    private static bool HasDtoSuffix(string fileNameWithoutExtension, string suffix) =>
        fileNameWithoutExtension.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);

    private static string GetDtoSuffix(string canonicalFolderName) =>
        string.Equals(canonicalFolderName, "Requests", StringComparison.Ordinal)
            ? "Request"
            : "Response";

    private static int IndexOfSegment(string path, string segment)
    {
        var index = 0;
        while (true)
        {
            index = path.IndexOf(segment, index, StringComparison.Ordinal);
            if (index < 0)
                return -1;

            var hasValidPrefix = index == 0 || path[index - 1] == '/';
            var hasValidSuffix = index + segment.Length < path.Length
                && path[index + segment.Length] == '/';

            if (hasValidPrefix && hasValidSuffix)
                return index;

            index++;
        }
    }

    private enum FolderMatch
    {
        None,
        Exact,
        Alias,
    }

    private sealed class FolderRule(string canonicalName, bool isRequired, params string[] aliases)
    {
        public string CanonicalName { get; } = canonicalName;
        public bool IsRequired { get; } = isRequired;
        public string[] Aliases { get; } = aliases;
    }

    private sealed class ModuleInfo(string moduleName, string modulePath, Location anchorLocation)
    {
        private readonly Dictionary<string, DirectoryObservation> _directories = new(StringComparer.Ordinal);
        private readonly List<FileObservation> _files = [];

        public string ModuleName { get; } = moduleName;
        public string ModulePath { get; } = modulePath;
        public Location AnchorLocation { get; } = anchorLocation;

        public IEnumerable<DirectoryObservation> Directories => _directories.Values;

        public IEnumerable<DirectoryObservation> RootDirectories =>
            _directories.Values.Where(observation => observation.Segments.Length == 1);

        public IEnumerable<DirectoryObservation> DirectChildrenOf(string rootFolder) =>
            _directories.Values.Where(observation =>
                observation.Segments.Length == 2
                && string.Equals(observation.Segments[0], rootFolder, StringComparison.Ordinal));

        public IEnumerable<FileObservation> DirectFilesOf(string rootFolder) =>
            _files.Where(file =>
                file.DirectorySegments.Length == 1
                && string.Equals(file.DirectorySegments[0], rootFolder, StringComparison.Ordinal));

        public void RegisterDirectory(string relativePath, Location location)
        {
            if (!_directories.ContainsKey(relativePath))
            {
                _directories[relativePath] = new DirectoryObservation(relativePath, location);
            }
        }

        public void RegisterFile(string relativeDirectory, string fileName, Location location)
        {
            _files.Add(new FileObservation(relativeDirectory, fileName, location));
        }
    }

    private sealed class DirectoryObservation(string relativePath, Location location)
    {
        public string RelativePath { get; } = relativePath;
        public Location Location { get; } = location;
        public string[] Segments { get; } = relativePath.Split(['/'], StringSplitOptions.RemoveEmptyEntries);
        public string Name => Segments[Segments.Length - 1];

        public bool IsDirectChildOf(string rootFolder) =>
            Segments.Length == 2
            && string.Equals(Segments[0], rootFolder, StringComparison.Ordinal);
    }

    private sealed class FileObservation(string relativeDirectory, string fileName, Location location)
    {
        public string RelativeDirectory { get; } = relativeDirectory;
        public string FileName { get; } = fileName;
        public Location Location { get; } = location;
        public string[] DirectorySegments { get; } = string.IsNullOrEmpty(relativeDirectory)
            ? []
            : relativeDirectory.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        public string NameWithoutExtension { get; } = Path.GetFileNameWithoutExtension(fileName);
    }
}
