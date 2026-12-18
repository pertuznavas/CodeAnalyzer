using CodeAnalyzer.Configuration;

namespace CodeAnalyzer.Tests.Configuration;

public sealed class AnalyzerConfigurationLoaderTests
{
    [Fact]
    public void IsEnabled_WithGlobalDisabled_ShouldOverrideRuleSetting()
    {
        var settings = new AnalyzerSettings
        {
            Enabled = false,
            Rules =
            [
                new RuleConfiguration
                {
                    RuleId = RuleIds.R001,
                    Enabled = true
                }
            ]
        };

        var isEnabled = AnalyzerConfigurationLoader.IsEnabled(settings, RuleIds.R001);

        Assert.False(isEnabled);
    }

    [Fact]
    public void IsEnabled_WithRuleDisabled_ShouldReturnFalse()
    {
        var settings = new AnalyzerSettings
        {
            Enabled = true,
            Rules =
            [
                new RuleConfiguration
                {
                    RuleId = RuleIds.R001,
                    Enabled = false
                }
            ]
        };

        var isEnabled = AnalyzerConfigurationLoader.IsEnabled(settings, RuleIds.R001);

        Assert.False(isEnabled);
    }

    [Fact]
    public void IsPathExcluded_WithPlainFragment_ShouldMatchAsBefore()
    {
        var settings = new AnalyzerSettings
        {
            ExcludePaths = ["Migrations"]
        };

        var isExcluded = AnalyzerConfigurationLoader.IsPathExcluded(
            settings,
            RuleIds.R001,
            @"C:\Repo\Config\Database\Migrations\InitialCreate.cs");

        Assert.True(isExcluded);
    }

    [Fact]
    public void IsPathExcluded_WithSingleSegmentGlob_ShouldMatchDependencyInjector()
    {
        var settings = new AnalyzerSettings
        {
            ExcludePaths = ["Modules/*/*DependencyInjector.cs"]
        };

        var isExcluded = AnalyzerConfigurationLoader.IsPathExcluded(
            settings,
            RuleIds.R001,
            @"C:\Repo\Modules\Users\UserDependencyInjector.cs");

        Assert.True(isExcluded);
    }

    [Fact]
    public void IsPathExcluded_WithSingleSegmentGlob_ShouldNotCrossExtraFolder()
    {
        var settings = new AnalyzerSettings
        {
            ExcludePaths = ["Modules/*/*DependencyInjector.cs"]
        };

        var isExcluded = AnalyzerConfigurationLoader.IsPathExcluded(
            settings,
            RuleIds.R001,
            @"C:\Repo\Modules\Users\Infrastructure\UserDependencyInjector.cs");

        Assert.False(isExcluded);
    }

    [Fact]
    public void IsPathExcluded_WithDoubleStarGlob_ShouldCrossFolders()
    {
        var settings = new AnalyzerSettings
        {
            ExcludePaths = ["Modules/**/*DependencyInjector.cs"]
        };

        var isExcluded = AnalyzerConfigurationLoader.IsPathExcluded(
            settings,
            RuleIds.R001,
            @"C:\Repo\Modules\Users\Infrastructure\UserDependencyInjector.cs");

        Assert.True(isExcluded);
    }

    [Fact]
    public void IsPathExcluded_WithRuleSpecificGlob_ShouldMatch()
    {
        var settings = new AnalyzerSettings
        {
            Rules =
            [
                new RuleConfiguration
                {
                    RuleId = RuleIds.R001,
                    ExcludePaths = ["Modules/*/DependencyInjector.cs"]
                }
            ]
        };

        var isExcluded = AnalyzerConfigurationLoader.IsPathExcluded(
            settings,
            RuleIds.R001,
            @"C:\Repo\Modules\Finance\DependencyInjector.cs");

        Assert.True(isExcluded);
    }

    [Fact]
    public void IsPathInScope_WithoutAnyIncludePaths_ShouldAllowPath()
    {
        var settings = new AnalyzerSettings();

        var isInScope = AnalyzerConfigurationLoader.IsPathInScope(
            settings,
            RuleIds.R001,
            @"C:\Repo\Modules\Users\Services\UserService.cs");

        Assert.True(isInScope);
    }

    [Fact]
    public void IsPathInScope_WithGlobalIncludePaths_ShouldMatchConfiguredModule()
    {
        var settings = new AnalyzerSettings
        {
            IncludePaths = ["Modules/CarteraActiva", "Modules/AuditLog"]
        };

        var isInScope = AnalyzerConfigurationLoader.IsPathInScope(
            settings,
            RuleIds.R001,
            @"C:\Repo\Modules\CarteraActiva\Services\CarteraService.cs");

        Assert.True(isInScope);
    }

    [Fact]
    public void IsPathInScope_WithGlobalIncludePaths_ShouldRejectPathOutsideConfiguredModules()
    {
        var settings = new AnalyzerSettings
        {
            IncludePaths = ["Modules/CarteraActiva", "Modules/AuditLog"]
        };

        var isInScope = AnalyzerConfigurationLoader.IsPathInScope(
            settings,
            RuleIds.R001,
            @"C:\Repo\Modules\Users\Services\UserService.cs");

        Assert.False(isInScope);
    }

    [Fact]
    public void IsPathInScope_WithRuleSpecificIncludePaths_ShouldRequireBothScopes()
    {
        var settings = new AnalyzerSettings
        {
            IncludePaths = ["Modules/CarteraActiva"],
            Rules =
            [
                new RuleConfiguration
                {
                    RuleId = RuleIds.R001,
                    IncludePaths = ["Modules/CarteraActiva/Controllers"]
                }
            ]
        };

        var isInScope = AnalyzerConfigurationLoader.IsPathInScope(
            settings,
            RuleIds.R001,
            @"C:\Repo\Modules\CarteraActiva\Services\CarteraService.cs");

        Assert.False(isInScope);
    }

    [Fact]
    public void IsPathInScope_WithRuleSpecificIncludePathsOutsideGlobalScope_ShouldRejectPath()
    {
        var settings = new AnalyzerSettings
        {
            IncludePaths = ["Modules/CarteraActiva"],
            Rules =
            [
                new RuleConfiguration
                {
                    RuleId = RuleIds.R001,
                    IncludePaths = ["Modules/AuditLog"]
                }
            ]
        };

        var isInScope = AnalyzerConfigurationLoader.IsPathInScope(
            settings,
            RuleIds.R001,
            @"C:\Repo\Modules\AuditLog\Services\AuditService.cs");

        Assert.False(isInScope);
    }

    [Fact]
    public void ShouldAnalyzePath_WithIncludedAndExcludedPath_ShouldHonorExcludePaths()
    {
        var settings = new AnalyzerSettings
        {
            IncludePaths = ["Modules/CarteraActiva"],
            ExcludePaths = ["Modules/CarteraActiva/Generated"]
        };

        var shouldAnalyze = AnalyzerConfigurationLoader.ShouldAnalyzePath(
            settings,
            RuleIds.R001,
            @"C:\Repo\Modules\CarteraActiva\Generated\CarteraService.cs");

        Assert.False(shouldAnalyze);
    }
}
