namespace RIoT2.Core.Models
{
    /// <summary>
    /// The node's automatic retries of a failed device (Core 2.6.0), in <see cref="DeviceStatus.Recovery"/>.
    /// </summary>
    public class DeviceRecoveryStatus
    {
        /// <summary>Retries made since the device failed.</summary>
        public int Attempt { get; set; }

        /// <summary>Retries the node makes before it gives up.</summary>
        public int MaxAttempts { get; set; }

        /// <summary>When the next retry is due, as Unix epoch seconds. Omitted when <c>null</c>.</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public long? NextAttemptAt { get; set; }

        /// <summary>The node made every retry and left the device in error.</summary>
        public bool GaveUp { get; set; }
    }
}
