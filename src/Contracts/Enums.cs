namespace RIoT2.Core
{
    public enum ValueType
    {
        Boolean = 0,
        Text = 1,
        Number = 2,
        Entity = 3,
        TextArray = 4
    }

    public enum MqttTopic
    {
        NodeOnline = 1,
        Configuration = 2,
        Command = 3,
        Report = 4,
        OrchestratorOnline = 5,
        CommandResult = 6,
        NodeStatus = 7,

        /// <summary>The node's devices and their states (Core 2.6.0), retained.</summary>
        NodeDevices = 8
    }

    public enum FileOrFolder
    {
        File = 0,
        Folder = 1
    }

    public enum DocumentType
    {
        Undefined = 0,
        Music = 1,
        Video = 2,
        Photo = 3
    }

    public enum DashboardComponentType
    {
        Button = 0,
        Chart_line = 1,
        Chart_bar = 2,
        Chart_doughnut = 3,
        Chart_pie = 4,
        NumericValue = 5,
        Image = 6,
        Timeline = 7,
        SlideButton = 8,
        State = 9,
        Switch = 10
    }

    public enum DashboardComponentSize
    {
        Small = 3,
        Half = 6,
        Large = 9,
        Full = 12
    }

    public enum OperationType
    {
        NoChange = 0,
        Created = 1,
        Read = 2,
        Updated = 3,
        Deleted = 4
    }

    public enum ServiceEvent
    {
        Started = 1,
        Stopped = 2,
    }

    public enum DeviceState
    {
        Unknown = 0, //device state cannot be determined
        Stopped = 1, //device is stopped and missing configuration
        Initialized = 2, //device is configured, but configuration is not validated and device is not running
        Running = 3, //device is configured and running normally
        Error = 4 //device has configuration and it has been attempted to run or device has failed for some reason
    }

    public enum NodeType
    {
        Unknown = 0,
        Device = 1,
        Dashboard = 2,
        Workflow = 3,
        /// <summary>A connector built on the connector SDK (design 7.3, Core 1.22.0); the orchestrator lists it but sends it only the configuration command.</summary>
        Connector = 4
    }

    /// <summary>How the UI edits a device parameter (<see cref="Models.DeviceParameterDefinition.Type"/>, Core 1.16.0).</summary>
    public enum DeviceParameterType
    {
        Text = 0,
        Number = 1,
        Integer = 2,
        Boolean = 3
    }

    /// <summary>Whether a device is linked to its cloud account (<see cref="Models.DeviceAuthorizationStatus.State"/>, Core 2.4.0).</summary>
    public enum DeviceAuthorizationState
    {
        /// <summary>The parameters the sign-in needs (for example a client id and secret) are missing.</summary>
        NotConfigured = 0,
        /// <summary>The device can be connected, but has no credentials yet.</summary>
        NotConnected = 1,
        Connected = 2,
        /// <summary>The account refused the stored credentials or lacks a permission: connect again.</summary>
        Expired = 3
    }
}