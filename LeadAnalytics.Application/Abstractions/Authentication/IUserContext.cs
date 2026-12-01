namespace LeadAnalytics.Application.Abstractions.Authentication;

public interface IUserContext
{
    bool IsAuthenticated { get; }
    string? Username { get; }
}
