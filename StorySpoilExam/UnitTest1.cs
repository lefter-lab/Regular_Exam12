using RestSharp;
using RestSharp.Authenticators;
using StorySpoilExam.DTO;
using System.Net;
using System.Text.Json;

namespace StorySpoilExam;

public class Tests
{
    private const string BaseUrl = "http://144.91.123.158:100";
    private const string UserName = "storytestpfhnic";
    private const string Password = "St20fh5g6q3k!7";

    private static RestClient client = null!;
    private static string? lastCreatedStoryId;

    [OneTimeSetUp]
    public async Task Authenticate()
    {
        using var loginClient = new RestClient(BaseUrl);
        var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
        loginRequest.AddJsonBody(new { userName = UserName, password = Password });

        var loginResponse = await loginClient.ExecuteAsync(loginRequest);

        Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Authentication failed");
        Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty);

        var json = JsonSerializer.Deserialize<JsonElement>(loginResponse.Content!);
        var token = json.GetProperty("accessToken").GetString();
        Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is missing");

        client = new RestClient(new RestClientOptions(BaseUrl)
        {
            Authenticator = new JwtAuthenticator(token!)
        });
    }

    [OneTimeTearDown]
    public void DisposeClient()
    {
        client?.Dispose();
    }

    [Test, Order(1)]
    public async Task CreateStory_WithRequiredFields_ShouldSucceed()
    {
        var story = new StoryDTO
        {
            Title = "Story " + DateTime.Now.Ticks,
            Description = "Spoiler description",
            Url = ""
        };
        var request = new RestRequest("/api/Story/Create", Method.Post);
        request.AddJsonBody(story);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(response.Data!.StoryId, Is.Not.Null.And.Not.Empty);
        Assert.That(response.Data.Msg, Is.EqualTo("Successfully created!"));

        lastCreatedStoryId = response.Data.StoryId;
    }

    [Test, Order(2)]
    public async Task EditStory_ShouldSucceed()
    {
        var story = new StoryDTO
        {
            Title = "Edited story " + DateTime.Now.Ticks,
            Description = "Edited spoiler description",
            Url = ""
        };
        var request = new RestRequest($"/api/Story/Edit/{lastCreatedStoryId}", Method.Put);
        request.AddJsonBody(story);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Data!.Msg, Is.EqualTo("Successfully edited"));
    }

    [Test, Order(3)]
    public async Task GetAllStories_ShouldReturnNonEmptyArray()
    {
        var request = new RestRequest("/api/Story/All", Method.Get);

        var response = await client.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var stories = JsonSerializer.Deserialize<JsonElement>(response.Content!);
        Assert.That(stories.ValueKind, Is.EqualTo(JsonValueKind.Array));
        Assert.That(stories.GetArrayLength(), Is.GreaterThan(0));
    }

    [Test, Order(4)]
    public async Task DeleteStory_ShouldSucceed()
    {
        var request = new RestRequest($"/api/Story/Delete/{lastCreatedStoryId}", Method.Delete);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Data!.Msg, Is.EqualTo("Deleted successfully!"));
    }

    [Test, Order(5)]
    public async Task CreateStory_WithoutRequiredFields_ShouldReturnBadRequest()
    {
        var request = new RestRequest("/api/Story/Create", Method.Post);
        request.AddJsonBody(new StoryDTO { Title = "", Description = "" });

        var response = await client.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test, Order(6)]
    public async Task EditNonExistingStory_ShouldReturnNotFound()
    {
        var story = new StoryDTO
        {
            Title = "Non-existing story",
            Description = "Non-existing description",
            Url = ""
        };
        var request = new RestRequest("/api/Story/Edit/112233", Method.Put);
        request.AddJsonBody(story);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(response.Data!.Msg, Does.Contain("No spoilers..."));
    }

    [Test, Order(7)]
    public async Task DeleteNonExistingStory_ShouldReturnBadRequest()
    {
        var request = new RestRequest("/api/Story/Delete/112233", Method.Delete);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(response.Data!.Msg, Does.Contain("Unable to delete this story spoiler!"));
    }
}