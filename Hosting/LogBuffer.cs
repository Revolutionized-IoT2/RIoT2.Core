using RIoT2.Core.Models;
using RIoT2.Core.Utils;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Display;
using System.Globalization;

namespace RIoT2.Core.Hosting;

/// <summary>
/// The last <see cref="Capacity"/> distinct warnings and errors a service logged (Core 2.6.0), in memory, for its log
/// endpoint. <see cref="RIoT2Logging.AddRIoT2Logging"/> registers it.
/// </summary>
public sealed class LogBuffer : ILogEventSink
{
    public const int Capacity = 200;

    private const int MessageLength = 1000;
    private const int ExceptionLength = 500;

    // The message as the text log shows it: strings without quotes.
    private static readonly MessageTemplateTextFormatter MessageFormatter = new("{Message:lj}", CultureInfo.InvariantCulture);

    private readonly Lock _gate = new();
    private readonly List<ServiceLogEntry> _entries = [];

    /// <summary>Applied to messages and exceptions when read, so a host can hide secrets it knows.</summary>
    public Func<Func<string, string>>? Redactor { get; set; }

    public void Emit(LogEvent logEvent)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        if (logEvent.Level < LogEventLevel.Warning)
            return;

        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        MessageFormatter.Format(logEvent, writer);
        var entry = new ServiceLogEntry
        {
            TimeStamp = logEvent.Timestamp.ToUnixTimeSeconds(),
            Level = logEvent.Level switch { LogEventLevel.Warning => "warning", LogEventLevel.Error => "error", _ => "critical" },
            Source = Text(logEvent, "SourceContext") ?? "",
            Message = Truncate(writer.ToString(), MessageLength),
            Exception = logEvent.Exception == null ? null : Truncate(Messages(logEvent.Exception), ExceptionLength),
            DeviceId = Text(logEvent, LogScope.DeviceId),
            Count = 1
        };

        lock (_gate)
        {
            var existing = _entries.FindIndex(e => e.Level == entry.Level && e.Source == entry.Source
                && e.Message == entry.Message && e.DeviceId == entry.DeviceId);
            if (existing >= 0)
            {
                entry.Count = _entries[existing].Count + 1;
                _entries.RemoveAt(existing);
            }
            else if (_entries.Count >= Capacity)
                _entries.RemoveAt(0);
            _entries.Add(entry);
        }
    }

    /// <summary>The entries, newest first.</summary>
    public List<ServiceLogEntry> Entries()
    {
        var redact = Redactor?.Invoke() ?? (text => text);
        lock (_gate)
        {
            return Enumerable.Reverse(_entries).Select(e => new ServiceLogEntry
            {
                TimeStamp = e.TimeStamp,
                Level = e.Level,
                Source = e.Source,
                Message = redact(e.Message),
                Exception = e.Exception == null ? null : redact(e.Exception),
                DeviceId = e.DeviceId,
                Count = e.Count
            }).ToList();
        }
    }

    private static string? Text(LogEvent logEvent, string name) =>
        logEvent.Properties.TryGetValue(name, out var value) && value is ScalarValue { Value: string text } && text.Length > 0 ? text : null;

    // Each exception's message down the chain, without stack traces.
    private static string Messages(Exception exception)
    {
        var messages = new List<string>();
        for (Exception? e = exception; e != null && messages.Count < 5; e = e.InnerException)
        {
            if (!messages.Contains(e.Message))
                messages.Add(e.Message);
        }
        return string.Join(" → ", messages);
    }

    private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length] + "…";
}
