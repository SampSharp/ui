using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace SampSharp.Entities.SAMP.UI;

// An assembly in which view models are looked for, besides the entry assembly.
internal sealed record UiModelAssembly(Assembly Assembly);
