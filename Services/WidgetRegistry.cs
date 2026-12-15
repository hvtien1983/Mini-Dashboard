using System.Collections.ObjectModel;
using System.Diagnostics;
using MiniDashboard.Core;
using MiniDashboard.Models;

namespace MiniDashboard.Services;

public sealed class WidgetRegistry
{
    private readonly Dictionary<string, IWidgetDefinition> _definitions;
    private readonly IServiceProvider _services;

    public WidgetRegistry(IEnumerable<IWidgetDefinition> definitions, IServiceProvider services)
    {
        _services = services;
        _definitions = definitions.ToDictionary(d => d.Key, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyCollection<IWidgetDefinition> All => _definitions.Values;

    public IWidgetDefinition? Find(string key) =>
        _definitions.TryGetValue(key, out var definition) ? definition : null;

    public WidgetViewModelBase? Create(WidgetInstance instance)
    {
        if (!_definitions.TryGetValue(instance.WidgetKey, out var definition))
        {
            Debug.WriteLine($"Không tìm thấy định nghĩa widget: {instance.WidgetKey}");
            return null;
        }

        return definition.Create(_services, instance);
    }
}
