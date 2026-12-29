using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ztrata.Mail;

/// <summary>Renders the component of an email. This needs no request, so it also works in a job.</summary>
internal static class MailView
{
    /// <param name="services">Where the component's services come from.</param>
    public static async Task<string> RenderAsync(Type component, Mailable mail, IServiceProvider services)
    {
        var parameter = FindParameter(component, mail.GetType());
        var layout = FindLayout(component);
        RenderFragment content = builder =>
        {
            builder.OpenComponent(0, component);
            builder.AddComponentParameter(1, parameter.Name, mail);
            builder.CloseComponent();
        };

        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            // Outside of a page's router, nothing else applies @layout.
            var root = await renderer.RenderComponentAsync<LayoutView>(ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(LayoutView.Layout)] = layout,
                [nameof(LayoutView.ChildContent)] = content,
            }));
            return root.ToHtmlString();
        });
    }

    private static PropertyInfo FindParameter(Type component, Type mail)
    {
        var parameters = component.GetProperties()
            .Where(property => property.IsDefined(typeof(ParameterAttribute), inherit: true)
                && typeof(Mailable).IsAssignableFrom(property.PropertyType)
                && property.PropertyType.IsAssignableFrom(mail))
            .ToArray();

        return parameters.Length switch
        {
            1 => parameters[0],
            0 => throw new InvalidOperationException(
                $"{component.Name} can't show {mail.Name}, as it has no parameter for it. "
                + $"Add one to its @code: [Parameter] public required {mail.Name} Mail {{ get; set; }}"),
            _ => throw new InvalidOperationException(
                $"{component.Name} has more than one parameter that accepts {mail.Name}: "
                + $"{string.Join(", ", parameters.Select(static property => property.Name))}. Keep only one."),
        };
    }

    private static Type? FindLayout(Type component)
    {
        var first = GetLayout(component);

        // An _Imports.razor with @layout also applies to a layout in the same folder, which would then never stop rendering.
        var seen = new HashSet<Type>();
        for (var layout = first; layout is not null; layout = GetLayout(layout))
        {
            if (!seen.Add(layout))
            {
                throw new InvalidOperationException(
                    $"The layout {layout.Name} is inside itself. If its @layout comes from an _Imports.razor, move {layout.Name} to another folder.");
            }
        }

        return first;

        static Type? GetLayout(Type type) => type.GetCustomAttribute<LayoutAttribute>()?.LayoutType;
    }
}
