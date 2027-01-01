using System.Reflection;

namespace SampSharp.Entities.Extensions.UI;

// An assembly in which view models are looked for, besides the entry assembly.
internal sealed record UiModelAssembly(Assembly Assembly);
