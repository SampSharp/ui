using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace SampSharp.Entities.SAMP.UI;

// An assembly in which view models are looked for, besides the entry assembly.
internal sealed record UiModelAssembly(Assembly Assembly);

// The view models which are marked with UiModelAttribute.
internal sealed class UiModels(IServiceProvider services, IEnumerable<UiModelAssembly> assemblies)
{
    private IReadOnlyList<Type>? _types;

    public IReadOnlyList<Type> Types => _types ??= Scan();

    public Type? Find(string? fullName)
    {
        return Types.FirstOrDefault(x => x.FullName == fullName);
    }

    // Without a sample method the model is created as it is, with placeholders for what it does not have.
    public (object Sample, UiPlaceholders? Placeholders) CreateSample(Type model)
    {
        var method = model.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .FirstOrDefault(x => x.IsDefined(typeof(UiSampleAttribute)));

        if (method == null)
        {
            var placeholders = new UiPlaceholders(services);

            try
            {
                return (ActivatorUtilities.CreateInstance(services, model), placeholders);
            }
            catch (InvalidOperationException)
            {
                // The constructor needs something which is not a service.
                return (placeholders.Create(model)!, placeholders);
            }
        }

        var arguments = method.GetParameters().Select(x => services.GetRequiredService(x.ParameterType)).ToArray();
        var sample = method.Invoke(null, BindingFlags.DoNotWrapExceptions, null, arguments, null);

        return sample != null && model.IsInstanceOfType(sample)
            ? (sample, null)
            : throw new InvalidOperationException($"The sample method of '{model.Name}' must return a '{model.Name}'.");
    }

    private List<Type> Scan()
    {
        var scanner = ClassScanner.Create().HasClassAttribute<UiModelAttribute>();

        if (services.GetService<SampSharpEnvironment>()?.EntryAssembly is { } entry)
        {
            scanner = scanner.IncludeAssembly(entry);
        }

        foreach (var assembly in assemblies)
        {
            scanner = scanner.IncludeAssembly(assembly.Assembly);
        }

        return [.. scanner.ScanTypes().OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)];
    }
}
