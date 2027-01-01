using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RIoT2.Core.Abstracts;
using RIoT2.Core.Interfaces;
using RIoT2.Core.Models;

namespace RIoT2.Core.Services
{
    /// <summary>The node's defaults for retrying failed devices.</summary>
    public sealed class DeviceRecoveryOptions
    {
        /// <summary>Retries after 1, 2, 5, 15 and 30 minutes.</summary>
        public static readonly IReadOnlyList<int> DefaultRetryDelaysSeconds = new[] { 60, 120, 300, 900, 1800 };

        /// <summary>The most retries a configuration can ask for.</summary>
        public const int MaxRetries = 20;

        /// <summary>The longest delay before a retry: one day.</summary>
        public const int MaxDelaySeconds = 86400;

        /// <summary>For devices whose configuration has no <see cref="DeviceConfiguration.RetryDelaysSeconds"/>; empty turns retries off.</summary>
        public IReadOnlyList<int> RetryDelaysSeconds { get; set; } = DefaultRetryDelaysSeconds;

        /// <summary>How often devices are checked.</summary>
        public TimeSpan CheckInterval { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>A restarted device must run this long before its retries start over, so a flapping device gives up too.</summary>
        public TimeSpan StableAfter { get; set; } = TimeSpan.FromMinutes(5);

        /// <summary>The clock; tests replace it.</summary>
        public Func<DateTimeOffset> Clock { get; set; } = () => DateTimeOffset.UtcNow;

        /// <summary>Whether <paramref name="delays"/> has at most <see cref="MaxRetries"/> delays of 1 second to a day.</summary>
        public static bool IsValid(IReadOnlyList<int> delays) =>
            delays != null && delays.Count <= MaxRetries && delays.All(d => d >= 1 && d <= MaxDelaySeconds);
    }

    /// <summary>
    /// Restarts configured devices that are in <see cref="DeviceState.Error"/>, whatever put them there (a failed
    /// start, refresh, or the device itself), after each delay of the device's retry policy. After the last retry the
    /// device stays in error until it is restarted by hand or gets a new configuration. Devices that couldn't be
    /// configured aren't retried: a retry can't fix their configuration.
    /// </summary>
    public sealed class DeviceRecoveryService : IHostedService, IDisposable
    {
        private readonly ILogger<DeviceRecoveryService> _logger;
        private readonly DeviceServiceBase _devices;
        private readonly DeviceRecoveryOptions _options;
        private readonly Dictionary<IDevice, Episode> _episodes = new Dictionary<IDevice, Episode>();
        private readonly SemaphoreSlim _checking = new SemaphoreSlim(1, 1);
        private CancellationTokenSource? _stopping;
        private Task _loop = Task.CompletedTask;

        public DeviceRecoveryService(ILogger<DeviceRecoveryService> logger, DeviceServiceBase devices, DeviceRecoveryOptions options)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _devices = devices ?? throw new ArgumentNullException(nameof(devices));
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _stopping?.Dispose();
            _stopping = new CancellationTokenSource();
            var token = _stopping.Token;
            _loop = Task.Run(() => RunAsync(token));
            return Task.CompletedTask;
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _stopping?.Cancel();
            await _loop.ConfigureAwait(false);
        }

        /// <summary>The retries of a failed device, or <c>null</c> when it runs or isn't retried.</summary>
        public DeviceRecoveryStatus? GetStatus(IDevice device)
        {
            lock (_episodes)
            {
                if (!_episodes.TryGetValue(device, out var episode) || (!episode.Attempting && device.State != DeviceState.Error))
                    return null;
                return new DeviceRecoveryStatus
                {
                    Attempt = episode.Attempts,
                    MaxAttempts = episode.Delays.Count,
                    NextAttemptAt = episode.NextAt?.ToUnixTimeSeconds(),
                    GaveUp = episode.GaveUp
                };
            }
        }

        /// <summary>Forgets a device's retries, so a manual restart starts over.</summary>
        public void Reset(IDevice device)
        {
            lock (_episodes)
                _episodes.Remove(device);
        }

        /// <summary>One pass over the devices; the hosted service calls it every <see cref="DeviceRecoveryOptions.CheckInterval"/>.</summary>
        public async Task CheckAsync(CancellationToken cancellationToken)
        {
            await _checking.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                foreach (var device in _devices.Devices.ToList())
                {
                    var episode = Update(device);
                    if (episode != null)
                        await RetryAsync(device, episode, cancellationToken).ConfigureAwait(false);
                }
            }
            finally { _checking.Release(); }
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(_options.CheckInterval, cancellationToken).ConfigureAwait(false);
                    await CheckAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
                catch (Exception x)
                {
                    _logger.LogError(x, "Could not check the devices for recovery");
                }
            }
        }

        // Tracks the device's episode; returns it when a retry is due.
        private Episode? Update(IDevice device)
        {
            var key = _devices.AppliedKey(device);
            var now = _options.Clock();
            lock (_episodes)
            {
                _episodes.TryGetValue(device, out var episode);
                // A new configuration starts over.
                if (episode != null && episode.Key != key)
                {
                    _episodes.Remove(device);
                    episode = null;
                }
                if (key == null)
                    return null;

                if (device.State == DeviceState.Running)
                {
                    if (episode == null)
                        return null;
                    if (episode.HealthySince == null)
                    {
                        episode.HealthySince = now;
                        episode.NextAt = null;
                        episode.GaveUp = false;
                    }
                    else if (now - episode.HealthySince >= _options.StableAfter)
                        _episodes.Remove(device);
                    return null;
                }
                if (device.State != DeviceState.Error)
                    return null;

                if (episode == null)
                {
                    var delays = Delays(device.Configuration);
                    if (delays.Count == 0)
                        return null;
                    _episodes[device] = episode = new Episode(key, delays);
                    Schedule(device, episode, now);
                }
                else if (episode.HealthySince != null)
                {
                    episode.HealthySince = null;
                    if (episode.Attempts >= episode.Delays.Count)
                        GiveUp(device, episode);
                    else
                        Schedule(device, episode, now);
                }

                return !episode.GaveUp && episode.NextAt <= now ? episode : null;
            }
        }

        private async Task RetryAsync(IDevice device, Episode episode, CancellationToken cancellationToken)
        {
            lock (_episodes)
            {
                episode.Attempting = true;
                episode.Attempts++;
                episode.NextAt = null;
            }

            var running = false;
            Exception? failure = null;
            var aborted = false;
            try
            {
                _logger.LogInformation("Restarting device {Device} [{DeviceId}], retry {Attempt} of {MaxAttempts}",
                    device.Name, device.Id, episode.Attempts, episode.Delays.Count);
                running = await _devices.RestartDeviceAsync(device, true, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            // Cancelled by a reconfiguration or stop: the retry doesn't count. An HTTP timeout is cancellation too,
            // but leaves the device in error.
            catch (OperationCanceledException) when (device.State != DeviceState.Error) { aborted = true; }
            catch (Exception x)
            {
                failure = x;
            }
            finally
            {
                lock (_episodes)
                    episode.Attempting = false;
            }

            lock (_episodes)
            {
                var now = _options.Clock();
                if (aborted)
                {
                    episode.Attempts--;
                    episode.NextAt = now + TimeSpan.FromSeconds(episode.Delays[episode.Attempts]);
                }
                else if (running)
                {
                    episode.HealthySince = now;
                    _logger.LogInformation("Device {Device} [{DeviceId}] recovered after {Attempt} retries",
                        device.Name, device.Id, episode.Attempts);
                }
                else if (episode.Attempts >= episode.Delays.Count)
                    GiveUp(device, episode, failure);
                else
                    Schedule(device, episode, now, failure);
            }
        }

        private void Schedule(IDevice device, Episode episode, DateTimeOffset now, Exception? failure = null)
        {
            var delay = TimeSpan.FromSeconds(episode.Delays[episode.Attempts]);
            episode.NextAt = now + delay;
            _logger.LogWarning(failure, "Device {Device} [{DeviceId}] failed: {Message}. Retry {Attempt} of {MaxAttempts} in {Delay}.",
                device.Name, device.Id, device.StateMessage, episode.Attempts + 1, episode.Delays.Count, delay);
        }

        private void GiveUp(IDevice device, Episode episode, Exception? failure = null)
        {
            episode.GaveUp = true;
            episode.NextAt = null;
            _logger.LogError(failure, "Device {Device} [{DeviceId}] did not recover after {MaxAttempts} retries: {Message}. " +
                "Restart the device or the node, or save its configuration, to try again.",
                device.Name, device.Id, episode.Delays.Count, device.StateMessage);
        }

        private IReadOnlyList<int> Delays(DeviceConfiguration configuration)
        {
            var delays = configuration?.RetryDelaysSeconds;
            if (delays == null)
                return _options.RetryDelaysSeconds;
            if (DeviceRecoveryOptions.IsValid(delays))
                return delays;
            _logger.LogWarning("Device {Device} has an invalid retryDelaysSeconds; the node's default is used.", configuration!.Name);
            return _options.RetryDelaysSeconds;
        }

        public void Dispose()
        {
            _stopping?.Cancel();
            _stopping?.Dispose();
            _stopping = null;
        }

        private sealed class Episode
        {
            public Episode(string key, IReadOnlyList<int> delays)
            {
                Key = key;
                Delays = delays;
            }

            public string Key { get; }
            public IReadOnlyList<int> Delays { get; }
            public int Attempts { get; set; }
            public DateTimeOffset? NextAt { get; set; }
            public DateTimeOffset? HealthySince { get; set; }
            public bool Attempting { get; set; }
            public bool GaveUp { get; set; }
        }
    }
}
