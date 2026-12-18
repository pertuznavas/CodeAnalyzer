using CodeAnalyzer.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CodeAnalyzer.Common;

internal static class MeaninglessNameRuleSupport
{
    internal const string SharedOptionsKey = "MeaninglessNameRules";

    private static readonly HashSet<string> DefaultForbiddenNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "b", "c", "d", "e", "f", "g", "h",
        "i", "j", "k", "l", "m", "n", "o", "p",
        "q", "r", "s", "t", "u", "v", "w", "x",
        "y", "z",
        "ab", "abc", "abcd",
        "xy", "xyz",
        "aa", "bb", "cc",
        "tmp", "temp", "foo", "bar", "baz",
        "test", "data", "obj", "object",
        "val", "value1", "value2",
        "var1", "var2", "var3",
        "res", "result1", "result2",
        "num", "num1", "num2",
        "str", "str1", "str2",
        "myVar", "myValue", "myObject",
    };

    private static readonly HashSet<string> AllowedSingleLetters = new(StringComparer.OrdinalIgnoreCase)
    {
        "i", "j", "k"
    };

    internal static HashSet<string> BuildForbiddenNames(
        AnalyzerSettings settings,
        MeaninglessNameRuleOptions options)
    {
        var forbiddenNames = options.UseDefaultForbiddenNames
            ? new HashSet<string>(DefaultForbiddenNames, StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var sharedOptions = AnalyzerConfigurationLoader.GetSharedOptions<MeaninglessNameSharedOptions>(
            settings,
            SharedOptionsKey);

        AddConfiguredNames(forbiddenNames, sharedOptions.ForbiddenNames);
        AddConfiguredNames(forbiddenNames, options.ForbiddenNames);

        return forbiddenNames;
    }

    internal static bool IsMeaningless(
        string name,
        bool allowLoopCounters,
        HashSet<string> forbiddenNames,
        bool ignoreInterfacePrefix = false)
    {
        var normalizedName = NormalizeName(name);
        if (string.IsNullOrEmpty(normalizedName))
            return false;

        if (normalizedName.Length == 1)
        {
            if (allowLoopCounters && AllowedSingleLetters.Contains(normalizedName))
                return false;

            return true;
        }

        if (forbiddenNames.Contains(normalizedName))
            return true;

        foreach (var token in Tokenize(normalizedName, ignoreInterfacePrefix))
        {
            if (token.Length <= 1)
                continue;

            if (forbiddenNames.Contains(token))
                return true;
        }

        return false;
    }

    private static void AddConfiguredNames(HashSet<string> forbiddenNames, IEnumerable<string> configuredNames)
    {
        foreach (var configuredName in configuredNames.Where(name => !string.IsNullOrWhiteSpace(name)))
            forbiddenNames.Add(configuredName.Trim());
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;

        return name.TrimStart('_');
    }

    private static IEnumerable<string> Tokenize(string normalizedName, bool ignoreInterfacePrefix)
    {
        var rawTokens = new List<string>();
        var current = new List<char>();

        for (var index = 0; index < normalizedName.Length; index++)
        {
            var currentChar = normalizedName[index];
            if (!char.IsLetterOrDigit(currentChar))
            {
                FlushCurrentToken(current, rawTokens);
                continue;
            }

            if (ShouldSplitBefore(current, currentChar, index < normalizedName.Length - 1 ? normalizedName[index + 1] : '\0'))
                FlushCurrentToken(current, rawTokens);

            current.Add(currentChar);
        }

        FlushCurrentToken(current, rawTokens);

        if (ignoreInterfacePrefix
            && rawTokens.Count > 1
            && rawTokens[0].Equals("I", StringComparison.OrdinalIgnoreCase))
        {
            rawTokens.RemoveAt(0);
        }

        return rawTokens;
    }

    private static bool ShouldSplitBefore(List<char> currentToken, char currentChar, char nextChar)
    {
        if (currentToken.Count == 0)
            return false;

        var previousChar = currentToken[currentToken.Count - 1];
        if (char.IsUpper(currentChar))
        {
            if (char.IsLower(previousChar))
                return true;

            if (char.IsUpper(previousChar) && char.IsLower(nextChar))
                return true;
        }

        return char.IsDigit(previousChar) && char.IsLetter(currentChar);
    }

    private static void FlushCurrentToken(List<char> current, List<string> tokens)
    {
        if (current.Count == 0)
            return;

        tokens.Add(new string(current.ToArray()));
        current.Clear();
    }
}

internal sealed class MeaninglessNameSharedOptions
{
    public List<string> ForbiddenNames { get; set; } = [];
}

internal class MeaninglessNameRuleOptions
{
    public bool UseDefaultForbiddenNames { get; set; } = true;

    public List<string> ForbiddenNames { get; set; } = [];
}

internal sealed class MeaninglessSymbolNameRuleOptions : MeaninglessNameRuleOptions
{
    public bool AnalyzeProperties { get; set; } = true;

    public bool AnalyzeFields { get; set; } = true;
}
