using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace NpcDemo.EngineApi
{
    /// <summary>Production IHttpSender backed by System.Net.Http.HttpClient.</summary>
    public sealed class SystemHttpSender : IHttpSender
    {
        static readonly HttpClient _client = new HttpClient();

        public async Task<(int status, string body)> SendAsync(
            string method,
            string url,
            string? jsonBody,
            IReadOnlyDictionary<string, string> headers,
            int timeoutSeconds,
            CancellationToken ct = default)
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            using var request = new HttpRequestMessage(new HttpMethod(method), url);
            foreach (var h in headers)
                request.Headers.TryAddWithoutValidation(h.Key, h.Value);

            if (jsonBody != null)
                request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            var response = await _client.SendAsync(request, cts.Token);
            var body = await response.Content.ReadAsStringAsync();
            return ((int)response.StatusCode, body);
        }
    }
}
