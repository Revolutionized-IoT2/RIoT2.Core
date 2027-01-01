using RIoT2.Core.Models.Matter;
using System.Collections.Generic;

namespace RIoT2.Core.Models
{
    public class DeviceConfiguration
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string ClassFullName { get; set; }
        /// <summary>The device's commands; <c>null</c> for a device that takes no commands.</summary>
        public List<CommandTemplate>? CommandTemplates { get; set; }
        public List<ReportTemplate> ReportTemplates { get; set; }
        public Dictionary<string, string> DeviceParameters { get; set; }
        public string? RefreshSchedule { get; set; }

        /// <summary>
        /// The Matter endpoints this device is exposed as through the RIoT Control Bridge, declared by
        /// devices that implement <see cref="Interfaces.IMatterDevice"/>. <c>null</c> or empty for devices
        /// that are not bridged to Matter.
        /// </summary>
        public List<MatterEndpointTemplate>? MatterEndpoints { get; set; }

        /// <summary>
        /// Optional lowercase hex SHA-256 of this entry as served (design 7.2), so a node can tell which
        /// devices changed. Omitted when <c>null</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public string? Hash { get; set; }

        /// <summary>
        /// Optional, templates only (Core 1.16.0, plan M12 step 4): the parameters the device reads, with their
        /// type, whether they are required or secret, a default and a description. The node fills it for
        /// devices with typed options; the orchestrator doesn't store it. Omitted when <c>null</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public List<DeviceParameterDefinition>? ParameterDefinitions { get; set; }

        /// <summary>
        /// Optional, templates only (Core 2.4.0): the device signs in to a cloud account, and the UI offers to connect
        /// it. Set by the node for devices that implement <c>IDeviceWithAuthorization</c>; the orchestrator doesn't
        /// store it. Omitted when <c>null</c>.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public DeviceAuthorization? Authorization { get; set; }

        /// <summary>
        /// Optional (Core 2.6.0): the seconds before each automatic retry when the device fails, so the list's length
        /// is the number of retries. Empty turns retries off; <c>null</c> (omitted) uses the node's default.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
        public List<int>? RetryDelaysSeconds { get; set; }
    }
}
