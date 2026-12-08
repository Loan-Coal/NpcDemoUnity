using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace NpcDemo.EngineApi
{
    /// <summary>Abstraction over raw HTTP so RestTransport is testable without the network.</summary>
    public interface IHttpSender
    {
        /// <summary>
        /// Sends an HTTP request and returns the status code and response body as a raw string.
        /// Throws on network-level failure (timeout, unreachable host, etc.).
        /// </summary>
        Task<(int status, string body)> SendAsync(
            string method,
            string url,
            string? jsonBody,
            IReadOnlyDictionary<string, string> headers,
            int timeoutSeconds,
            CancellationToken ct = default);
    }
}
