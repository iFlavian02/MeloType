using System.Reflection;

namespace ByzWrite.UnitTests.Architecture;

internal static class ArchitectureRuleValidator
{
    private static readonly string[] AllowedCoreBclPrefixes =
    [
        "System",
        "mscorlib",
        "netstandard",
    ];

    private static readonly string[] ForbiddenCoreAssemblyPrefixes =
    [
        "ByzWrite.",
        "Avalonia",
        "SkiaSharp",
        "HarfBuzzSharp",
        "PDFtoImage",
        "SoundFlow",
        "Microsoft.Extensions.",
        "System.Net.Http",
    ];

    public static IReadOnlyList<string> FindDisallowedCoreReferences(IEnumerable<string> referencedAssemblyNames)
    {
        ArgumentNullException.ThrowIfNull(referencedAssemblyNames);

        var violations = new List<string>();
        foreach (var name in referencedAssemblyNames)
        {
            if (IsForbiddenCoreReference(name) || !IsAllowedCoreBclAssembly(name))
            {
                violations.Add(name);
            }
        }

        return violations;
    }

    public static IReadOnlyList<string> FindDisallowedCoreReferences(Assembly coreAssembly)
    {
        ArgumentNullException.ThrowIfNull(coreAssembly);
        var referenced = coreAssembly.GetReferencedAssemblies().Select(static a => a.Name ?? string.Empty);
        return FindDisallowedCoreReferences(referenced);
    }

    public static IReadOnlyList<string> FindDisallowedProjectReferences(
        Assembly assembly,
        IReadOnlySet<string> allowedByzWriteReferences,
        IReadOnlyList<string> forbiddenPrefixes)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(allowedByzWriteReferences);
        ArgumentNullException.ThrowIfNull(forbiddenPrefixes);

        var violations = new List<string>();
        foreach (var reference in assembly.GetReferencedAssemblies())
        {
            var name = reference.Name ?? string.Empty;
            if (name.StartsWith("ByzWrite.", StringComparison.Ordinal) && !allowedByzWriteReferences.Contains(name))
            {
                violations.Add(name);
                continue;
            }

            if (forbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            {
                violations.Add(name);
            }
        }

        return violations;
    }

    private static bool IsForbiddenCoreReference(string assemblyName)
        => ForbiddenCoreAssemblyPrefixes.Any(prefix =>
            assemblyName.Equals(prefix.TrimEnd('.'), StringComparison.OrdinalIgnoreCase) ||
            assemblyName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    private static bool IsAllowedCoreBclAssembly(string assemblyName)
        => AllowedCoreBclPrefixes.Any(prefix =>
            assemblyName.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
            assemblyName.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase));
}
