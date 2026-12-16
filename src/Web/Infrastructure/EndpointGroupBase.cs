namespace Web.Infrastructure;

/// <summary>A set of related routes; every subclass in this assembly is mapped at startup.</summary>
public abstract class EndpointGroupBase
{
    public abstract void Map(WebApplication app);
}

public static class EndpointGroupExtensions
{
    public static WebApplication MapEndpoints(this WebApplication app)
    {
        var groups = typeof(EndpointGroupBase).Assembly.GetExportedTypes()
            .Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(EndpointGroupBase)));

        foreach (var type in groups)
            ((EndpointGroupBase)Activator.CreateInstance(type)!).Map(app);

        return app;
    }
}
