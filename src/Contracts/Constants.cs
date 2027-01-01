using System.Reflection;

namespace RIoT2.Core
{
    /// <summary>
    /// Defines shared MQTT topic templates and API endpoint URLs, and provides helpers to build and
    /// parse topic strings.
    /// </summary>
    public static class Constants
    {
        //MQTT topics 
        private static readonly string nodeOnlineTopic = "riot2/node/{id}/online";
        private static readonly string orchestratorOnlineTopic = "riot2/orchestrator/online";
        private static readonly string configurationTopic = "riot2/node/{id}/configuration";
        private static readonly string commandTopic = "riot2/node/{id}/command";
        private static readonly string reportTopic = "riot2/node/{id}/report";
        private static readonly string commandResultTopic = "riot2/node/{id}/command/result";
        private static readonly string nodeStatusTopic = "riot2/node/{id}/status";
        private static readonly string nodeDevicesTopic = "riot2/node/{id}/devices";

        /// <summary>The command id that restarts a node that advertises <c>node-restart/1</c> (Core 2.6.0).</summary>
        public static readonly string SystemRestartCommandId = "system.restart";

        /// <summary>The command id that restarts one device, whose id is the value, on a node that advertises <c>device-restart/1</c> (Core 2.6.0).</summary>
        public static readonly string SystemDeviceRestartCommandId = "system.device.restart";

        /// <summary>The report id of the orchestrator's system state (Core 2.6.0).</summary>
        public static readonly string SystemStateReportId = "riot2-system-state";

        /// <summary>The node endpoint that lists its recent warnings and errors (Core 2.6.0).</summary>
        public static readonly string ApiNodeLogsUrl = "/api/node/logs";

        /// <summary>The API endpoint template for retrieving a node's configuration.</summary>
        public static readonly string ApiConfigurationUrl = "/api/nodes/{id}/configuration";

        /// <summary>The API endpoint for retrieving device configuration templates.</summary>
        public static readonly string ApiConfigurationTemplateUrl = "/api/device/configuration/templates";

        /// <summary>The API endpoint for retrieving device status.</summary>
        public static readonly string ApiDeviceStateUrl = "/api/device/status";

        /// <summary>The node endpoint template that starts a device's account sign-in (Core 2.4.0).</summary>
        public static readonly string ApiDeviceAuthorizationStartUrl = "/api/device/{id}/authorization/start";

        /// <summary>The node endpoint template that completes a device's account sign-in with the provider's code (Core 2.4.0).</summary>
        public static readonly string ApiDeviceAuthorizationCompleteUrl = "/api/device/{id}/authorization/complete";

        /// <summary>The orchestrator path an OAuth provider redirects the browser to after a device sign-in (Core 2.4.0).</summary>
        public static readonly string ApiOAuthCallbackPath = "/api/oauth/callback";

        /// <summary>The node endpoint that lists the node's documents folder (Core 2.5.0).</summary>
        public static readonly string ApiNodeDocumentsUrl = "/api/node/documents";

        /// <summary>The node endpoint template that downloads a document by name (Core 2.5.0).</summary>
        public static readonly string ApiNodeDocumentUrl = "/api/node/documents/{name}";

        /// <summary>The API endpoint template for triggering a workflow.</summary>
        public static readonly string ApiWorkflowTriggerUrl = "/riot/trigger/{id}";

        /// <summary>
        /// Builds the MQTT topic string for the specified topic and identifier.
        /// </summary>
        /// <param name="id">The identifier to substitute into the topic template.</param>
        /// <param name="topic">The topic whose template should be used.</param>
        /// <returns>The resolved topic string.</returns>
        public static string Get(string id, MqttTopic topic)
        {
            return getTemplate(topic).Replace("{id}", id);
        }

        /// <summary>
        /// Extracts the identifier segment from a topic string using the specified topic template.
        /// </summary>
        /// <param name="topicString">The concrete topic string to parse.</param>
        /// <param name="topic">The topic whose template defines the identifier position.</param>
        /// <returns>The extracted identifier, or an empty string if it cannot be resolved.</returns>
        public static string GetTopicId(string topicString, MqttTopic topic)
        {
            string template = getTemplate(topic);
            var topicArr = topicString.Split('/');
            var templateArr = template.Split('/');

            if (topicArr.Length != templateArr.Length)
                return "";

            for (int i = 0; i < templateArr.Length; i++)
            {
                if (templateArr[i] == "{id}")
                    return topicArr[i];
            }

            return "";
        }

        private static string getTemplate(MqttTopic topic)
        {
            switch (topic)
            {
                case MqttTopic.Report:
                    return reportTopic;
                case MqttTopic.Command:
                    return commandTopic;
                case MqttTopic.Configuration:
                    return configurationTopic;
                case MqttTopic.NodeOnline:
                    return nodeOnlineTopic;
                case MqttTopic.OrchestratorOnline:
                    return orchestratorOnlineTopic;
                case MqttTopic.CommandResult:
                    return commandResultTopic;
                case MqttTopic.NodeStatus:
                    return nodeStatusTopic;
                case MqttTopic.NodeDevices:
                    return nodeDevicesTopic;
                default:
                    return "";
            }
        }
    }
}
