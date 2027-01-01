using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using RIoT2.Core.Abstracts;

namespace RIoT2.Core.Services
{
    /// <summary>
    /// Restarts the node or one of its devices for <see cref="NodeMqttService"/>'s
    /// <see cref="Constants.SystemRestartCommandId"/> and <see cref="Constants.SystemDeviceRestartCommandId"/>.
    /// </summary>
    public interface INodeRestartHandler
    {
        Task RestartNodeAsync(CancellationToken cancellationToken);

        Task RestartDeviceAsync(string deviceId, CancellationToken cancellationToken);
    }

    /// <summary>Restarts a device with its current configuration, or the node through the host.</summary>
    public sealed class NodeRestartService : INodeRestartHandler
    {
        private readonly ILogger<NodeRestartService> _logger;
        private readonly DeviceServiceBase _devices;
        private readonly DeviceRecoveryService? _recovery;
        private readonly Action _restartNode;

        /// <param name="restartNode">Stops the host, so its supervisor (the container's restart policy) starts it again.</param>
        public NodeRestartService(ILogger<NodeRestartService> logger, DeviceServiceBase devices, Action restartNode,
            DeviceRecoveryService? recovery = null)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _devices = devices ?? throw new ArgumentNullException(nameof(devices));
            _restartNode = restartNode ?? throw new ArgumentNullException(nameof(restartNode));
            _recovery = recovery;
        }

        public Task RestartNodeAsync(CancellationToken cancellationToken)
        {
            _logger.LogWarning("Restarting the node on request");
            _restartNode();
            return Task.CompletedTask;
        }

        public async Task RestartDeviceAsync(string deviceId, CancellationToken cancellationToken)
        {
            var device = _devices.Devices.FirstOrDefault(d => d.Id == deviceId);
            if (device == null)
            {
                _logger.LogWarning("Could not restart device {DeviceId}: no device has that id", deviceId);
                return;
            }
            _logger.LogInformation("Restarting device {Device} [{DeviceId}] on request", device.Name, device.Id);
            // A manual restart starts the retries over.
            _recovery?.Reset(device);
            if (!await _devices.RestartDeviceAsync(device, false, cancellationToken).ConfigureAwait(false))
                _logger.LogWarning("Device {Device} [{DeviceId}] did not start: {Message}", device.Name, device.Id,
                    string.IsNullOrEmpty(device.StateMessage) ? "it has no applied configuration" : device.StateMessage);
        }
    }
}
