#nullable enable

namespace Demo.ServiceBooking.Api.FrontendActions;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class RestCrudControllerAttribute : Attribute
{
    public RestCrudControllerAttribute()
    {
    }

    public RestCrudControllerAttribute(string errorPrefix)
    {
        ErrorPrefix = errorPrefix;
    }

    public string? ErrorPrefix { get; }

    public bool BrowserDurableMutations { get; set; } = false;
}
