
namespace LeadAnalytics.IntegrationTests.Endpoints;

public class AuthTests : IntegrationTestBase
{
    public AuthTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutLogin_ReturnsUnauthorized()
    {
        var response = await Client.GetAsync("/api/v1/leads");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsUserAndAllowsAccess()
    {
        await LoginAsync();

        var me = await Client.GetAsync("/api/v1/auth/me");
        me.StatusCode.Should().Be(HttpStatusCode.OK);

        var body = await me.Content.ReadFromJsonAsync<MeResponse>();
        body!.Username.Should().Be(IntegrationTestWebAppFactory.AdminUsername);

        var leads = await Client.GetAsync("/api/v1/leads");
        leads.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsProblem()
    {
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = IntegrationTestWebAppFactory.AdminUsername,
            password = "wrong-password"
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        problem!.Title.Should().Be("Auth.InvalidCredentials");
    }

    [Fact]
    public async Task Logout_ClearsSession()
    {
        await LoginAsync();

        var logout = await Client.PostAsync("/api/v1/auth/logout", null);
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var me = await Client.GetAsync("/api/v1/auth/me");
        me.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private sealed record MeResponse(string Username);
    private sealed record ProblemResponse(string? Title, string? Detail);
}
