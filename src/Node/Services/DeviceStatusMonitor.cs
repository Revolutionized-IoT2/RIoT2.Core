using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RIoT2.Core.Interfaces.Services;
using RIoT2.Core.Models;
using RIoT2.Core.Utils;

namespace RIoT2.Core.Services
{
    /// <summary>The node's devices and their states; <see cref="NodeMqttService"/> publishes them on every change.</summary>
    public interface INodeDeviceStatusSource
    {
        NodeDevicesMessage Current { get; }

        event Action? Changed;
    }

    /// <summary>Checks the devices' states and raises <see cref="Changed"/> when one of them, or its retries, changed.</summary>
    public sealed class DeviceStatusMonitor : IHostedService, INodeDeviceStatusSource, IDisposable
    {
        private readonly ILogger<DeviceStatusMonitor> _logger;
        private readonly IDeviceService _devices;
        private readonly DeviceRecoveryService? _recovery;
        private readonly TimeSpan _interval;
        private readonly object _gate = new object();
        private string _last = "";
        private CancellationTokenSource? _stopping;
        private Task _loop = Task.CompletedTask;

        public DeviceStatusMonitor(ILogger<DeviceStatusMonitor> logger, IDeviceService devices,
            DeviceRecoveryService? recovery = null, TimeSpan? interval = null)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _devices = devices ?? throw new ArgumentNullException(nameof(devices));
            _recovery = recovery;
            _interval = interval ?? TimeSpan.FromSeconds(2);
        }

        public event Action? Changed;

        public NodeDevicesMessage Current => new NodeDevicesMessage { Devices = Read(), TimeStamp = DateTime.UtcNow.ToEpoch() };

        /// <summary>Raises <see cref="Changed"/> when the states differ from the last check.</summary>
        public void Check()
        {
            lock (_gate)
            {
                var states = Json.Serialize(Read());
                if (states == _last)
                    return;
                _last = states;
            }
            Changed?.Invoke();
        }

        private List<DeviceStatus> Read() => (_devices.Devices ?? new List<Interfaces.IDevice>()).ToList()
            .Where(d => d.State != DeviceState.Unknown)
            .Select(d => new DeviceStatus
            {
                Id = d.Id,
                Name = d.Name,
                Message = d.StateMessage,
                State = d.State,
                Recovery = _recovery?.GetStatus(d)
            })
            .ToList();

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _stopping?.Dispose();
            _stopping = new CancellationTokenSource();
            var token = _stopping.Token;
            _loop = Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(_interval, token).ConfigureAwait(false);
                        Check();
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested) { }
                    catch (Exception x)
                    {
                        _logger.LogError(x, "Could not read the device states");
                    }
                }
            });
            return Task.CompletedTask;
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _stopping?.Cancel();
            await _loop.ConfigureAwait(false);
        }

        public void Dispose()
        {
            _stopping?.Cancel();
            _stopping?.Dispose();
            _stopping = null;
        }
    }
}
