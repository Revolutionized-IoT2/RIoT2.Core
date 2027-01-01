namespace RIoT2.Core.Models
{
    /// <summary>
    /// A warning or error a service logged (Core 2.6.0), from <c>GET /api/node/logs</c> and the orchestrator's log
    /// routes. Identical entries are counted instead of repeated.
    /// </summary>
    public class ServiceLogEntry
    {
        /// <summary>When it was last logged, as Unix epoch seconds.</summary>
        public long TimeStamp { get; set; }

        /// <summary><c>warning</c>, <c>error</c> or <c>critical</c>.</summary>
        public string Level { get; set; }

        /// <summary>The logger's category.</summary>
        public string Source { get; set; }

        public string Message { get; set; }

        /// <summary>The exception's messages, without stack traces. Omitted when <c>null</c>.</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string? Exception { get; set; }

        /// <summary>The device that logged it, if known. Omitted when <c>null</c>.</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string? DeviceId { get; set; }

        /// <summary>How often it was logged.</summary>
        public int Count { get; set; }
    }
}
