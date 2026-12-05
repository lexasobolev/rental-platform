using System.Reflection;
using NetArchTest.Rules;

namespace RentalPlatform.Architecture.Tests;

/// <summary>
/// Enforces the modular-monolith rules from CLAUDE.md. Protected file: agents cannot edit it.
/// When a new module is added, the architect's plan must include registering it in <see cref="Modules"/>;
/// <see cref="AllModuleAssembliesAreRegistered"/> fails until that is done.
/// </summary>
public class ModuleBoundaryTests
{
    private const string Root = "RentalPlatform";
    private static readonly string[] Modules = ["Identity", "Listings", "Messaging", "Moderation"];
    private static readonly string[] Layers = ["Contracts", "Domain", "Application", "Infrastructure"];

    private static List<Assembly> LoadedSolutionAssemblies()
    {
        var api = typeof(Program).Assembly;
        var queue = new Queue<Assembly>([api]);
        var seen = new Dictionary<string, Assembly>(StringComparer.Ordinal) { [api.GetName().Name!] = api };
        while (queue.Count > 0)
        {
            foreach (var reference in queue.Dequeue().GetReferencedAssemblies())
            {
                if (reference.Name!.StartsWith(Root + ".", StringComparison.Ordinal) && !seen.ContainsKey(reference.Name))
                {
                    var assembly = Assembly.Load(reference);
                    seen[reference.Name] = assembly;
                    queue.Enqueue(assembly);
                }
            }
        }

        return [.. seen.Values];
    }

    private static Assembly Layer(string module, string layer) =>
        LoadedSolutionAssemblies().Single(a => a.GetName().Name == $"{Root}.{module}.{layer}");

    public static TheoryData<string> ModuleNames()
    {
        var data = new TheoryData<string>();
        foreach (var m in Modules)
        {
            data.Add(m);
        }

        return data;
    }

    [Fact]
    public void AllModuleAssembliesAreRegistered()
    {
        var found = LoadedSolutionAssemblies()
            .Select(a => a.GetName().Name!.Split('.'))
            .Where(p => p.Length == 3 && Layers.Contains(p[2]))
            .Select(p => p[1])
            .Distinct()
            .ToList();

        found.Except(Modules).ShouldBeEmpty("register new modules in ModuleBoundaryTests.Modules");
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Domain_DependsOnNothingOutside(string module)
    {
        var result = Types.InAssembly(Layer(module, "Domain")).ShouldNot().HaveDependencyOnAny(
                $"{Root}.{module}.Application",
                $"{Root}.{module}.Infrastructure",
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Application_DoesNotDependOnInfrastructure(string module)
    {
        var result = Types.InAssembly(Layer(module, "Application")).ShouldNot().HaveDependencyOnAny(
                $"{Root}.{module}.Infrastructure",
                "Microsoft.EntityFrameworkCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(Describe(result));
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_UsesOtherModulesOnlyThroughContracts(string module)
    {
        var forbidden = Modules.Where(m => m != module)
            .SelectMany(m => new[] { $"{Root}.{m}.Domain", $"{Root}.{m}.Application", $"{Root}.{m}.Infrastructure" })
            .ToArray();
        if (forbidden.Length == 0)
        {
            return;
        }

        foreach (var layer in Layers)
        {
            var result = Types.InAssembly(Layer(module, layer)).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();
            result.IsSuccessful.ShouldBeTrue($"{module}.{layer}: {Describe(result)}");
        }
    }

    private static string Describe(TestResult result) =>
        result.IsSuccessful ? "ok" : "violations: " + string.Join(", ", result.FailingTypeNames ?? []);
}
