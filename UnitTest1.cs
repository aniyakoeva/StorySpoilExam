using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;
using StorySpoilExam.DTO;

namespace StorySpoilExam
{
    [TestFixture]
    [NonParallelizable]
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:100";
        private const string UserName = "lora95";
        private const string Password = "123456";

        private static RestClient client = null!;
        private static string? lastCreatedStoryId;

        private const string NonExistingStoryId = "999999999";

        [OneTimeSetUp]
        public async Task Authenticate()
        {
            var loginClient = new RestClient(BaseUrl);

            var loginRequest = new RestRequest(
                "/api/User/Authentication", Method.Post);

            loginRequest.AddJsonBody(new
            {
                userName = UserName,
                password = Password
            });

            RestResponse loginResponse =
                await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode,
    Is.EqualTo(HttpStatusCode.OK),
    $"Authentication failed! Status: {loginResponse.StatusCode}. Response: {loginResponse.Content}");

            Assert.That(loginResponse.Content,
                Is.Not.Null.And.Not.Empty);

            using JsonDocument document =
                JsonDocument.Parse(loginResponse.Content!);

            string? token = document.RootElement
                .GetProperty("accessToken")
                .GetString();

            Assert.That(token, Is.Not.Null.And.Not.Empty,
                "Access token is missing!");

            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token!)
            });

            loginClient.Dispose();
        }

        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }

        // 1. Create a new Story Spoiler

        [Test, Order(1)]
        public async Task CreateStory_WithRequiredFields_ShouldSucceed()
        {
            var request = new RestRequest(
                "/api/Story/Create", Method.Post);

            request.AddJsonBody(new StoryDTO
            {
                Title = "Test Story " + Guid.NewGuid(),
                Description = "Story created by an automated test.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response =
                await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.Created),
                response.Content);

            Assert.That(response.Data, Is.Not.Null);

            Assert.That(response.Data!.StoryId,
                Is.Not.Null.And.Not.Empty,
                "StoryId was not returned!");

            Assert.That(response.Data.Msg,
                Is.EqualTo("Successfully created!"));

            lastCreatedStoryId = response.Data.StoryId;
        }

        // 2. Edit the created Story Spoiler

        [Test, Order(2)]
        public async Task EditStory_ShouldSucceed()
        {
            Assert.That(lastCreatedStoryId,
                Is.Not.Null.And.Not.Empty);

            var request = new RestRequest(
                "/api/Story/Edit/{storyId}", Method.Put);

            request.AddUrlSegment("storyId", lastCreatedStoryId!);

            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited Test Story",
                Description = "Story edited by an automated test.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response =
                await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(response.Content,
                Does.Contain("Successfully edited"));
        }

        // 3. Get all Story Spoilers

        [Test, Order(3)]
        public async Task GetAllStories_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest(
                "/api/Story/All", Method.Get);

            RestResponse response =
                await client.ExecuteAsync(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(response.Content,
                Is.Not.Null.And.Not.Empty);

            using JsonDocument document =
                JsonDocument.Parse(response.Content!);

            JsonElement stories = document.RootElement;

            Assert.That(stories.ValueKind,
                Is.EqualTo(JsonValueKind.Array));

            Assert.That(stories.GetArrayLength(),
                Is.GreaterThan(0));
        }

        // 4. Delete the created Story Spoiler

        [Test, Order(4)]
        public async Task DeleteStory_ShouldSucceed()
        {
            Assert.That(lastCreatedStoryId,
                Is.Not.Null.And.Not.Empty);

            var request = new RestRequest(
                "/api/Story/Delete/{storyId}", Method.Delete);

            request.AddUrlSegment("storyId", lastCreatedStoryId!);

            RestResponse response =
                await client.ExecuteAsync(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(response.Content,
                Does.Contain("Deleted successfully!"));
        }

        // 5. Create a Story Spoiler without required fields

        [Test, Order(5)]
        public async Task CreateStory_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest(
                "/api/Story/Create", Method.Post);

            request.AddJsonBody(new StoryDTO
            {
                Title = "",
                Description = "",
                Url = ""
            });

            RestResponse response =
                await client.ExecuteAsync(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.BadRequest),
                response.Content);
        }

        // 6. Edit a non-existing Story Spoiler

        [Test, Order(6)]
        public async Task EditNonExistingStory_ShouldReturnNotFound()
        {
            var request = new RestRequest(
                "/api/Story/Edit/{storyId}", Method.Put);

            request.AddUrlSegment("storyId", NonExistingStoryId);

            request.AddJsonBody(new StoryDTO
            {
                Title = "Non-existing Story",
                Description = "This story does not exist.",
                Url = ""
            });

            RestResponse response =
                await client.ExecuteAsync(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.NotFound),
                response.Content);

            Assert.That(response.Content,
                Does.Contain("No spoilers..."));
        }

        // 7. Delete a non-existing Story Spoiler

        [Test, Order(7)]
        public async Task DeleteNonExistingStory_ShouldReturnBadRequest()
        {
            var request = new RestRequest(
                "/api/Story/Delete/{storyId}", Method.Delete);

            request.AddUrlSegment("storyId", NonExistingStoryId);

            RestResponse response =
                await client.ExecuteAsync(request);

            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.BadRequest),
                response.Content);

            Assert.That(response.Content,
                Does.Contain("Unable to delete this story spoiler!"));
        }
    }
}