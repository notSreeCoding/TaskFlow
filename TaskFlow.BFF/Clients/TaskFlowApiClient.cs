using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TaskFlow.BFF.Clients
{
    public class TaskFlowApiClient
    {
        private readonly HttpClient _httpClient;

        public TaskFlowApiClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public Task<HttpResponseMessage> GetTasksAsync(
            string accessToken,
            string queryString,
            CancellationToken cancellationToken)
        {
            return SendAsync(
                HttpMethod.Get,
                "api/tasks" + queryString,
                accessToken,
                body: null,
                cancellationToken);
        }

        public Task<HttpResponseMessage> GetTaskByIdAsync(
            int id,
            string accessToken,
            CancellationToken cancellationToken)
        {
            return SendAsync(
                HttpMethod.Get,
                $"api/tasks/{id}",
                accessToken,
                body: null,
                cancellationToken);
        }

        public Task<HttpResponseMessage> CreateTaskAsync(
            JsonElement body,
            string accessToken,
            CancellationToken cancellationToken)
        {
            return SendAsync(
                HttpMethod.Post,
                "api/tasks",
                accessToken,
                body,
                cancellationToken);
        }

        public Task<HttpResponseMessage> UpdateTaskAsync(
            int id,
            JsonElement body,
            string accessToken,
            CancellationToken cancellationToken)
        {
            return SendAsync(
                HttpMethod.Put,
                $"api/tasks/{id}",
                accessToken,
                body,
                cancellationToken);
        }

        public Task<HttpResponseMessage> DeleteTaskAsync(
            int id,
            string accessToken,
            CancellationToken cancellationToken)
        {
            return SendAsync(
                HttpMethod.Delete,
                $"api/tasks/{id}",
                accessToken,
                body: null,
                cancellationToken);
        }

        private async Task<HttpResponseMessage> SendAsync(
            HttpMethod method,
            string path,
            string accessToken,
            JsonElement? body,
            CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(method, path);

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            if (body.HasValue)
            {
                request.Content = JsonContent.Create(body.Value);
            }

            return await _httpClient.SendAsync(request, cancellationToken);
        }
    }
}
