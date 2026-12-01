namespace LeadAnalytics.Application.Abstractions.Authentication;

public interface IAdminAuthenticator
{
    bool Validate(string username, string password);
}
