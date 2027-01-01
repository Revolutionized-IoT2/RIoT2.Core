using RIoT2.Core.Utils;
using System.Collections.Generic;

namespace RIoT2.Core.Models
{
    /// <summary>
    /// Every device of a node and its state (Core 2.6.0), published retained on <c>riot2/node/{id}/devices</c> on each
    /// connect and whenever a state changes. The orchestrator derives the failure and recovery events from it.
    /// </summary>
    public class NodeDevicesMessage
    {
        /// <summary>The devices, without their account sign-in.</summary>
        public List<DeviceStatus> Devices { get; set; }

        /// <summary>When the states were read, as Unix epoch seconds.</summary>
        public long TimeStamp { get; set; }

        /// <summary>Contract version of the payload; <see cref="Contract.Version"/> for new messages.</summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public int? ContractVersion { get; set; } = Contract.Version;

        /// <summary>Creates a devices message from its JSON, or returns <c>null</c> if it can't be parsed.</summary>
        public static NodeDevicesMessage? Create(string? json)
        {
            try
            {
                return Json.Deserialize<NodeDevicesMessage>(json);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>The JSON published on MQTT, without null properties.</summary>
        public string? ToJson() => Json.SerializeIgnoreNulls(this);
    }
}
