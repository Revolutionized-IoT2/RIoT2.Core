# AGENTS.md — RIoT2.Core

Applies to: this repository. Read the platform guide first:
[.github/AGENTS.md](https://github.com/Revolutionized-IoT2/.github/blob/main/AGENTS.md). It covers the
workspace map, platform-wide rules and the documentation rules. In the local workspace, every
`https://github.com/Revolutionized-IoT2/<Repo>/blob/main/<path>` link is the file
`C:\Src\RIoT2\<Repo>\<path>`; read the local file instead of fetching the URL.

## What this is

The RIoT2 core libraries, released from one tag as ten NuGet packages (GitHub Packages) since
1.13.0 (ADR 0005). Five .NET Standard 2.0 packages under `src/`, each
depending only on the ones below it: `RIoT2.Core.Contracts` (wire models, topics, JSON),
`.Mqtt` (MQTT client and service settings), `.Http`, `.Devices` (the plugin SDK) and `.Node` (the
node runtime). The `RIoT2.Core` facade and Newtonsoft.Json are gone since 2.0.0 (I45). `RIoT2.Core.Devices.Testing`,
`RIoT2.Core.Hosting` and the connector SDK `RIoT2.Connector.Sdk` are .NET 10. `RIoT2.Core.Devices.Build` packs plugin zips; `RIoT2.Core.Devices.Templates` is `dotnet new riot2-plugin`. Consumers reference the narrowest **packages** (I28); RIoT2.Tests
is the only project reference.

## Commands

Run from the workspace root (`C:\Src\RIoT2`), in PowerShell:

```powershell
dotnet build .\RIoT2.Core\RIoT2.Core.sln
dotnet build .\RIoT2.Core\RIoT2.Core.sln -p:CI=true
dotnet test .\RIoT2.Tests\RIoT2.Tests.csproj    # Core, Orchestrator and InfluxDB tests (project references)
dotnet test .\RIoT2.Tests\RIoT2.Tests.Integration\RIoT2.Tests.Integration.csproj -c Release    # End-to-end: broker, Orchestrator, Node, Devices plugin
```

- To check a consumer against unreleased Core, `dotnet pack` **every** project into
  `.\.localfeed`, clear that version from the NuGet cache, and restore with it as an extra source.
- Every push runs `.github/workflows/ci.yml` (build, pack smoke test of all packages, the template
  check `tools/verify-plugin-template.ps1`, secret scan). To release, push a tag `x.y.z`: `release.yml`
  validates, then packs and pushes all with that version ([CI guide](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/guides/ci.md)). Core's tests live in RIoT2.Tests.
- Shared settings: `Directory.Build.props`, `.editorconfig`; versions: `Directory.Packages.props`.

## Layout

| Path | Contents |
|---|---|
| `src/Contracts/` | `RIoT2.Core.Contracts` (System.Text.Json only since 2.0.0): `Constants` (topics, URLs), `Enums` (numbers are wire format), `Models/`, message and template interfaces, `Json` with `RIoT2JsonOptions`, its converters and `RIoT2JsonContext` (source-generated contract metadata), `ConfigurationHash`, `MeterNames`, `Schema/ContractSchemas` (JSON Schema export) |
| `src/Mqtt/` | `RIoT2.Core.Mqtt`: `MqttClient` (and the `RIoT2.Mqtt` meter), `MqttEventArgs`, `LogScope`, and `Configuration/`: `SettingsReader`, `MqttOptions`, `LoggingOptions`, `TelemetryOptions`, `SecurityOptions` |
| `src/Http/` | `RIoT2.Core.Http`: `Web`, `Security/` (`ApiKeyHandler`, the outbound URL policy) |
| `src/Devices/` | `RIoT2.Core.Devices`, the plugin SDK: `PluginBase`, `AsyncDeviceBase`, `DeviceBase` (`[Obsolete]` constructors since 2.0.0), device and service interfaces, `PluginHostContract`, `DeviceTemplates` |
| `src/Node/` | `RIoT2.Core.Node`, the node runtime: `NodeMqttService`, `DeviceServiceBase`, `DeviceRecoveryService` (restarts failed devices), `NodeConfigurationServiceBase`, `PluginPackageInstaller`, `DeviceSchedulerService` (Quartz), `NodeMetrics`, `CorrelationCache` |
| `src/Devices.Build/` | `RIoT2.Core.Devices.Build`: `build/*.targets` (`RIoT2PluginPack`, after `Publish`), the `PackPlugin` task and `PluginPackager` |
| `src/Devices.Templates/` | `RIoT2.Core.Devices.Templates`: `templates/riot2-plugin/` (sample device, tests, workflows, docs); the pack stamps the Core version |
| `Testing/` | `RIoT2.Core.Devices.Testing` (.NET 10): `PluginTestHost`, `PluginConformance`, `DeviceConfigurationBuilder` |
| `Hosting/` | `RIoT2.Core.Hosting` (.NET 10, Serilog, OpenTelemetry): `AddRIoT2Logging()`, `AddRIoT2Telemetry()`, `AddRIoT2Security()` |
| `Connector/` | `RIoT2.Connector.Sdk` (design 7.3): `AddRIoT2Connector`, `IConnectorSink`, `ConnectorPipeline` and its `ConnectorSpool`, `ConnectorMetrics` |
| `Directory.Build.repo.props` | The one version of every package |
| `contracts/golden/` | Golden files for every message, response and stored format; read by RIoT2.Tests, Elsa, UI and firmware tests |
| `contracts/schemas/`, `tools/SchemaExport/` | The contract JSON Schema, written by the tool on every build; the UI generates its models from it |

## Contracts implemented here

Core is the code side of these hub documents. Change both together:

- [mqtt-topics.md](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/mqtt-topics.md): `src/Contracts/Constants.cs`, `src/Contracts/Contract.cs`, `src/Contracts/Models/Report.cs`, `Command.cs`, `CommandResult.cs`, `ConfigurationCommand.cs`, `NodeOnlineMessage.cs`, `NodeStatusMessage.cs`, `src/Mqtt/Utils/MqttClient.cs`, `src/Node/Services/NodeMqttService.cs`
- [configuration.md](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/configuration.md): `src/Contracts/Models/NodeDeviceConfiguration.cs`, `DeviceConfiguration.cs`, templates, `src/Node/Abstracts/NodeConfigurationServiceBase.cs`
- [dashboard.md](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/dashboard.md): `ValueSchema.cs` and the dashboard models (`DashboardConfiguration.cs` and its parts), 2.2.0
- [http-api.md](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/http-api.md): the shared URLs in `src/Contracts/Constants.cs`

The firmware has its own copy of the topics and models in `RIoT2.Ard.Shared`. Contract changes
must stay compatible with it.

## Rules

- Keep the packages under `src/` on .NET Standard 2.0. A new type goes into the lowest package
  whose dependencies it needs; `Contracts` takes no dependency beyond the JSON libraries, and
  `Devices` none on MQTTnet, Quartz or Hosting (`CorePackageSplitTests` in RIoT2.Tests checks the
  layers). Declare a PackageReference for every assembly a package references outside .NET 10
  (1.14.1 fix); the same tests check it.
- Within a major version, public API changes must be **additive** (2.0.0 was the breaking one). Every consumer compiles against a pinned package
  version, and device plugins run inside the Node's Core version.
- Keep `PackageReference` items versionless; edit `Directory.Packages.props` for package versions.
- Serialize wire JSON with `Json.Serialize` / `Json.SerializeIgnoreNulls` (camelCase). Create
  messages with the `Create(string json)` factories.
- The files in `contracts/golden/` define the formats. A change to `Models/`, `ValueModel` or
  `src/Contracts/Utils/Json.cs` that alters them must regenerate them (RIoT2.Tests with `RIOT2_UPDATE_GOLDEN=1`),
  and every consumer in [contracts/golden/README.md](contracts/golden/README.md) must still pass.
  `contracts/schemas/` is generated: commit what the build writes (CI fails otherwise), and new
  root types go into `ContractSchemas.RootTypes`. Never commit a stored sample before replacing its credentials, tokens, IP and MAC addresses.
- `Json` writes exactly what Newtonsoft wrote (the configuration hashes depend on it;
  `JsonCompatibilityTests`, with Newtonsoft as a test-only reference since 2.0.0). Keep the member order
  modifier in `RIoT2JsonOptions`. New contract root types go into `RIoT2JsonContext` as well. Change `RIoT2JsonOptions` or a converter only with new golden files and hashes.
- A new optional property on a model must not change existing output: make it nullable and give
  it `[System.Text.Json.Serialization.JsonIgnore(Condition = WhenWritingNull)]`, and add it after the
  existing properties. Don't use `JsonProperty(Order)`: one
  ordered property reorders the whole object. `GoldenAdditiveContractTests` in RIoT2.Tests checks it.
- New golden message files must not start with `command-` or `report-` (read as a `Command` or `Report`).
- `contractVersion` stays 1 until a breaking change, which needs an ADR.
- A stored type implements `IStoredObject`; `stored-saved/` golden files pin its format.
- `PluginPackageInstaller` extracts only into `Plugins.new/` (zip-slip guard); refusals never
  touch `Plugins/`.
- New device code derives from `AsyncDeviceBase`, whose sync members throw (1.23.0). Hosts call
  devices only through `DeviceCalls`. `DeviceBase`'s constructors are `[Obsolete]` (2.0.0) so only
  devices deriving from it directly get the warning: `AsyncDeviceBase` must keep calling the
  `private protected` constructor. No `async void` or blocking waits (analyzers fail CI).
- Nullable is on (I32): optional or omitted-when-null contract members are `?`; rules in the hub's
  `build/README.md`.
- Plugins derive from `PluginBase`. Keep `PluginHostContract.SharedAssemblyPrefixes` the only list
  of assemblies the node shares with plugins; the node's `PluginLoadContext` reads it, and
  `RIoT2.Core.Devices.Build` compiles the same file (internal there, `DEVICES_BUILD_TASK`) to leave
  them out of the zip, so keep that file dependency-free. A change to
  `PluginConformance` changes what every plugin repository's CI accepts: say so in the CHANGELOG.
- `DeviceBase.ParameterRead` (the test kit's read recorder) and `BindOptions` stay internal.
- Don't bring back the internal rule engine or NCalc (ADR 0003).
- Security seams (design 7.5): `SecurityOptions.SupportedModes` stays `off` until `audit`/`on` are
  built. Every endpoint needs a `SecurityPolicies` policy or `[AllowAnonymous]`. Add
  `ApiKeyHandler` only to clients that call RIoT2 services, never to device or Internet clients.
- Record every released change in `CHANGELOG.md` under the version being tagged.

## Pitfalls

- `Json.Serialize` camel-cases **dictionary keys**, so `deviceParameters` keys arrive camel-cased;
  `DeviceOptions.Find` (binding and `GetConfiguration<T>`) matches case-insensitively, exact match
  first (C1, fixed in 1.16.0). New parameters go into an options class with `[DeviceParameter]`,
  keeping stored keys; `parameterDefinitions` is template-only and must stay optional.
- `MqttClient` uses QoS 1, so receivers must tolerate a duplicate; TLS with `RIOT2_MQTT_TLS` (1.18.0).
  Only `NodeMqttService` retains its last will and presence. Publishing before a start throws.
- Don't expose MQTTnet types from Core's public API: `MqttQos`, `MqttSubscription` and
  `MqttEventArgs` stand in for them, so a later MQTTnet 5 migration only touches `MqttClient`
  (plan M10).
- MQTT receive callbacks are serialized (one worker per client; receiving pauses at 1,000
  waiting). Don't await device I/O inside them: a configuration must be able to cancel a stalled command. `NodeMqttService` tracks at most 64
  commands and awaits them at shutdown.
- A command with a `correlationId` gets exactly one `CommandResult` from `NodeMqttService`, except
  when shutdown cancels it (none; the id is forgotten so the redelivery runs). A redelivery never
  runs: `duplicate` after `executed`, else the first `failed`/`unknownCommand` again. Any other
  cancellation is `failed`. Answer `rejected`, and forget the id, when the command didn't run and
  may run later (`DeviceNotReadyException`, a configuration being applied, the 64-command limit).
  Throw `UnknownCommandException` for a command no device owns (design 7.1).
- Desired state (design 7.2, 1.8.0): `NodeConfigurationServiceBase.LoadDeviceConfiguration` skips
  a command whose `hash` is applied with every device running, or being applied; a failed fetch
  keeps the current configuration and reports `failed` (never set `DeviceConfiguration` to `null`).
  The host reports `Applied`/`Failed`/`PendingRestart` on `ConfigurationStatus` and calls
  `SaveAppliedConfiguration`, or the status stays `applying`. `NodeMqttService` advertises `desired-state/1` only for a configuration
  service that implements `INodeConfigurationStatusSource`. The device diff key must keep ignoring
  the entry's `hash`, or the first hashed configuration restarts every device.
- `NodeMqttService` publishes reports through a bounded queue (1,000, oldest dropped), in order.
  Device events are synchronous: never handle one with `async void`; queue the work.
- `ValueModel` keeps JSON-looking strings and large integers as they are. Path updates throw
  `ArgumentException` when the parent is missing.
- Call `MqttClient.SetLastWill` before `Start`; `StopAsync` publishes it.
- `DeviceServiceBase.ReconfigureChangedDevicesAsync` compares each device's entry, serialized with
  `Json.Serialize`, with the one it was last initialized with. Keep that serialization
  deterministic: a field that changes on every download would restart the device every time.
- `<Version>` in `Directory.Build.repo.props` is the latest CHANGELOG heading until the first change
  after a release, then the next release. It must be at least what consumers pin: RIoT2.Tests
  references these projects and their packages at once, and NuGet picks the higher version.
- RIoT2.Tests' solution must list every project of `RIoT2.Core.sln`: a referenced project missing
  from the solution builds in Debug, and the end-to-end tests refuse a Debug `RIoT2.Core.Node`.
- The plugin pack task runs inside MSBuild, also on .NET Framework in Visual Studio: keep
  `src/Devices.Build/` on .NET Standard 2.0 with no run-time dependencies (no System.Text.Json),
  compiled against MSBuild 17.14 with `ExcludeAssets="runtime"`. The Node's
  `PluginCompatibilityTests` load a zip it packed.
- Keep Serilog and the ASP.NET Core framework out of the packages under `src/`: plugins reference them.
  Service-only hosting code goes in `Hosting/` (connectors: `Connector/`), and so does OpenTelemetry:
  Core instruments use `System.Diagnostics.Metrics` only. The connector SDK queues raw messages;
  sinks map them. Use `LogScope` names for ids in log scopes, so the text format shows them.
- A new, renamed or removed `riot2.*` instrument changes the
  [metrics contract](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/contracts/metrics.md) and the Grafana dashboard in the hub's `deploy/`;
  RIoT2.Tests `MetricsTests` pins the names. `riot2.node.device_restarts` must stay at zero for an
  unchanged configuration.
- Services read settings only through an options type built with `SettingsReader` (plan M4); no
  service calls `Environment.GetEnvironmentVariable`. Messages keep the format
  `Invalid {component} configuration: …`, which the services' tests pin.

## Related work

- [M1](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/plans/m01-split-core-packages.md): the package split (steps 1–3 in I27, 4–5 in I28, the facade removed in I45, 2.0.0).
- [M2](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/plans/m02-system-text-json-persistence.md): one JSON stack.
- [M10](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/plans/m10-mqtt-client-robustness.md): MQTT client robustness (TLS: I34, I51).
- [M12](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/plans/m12-device-plugin-sdk.md) ([ADR 0014](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/adr/0014-device-plugin-sdk.md)): the `RIoT2.Core.Devices*` plugin SDK packages.
- Backlog items 2 and 12 in [open-issues.md](https://github.com/Revolutionized-IoT2/.github/blob/main/docs/backlog/open-issues.md).
