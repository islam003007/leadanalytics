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
    Integrations
}

public enum EndpointArea
{
    Standard,
    Admin
}
