namespace LeadAnalytics.Api.Endpoints;

public interface IEndpoint
{
    Feature Feature { get; }
    EndpointArea Area { get; }
    void MapEndpoint(IEndpointRouteBuilder app);
}

public enum Feature
{
    Auth,
    Leads,
    Dashboard,
    Integrations,
    Sync
}

public enum EndpointArea
{
    Standard,
    Admin
}
