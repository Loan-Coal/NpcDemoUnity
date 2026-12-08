using System;

namespace NpcDemo.EngineApi
{
    /// <summary>Typed error from the engine REST API: HTTP status, machine-readable code and human message.</summary>
    public sealed class EngineError : Exception
    {
        /// <summary>HTTP status code (e.g. 404, 503).</summary>
        public int Status { get; }

        /// <summary>Machine-readable code from the error envelope (e.g. "http_404", "llm_unavailable").</summary>
        public string Code { get; }

        public EngineError(int status, string code, string message) : base(message)
        {
            Status = status;
            Code = code;
        }
    }
}
