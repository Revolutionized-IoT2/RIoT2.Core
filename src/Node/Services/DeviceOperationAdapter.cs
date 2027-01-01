using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using RIoT2.Core.Interfaces;
using RIoT2.Core.Models;
using RIoT2.Core.Plugins;
using RIoT2.Core.Utils;

namespace RIoT2.Core.Services
{
    // Serializes a device's operations and calls it only through DeviceCalls (async; plan M12 step 5).
    internal sealed class DeviceOperationAdapter : IDisposable
    {
        private readonly IDevice _device;
        // Each call runs in a scope with the device id, which the work it starts keeps (ExecutionContext).
        private readonly ILogger? _logger;
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);
        private readonly object _sync = new object();
        private CancellationTokenSource _run = new CancellationTokenSource();
        private bool _accepting;
        private bool _owned;

        public DeviceOperationAdapter(IDevice device, ILogger? logger = null)
        {
            _device = device;
            _logger = logger;
        }

        public bool IsActive { get { lock (_sync) return _accepting && _device.State == DeviceState.Running; } }

        public void Cancel()
        {
            lock (_sync)
            {
                _accepting = false;
                _run.Cancel();
            }
        }

        public async Task InitializeAsync(DeviceConfiguration configuration, CancellationToken cancellationToken)
        {
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (_owned)
                    throw new InvalidOperationException("Stop the device before replacing its configuration.");
                using (_logger.BeginIdScope(LogScope.DeviceId, configuration.Id))
                    _device.Initialize(configuration);
            }
            finally { _gate.Release(); }
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                using var scope = _logger.BeginIdScope(LogScope.DeviceId, _device.Id);
                if (_owned)
                {
                    Cancel();
                    await DeviceCalls.StopAsync(_device, cancellationToken).ConfigureAwait(false);
                    _owned = false;
                }
                lock (_sync)
                {
                    _run.Dispose();
                    _run = new CancellationTokenSource();
                    _accepting = true;
                    _owned = true;
                }
                using (var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _run.Token))
                {
                    await DeviceCalls.StartAsync(_device, linked.Token).ConfigureAwait(false);
                    linked.Token.ThrowIfCancellationRequested();
                }
            }
            catch
            {
                Cancel();
                throw;
            }
            finally { _gate.Release(); }
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            Cancel();
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (!_owned)
                    return;
                using (_logger.BeginIdScope(LogScope.DeviceId, _device.Id))
                    await DeviceCalls.StopAsync(_device, cancellationToken).ConfigureAwait(false);
                _owned = false;
            }
            finally { _gate.Release(); }
        }

        public Task CommandAsync(string id, string value, CancellationToken cancellationToken) =>
            RunAsync(token => DeviceCalls.ExecuteCommandAsync(_device, id, value, token), cancellationToken);

        public Task RefreshAsync(string group, string name, CancellationToken cancellationToken) =>
            RunAsync(token => DeviceCalls.RefreshAsync(_device, group, name, token), cancellationToken);

        private async Task RunAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
        {
            CancellationTokenSource linked;
            lock (_sync)
            {
                if (!_accepting)
                    throw new DeviceNotReadyException("The device is not accepting work.");
                linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _run.Token);
            }
            using (linked)
            {
                await _gate.WaitAsync(linked.Token).ConfigureAwait(false);
                try
                {
                    linked.Token.ThrowIfCancellationRequested();
                    if (!IsActive)
                        throw new DeviceNotReadyException("The device is not running.");
                    using (_logger.BeginIdScope(LogScope.DeviceId, _device.Id))
                        await operation(linked.Token).ConfigureAwait(false);
                    linked.Token.ThrowIfCancellationRequested();
                }
                finally { _gate.Release(); }
            }
        }

        public void Dispose()
        {
            _run.Dispose();
            _gate.Dispose();
        }
    }
}
