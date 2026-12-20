
using Docker.DotNet;
using Docker.DotNet.Models;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MsgPack.Serialization;
using Newtonsoft.Json;
using RakNet;
using Stormancer.Server.Plugins.GameSession.ServerProviders;
using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using System.Linq;
using System.Reactive;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace Stormancer.GameServers.Agent
{
    /// <summary>
    /// Docker container event types.
    /// </summary>
    public enum ContainerEventType
    {
        /// <summary>
        /// Container started
        /// </summary>
        Start,

        /// <summary>
        /// Container stopped.
        /// </summary>
        Stop
    }

    /// <summary>
    /// Results of a start container operation.
    /// </summary>
    public class StartContainerResult
    {
        /// <summary>
        /// Gets a boolean indicating whether
        /// </summary>
        public bool Success { get; init; }

        /// <summary>
        /// The container created.
        /// </summary>
        public ServerContainer? Container { get; init; }

        /// <summary>
        /// Error message if the operation was not successful.
        /// </summary>
        public string? Error { get; init; }
    }
    internal class DockerService : IProgress<Message>
    {
        private object _lock = new object();

        private DockerClient _docker;
        private readonly ILogger _logger;
        private readonly IOptionsMonitor<DockerAgentConfigurationOptions> _configuration;
        private readonly PortsManager _portsManager;
        private readonly Messager _messager;
        private DockerAgentConfigurationOptions Options => _configuration.CurrentValue;



        public DockerService(
            ILogger<DockerService> logger,
            IOptionsMonitor<DockerAgentConfigurationOptions> configuration,
            PortsManager portsManager,
            Messager messager)
        {
            var dockerConfig = new DockerClientBuilder();


            _docker = dockerConfig.Build();
            _logger = logger;
            _configuration = configuration;
            _portsManager = portsManager;
            _messager = messager;

            _ = StartMonitorDocker();
        }



        public string AgentId => Options.Name;
        public async Task<bool> IsDockerRunning()
        {
            try
            {
                await _docker.System.PingAsync();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public async Task StartAgent(CancellationToken cancellationToken)
        {
            if (IsRunning)
            {
                return;
            }
            while (!await IsDockerRunning() && !cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(1000);
                _logger.LogError("Failed to contact the docker daemon.");
            }
            _logger.LogInformation("Docker agent found.");
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            var containers = await _docker.Containers.ListContainersAsync(new ContainersListParameters { All = true });
            foreach (var container in containers)
            {


                try
                {
                    if (container.State.Contains("running", StringComparison.InvariantCultureIgnoreCase) && (container.Labels?.TryGetValue("stormancer.agent.owner", out var ownerName) ?? false) && ownerName == AgentId)
                    {
                        //labels["stormancer.agent.clientId"] = agentId.ToString();
                        //labels["stormancer.reservedMemory"] = reservedMemory.ToString();
                        //labels["stormancer.reservedCpu"] = reservedCpu.ToString();
                        //labels["stormancer.crashReportConfig"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(crashReportConfiguration)));
                        var name = container.Names?.FirstOrDefault() ?? "<unknown>";
                        var reservedMemory = container.Labels.TryGetValue("stormancer.reservedMemory", out var str) ? int.TryParse(str, out var mem) ? mem : 0 : 0;
                        var reservedCpu = container.Labels.TryGetValue("stormancer.reservedCpu", out str) ? float.TryParse(str, out var cpu) ? cpu : 0 : 0;
                        var expiresOn = container.Labels.TryGetValue("stormancer.expiresOn", out str) ? DateTime.TryParse(str, out var date) ? date : DateTime.UtcNow : DateTime.UtcNow;
                        var reservedPorts = container.Labels.TryGetValue("stormancer.reservedPorts", out var reservedPortsStr) ? reservedPortsStr.Split(',').Select(ushort.Parse) : Enumerable.Empty<ushort>();

                        _logger.Log(LogLevel.Information, "Loading running container {name}, expiresOn={expiresOn}, reservedPorts={reservedPorts}", name, expiresOn, reservedPortsStr);
                        Server.Plugins.GameSession.ServerProviders.CrashReportConfiguration? crashReportConfiguration = null;
                        try
                        {
                            crashReportConfiguration = JsonConvert.DeserializeObject<Server.Plugins.GameSession.ServerProviders.CrashReportConfiguration>(Encoding.UTF8.GetString(Convert.FromBase64String(container.Labels["stormancer.crashReportConfig"])));
                        }
                        catch (Exception) { }

                        var serverContainer = new ServerContainer(0, name, container.Image, container.Created, reservedMemory, reservedCpu, crashReportConfiguration ?? new Server.Plugins.GameSession.ServerProviders.CrashReportConfiguration(), expiresOn)
                        {
                            DockerContainerId = container.ID
                        };

                        foreach (var port in reservedPorts)
                        {
                            serverContainer.AssociateResource(_portsManager.AcquirePort(port));
                        }
                        _trackedContainers.Add(name, serverContainer);

                    }
                    else
                    {

                    }
                }
                catch (Exception ex)
                {
                    _logger.Log(LogLevel.Error, "An error occurred while trying to destroy container '{containerId}' state={state}, ex={ex}", container.ID, container.State, ex);
                }

            }

            _ = RunAsync(cancellationToken);

        }


        private async Task RunAsync(CancellationToken cancellationToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
            var containersToKill = new Queue<(string id, ServerContainer container)>();
            while (!cancellationToken.IsCancellationRequested)
            {
                await timer.WaitForNextTickAsync(cancellationToken);


                lock (_lock)
                {
                    foreach (var (id, container) in _trackedContainers)
                    {
                        if (container.ExpiresOn < DateTime.UtcNow)
                        {
                            containersToKill.Enqueue((id, container));
                        }
                    }


                }

                while (containersToKill.TryDequeue(out var tuple))
                {

                    var (id, container) = tuple;
                    try
                    {
                        await StopContainer(container.AgentId, id, 10);
                    }

                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "An error occurred while trying to kill the expired container '{containerId}'", id);
                    }
                }

            }
        }

        private Dictionary<string, ServerContainer> _trackedContainers = new Dictionary<string, ServerContainer>();

        public long TotalMemory => Options.MaxMemory;
        public float TotalCpu => Options.MaxCpu;

        public bool IsRunning { get; private set; }
        public long UsedMemory
        {
            get
            {
                lock (_lock)
                {
                    return _trackedContainers.Sum(kvp => kvp.Value.Memory);
                }
            }
        }

        public float UsedCpu
        {
            get
            {
                lock (_lock)
                {
                    return _trackedContainers.Sum(kvp => kvp.Value.CpuQuota);
                }
            }

        }

        public Action<ServerContainerStateChange>? OnContainerStateChanged { get; set; }

        private Dictionary<string, Task> _pendingDownloads = new Dictionary<string, Task>();
        private object _syncRoot = new object();

        public Task DownloadImageAsync(string image, DockerCredentials? credentials, CancellationToken cancellationToken)
        {
            lock (_syncRoot)
            {

                if (!_pendingDownloads.TryGetValue(image, out var task))
                {

                    async Task DownloadImageImpl(string image, DockerCredentials? credentials, CancellationToken cancellationToken)
                    {
                        try
                        {
                            var images = await _docker.Images.ListImagesAsync(new ImagesListParameters { All = true });
                            if (!images.Any(i => i.RepoTags?.Contains(image) ?? false))
                            {

                                _logger.Log(LogLevel.Information, "Downloading image {name}...", image);
                                await _docker.Images.CreateImageAsync(
                                    new ImagesCreateParameters { FromImage = image },
                                    credentials != null ? new AuthConfig
                                    {
                                        Username = credentials.Login,
                                        Password = credentials.Password

                                    } : new AuthConfig { }
                                , NullDockerJsonMessageProgress.Instance);

                                images = await _docker.Images.ListImagesAsync(new ImagesListParameters { All = true });

                                if (!images.Any(i => i.RepoTags?.Contains(image) ?? false))
                                {
                                    _logger.Log(LogLevel.Error, "Image {image} not found.", image);
                                    throw new InvalidOperationException($"Image {image} not found.");
                                }
                                else
                                {
                                    _logger.Log(LogLevel.Information, "Image {image} downloaded.", image);
                                    var latest = image.Substring(0, image.IndexOf(":")) + ":latest";
                                    try
                                    {
                                        await _docker.Images.DeleteImageAsync(latest, new ImageDeleteParameters { }, cancellationToken);
                                    }
                                    catch (DockerImageNotFoundException)
                                    {
                                        // The image didn't exist already, we can ignore this error.
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.Log(LogLevel.Error, ex, "An error occured while trying to delete '{image}'. Credentials={login}. passwordSet={passwordSet}", latest, credentials?.Login, !string.IsNullOrEmpty(credentials?.Password));
                                    }

                                }

                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.Log(LogLevel.Error, ex, "An error occured while trying to downlad '{image}' : {ex}. Credentials={login}. passwordSet={passwordSet}", image, ex, credentials?.Login, !string.IsNullOrEmpty(credentials?.Password));
                        }
                        finally
                        {
                            lock (_syncRoot)
                            {
                                _pendingDownloads.Remove(image);
                            }
                        }
                    }
                    task = DownloadImageImpl(image, credentials, cancellationToken);

                    if (!task.IsCompleted)
                    {
                        _pendingDownloads.Add(image, task);
                    }


                }
                return task;
            }


        }

        public async Task UpdatePreloadedImageList(IEnumerable<string> images, Dictionary<string, DockerCredentials> credentials, CancellationToken cancellationToken)
        {
            bool TryGetCredentials(string image, Dictionary<string, DockerCredentials> credentials, [NotNullWhen(true)] out DockerCredentials? dockerCredentials)
            {
                var index = image.IndexOf('/');
                if (index <= 0)
                {
                    dockerCredentials = null;
                    return false;
                }
                var repository = image.Substring(0, index);
                return credentials.TryGetValue(repository, out dockerCredentials);

            }

            foreach (var image in images)
            {
                try
                {
                    if (TryGetCredentials(image, credentials, out var creds))
                    {
                        await DownloadImageAsync(image, creds, cancellationToken);
                    }
                }
                catch (DockerApiException ex)
                {

                    _logger.LogError(ex, "Failed to download image {image}.", image);
                }
            }
        }

        public async Task<StartContainerResult> StartContainer(
            int agentId,
            string image,
            string name,
            Dictionary<string, string> labels,
            Dictionary<string, string> environmentVariables,
            long memoryLimit,
            float cpuLimit,
            long reservedMemory,
            float reservedCpu,
            DateTime? expiresOn,
            DockerCredentials? credentials,
            CrashReportConfiguration crashReportConfiguration,
            CancellationToken cancellationToken)
        {
            _logger.Log(LogLevel.Information, "Starting docker container {name} from image '{image}'.", name, image);
            ServerContainer serverContainer;
            lock (_lock)
            {
                if (reservedMemory + this.UsedMemory > this.TotalMemory)
                {
                    return new StartContainerResult { Success = false, Error = "unableToSatisfyResourceReservation" };
                }

                if (reservedCpu + this.UsedCpu > this.TotalCpu)
                {
                    return new StartContainerResult { Success = false, Error = "unableToSatisfyResourceReservation" };
                }
                serverContainer = new ServerContainer(agentId, name, image, DateTime.UtcNow, reservedMemory, reservedCpu, crashReportConfiguration, expiresOn);
                _trackedContainers.Add(name, serverContainer);
            }

            try
            {

                await DownloadImageAsync(image, credentials, cancellationToken);

                var images = await _docker.Images.ListImagesAsync(new ImagesListParameters { All = true });
                if (!images.Any(i => i.RepoTags?.Contains(image) ?? false))
                {
                    _logger.Log(LogLevel.Information, "Downloading image {name}...", image);
                    await _docker.Images.CreateImageAsync(new ImagesCreateParameters { FromImage = image }, credentials != null ? new AuthConfig { Username = credentials.Login, Password = credentials.Password } : new AuthConfig { }, NullDockerJsonMessageProgress.Instance);
                    images = await _docker.Images.ListImagesAsync(new ImagesListParameters { All = true });

                    if (!images.Any(i => i.RepoTags?.Contains(image) ?? false))
                    {
                        _logger.Log(LogLevel.Error, "Image {name} not found.", image);
                        throw new InvalidOperationException($"Image {image} not found.");
                    }
                    else
                    {
                        _logger.Log(LogLevel.Information, "Image {name} downloaded.", image);
                    }
                }

                var publicIp = Options.PublicIp;
                if (publicIp == null)
                {
                    throw new InvalidOperationException("'PublicIp' not set in the configuration.");
                }

                var portReservation = _portsManager.AcquirePort();
                environmentVariables["Stormancer_Server_Port"] = portReservation.Port.ToString();
                /*
                 { "Stormancer_Server_PublishedAddresses", server.PublicIp },
                    { "Stormancer_Server_PublishedPort", server.ServerPort.ToString() }
                 */
                environmentVariables["Stormancer_Server_PublishedAddresses"] = publicIp;
                environmentVariables["Stormancer_Server_PublishedPort"] = portReservation.Port.ToString();
                labels["stormancer.agent"] = AgentId;
                labels["stormancer.agent.clientId"] = agentId.ToString();
                labels["stormancer.reservedMemory"] = reservedMemory.ToString();
                labels["stormancer.reservedCpu"] = reservedCpu.ToString();
                labels["stormancer.crashReportConfig"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(crashReportConfiguration)));


                if (expiresOn.HasValue)
                {
                    labels["stormancer.expiresOn"] = expiresOn.Value.ToString();
                }

                labels["stormancer.reservedPorts"] = portReservation.Port.ToString();
                labels["stormancer.agent.owner"] = AgentId;

                CreateContainerParameters parameters = new CreateContainerParameters()
                {
                    Image = image,
                    Name = name,
                    Labels = labels,

                    HostConfig = new HostConfig()
                    {
                        NetworkMode = "host",
                        DNS = new[] {
                            "8.8.8.8",
                            "8.8.4.4"
                        },//Use Google DNS. 
                        PortBindings = new Dictionary<string, IList<PortBinding>>
                        {
                            [portReservation.Port + "/udp"] = new List<PortBinding>
                        {
                            new PortBinding
                            {
                                HostIP = publicIp,
                                HostPort = portReservation.Port.ToString()
                            }
                        }
                        },

                        Memory = memoryLimit,
                        CPUPeriod = 100000,
                        CPUQuota = (long)(100000 * cpuLimit),
                        Ulimits = new List<Ulimit> {
                            new Ulimit { Name = "core", Hard = -1, Soft = -1 }
                        }

                    },


                    Tty = true,
                    ExposedPorts = new Dictionary<string, EmptyStruct> { { portReservation.Port + "/udp", new EmptyStruct() } },
                    Env = environmentVariables.Select(kvp => $"{kvp.Key}={kvp.Value}").ToList(),


                };

                _logger.Log(LogLevel.Information, "Creating docker container from image {image}.", image);

                var response = await _docker.Containers.CreateContainerAsync(parameters);

                serverContainer.DockerContainerId = response.ID;
                serverContainer.AssociateResource(portReservation);

                _logger.Log(LogLevel.Information, "Starting docker container {id} from image {image}.", response.ID, image);

                

                var startResponse = await _docker.Containers.StartContainerAsync(response.ID, new Docker.DotNet.Models.ContainerStartParameters { });

                if (startResponse == false)
                {
                    throw new InvalidOperationException($"Docker container '{name}' failed to start.");
                }
                return new StartContainerResult { Success = true, Container = serverContainer };

            }

            catch (Exception ex)
            {
                lock (_lock)
                {
                    _trackedContainers.Remove(name);
                }
                _logger.Log(LogLevel.Error, ex, "An error occurred while trying to start container '{name}' from image '{image}'", name, image);
                return new StartContainerResult { Success = false, Error = ex.ToString() };
            }

        }

        public async Task<bool> StopContainer(int agentId, string id, uint waitBeforeKillSeconds)
        {
            lock (_lock)
            {
                if (!_trackedContainers.Values.Any(c => c.DockerContainerId == id || c.Name == id))
                {
                    return false;
                }

            }
            _logger.Log(LogLevel.Information, "Stopping docker container {containerId}.", id);
            var result = await _docker.Containers.StopContainerAsync(id, new Docker.DotNet.Models.ContainerStopParameters { WaitBeforeKillSeconds = waitBeforeKillSeconds });

            lock (_lock)
            {
                _trackedContainers.Remove(id);
            }
            return result;
        }

        public async IAsyncEnumerable<ServerContainer> ListContainers(int agentId)
        {
            var response = await _docker.Containers.ListContainersAsync(new Docker.DotNet.Models.ContainersListParameters { All = true });


            foreach (var container in response)
            {
                var name = container.Names?.FirstOrDefault()?.Trim('/');
                if (name != null && _trackedContainers.TryGetValue(name, out var server) && agentId == server.AgentId)
                {
                    yield return server;
                }

            }
        }

        private class ResponseSource<T> : IProgress<T>
        {
            private Subject<T> _completed = new Subject<T>();
            private readonly Func<IProgress<T>, CancellationToken, Task> _func;

            public ResponseSource(Func<IProgress<T>, CancellationToken, Task> func)
            {

                _func = func;
            }

            public void Report(T value)
            {
                _completed.OnNext(value);
            }

            public Task Run(CancellationToken cancellationToken)
            {
                return RunRequest(_func, cancellationToken);
            }
            private async Task RunRequest(Func<IProgress<T>, CancellationToken, Task> func, CancellationToken cancellationToken)
            {
                try
                {
                    await func(this, cancellationToken);
                    _completed.OnCompleted();
                }
                catch (Exception ex)
                {
                    _completed.OnError(ex);
                }
            }
            public IAsyncEnumerable<T> GetResponses(CancellationToken cancellationToken)
            {

                return GetObservable(cancellationToken).ToAsyncEnumerable();
            }

            public IObservable<T> GetObservable(CancellationToken cancellationToken)
            {
                return Observable.Create<T>(o =>
                {
                    _completed.Subscribe(o);
                    Run(cancellationToken);
                    return () => { };
                });
            }


        }
        public async IAsyncEnumerable<ContainerStatsResponse> GetContainerStatsAsync(int agentId, string name, bool stream, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var containerId = GetContainerIdByName(agentId, name);
            if (containerId == null)
            {
                yield break;
            }

            var source = new ResponseSource<ContainerStatsResponse>((progress, ct) => _docker.Containers.GetContainerStatsAsync(containerId, new ContainerStatsParameters { Stream = stream, OneShot = false }, progress, ct));
            await foreach (var response in source.GetResponses(cancellationToken))
            {

                yield return response;
            }
        }

        private string? GetContainerIdByName(int agentId, string name)
        {
            lock (_lock)
            {
                if (_trackedContainers.TryGetValue(name, out var serverContainer) && serverContainer.AgentId == agentId)
                {
                    return serverContainer.DockerContainerId;
                }
                else
                {
                    return null;
                }
            }

        }

        private async Task<string?> GetContainerIdByNameFromDocker(int agentId, string name)
        {
            var containers = await _docker.Containers.ListContainersAsync(new ContainersListParameters { All = true, });
            foreach (var container in containers)
            {
                if (container.Names?.Any(n => n.EndsWith(name)) ?? false)
                {
                    return container.ID;
                }
            }
            return null;
        }

        internal async IAsyncEnumerable<IEnumerable<string>> GetContainerLogsAsync(int agentId, string name, DateTime? since, DateTime? until, uint size, bool follow, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var containerId = await GetContainerIdByNameFromDocker(agentId, name);
            if (containerId == null)
            {
                yield break;
            }

            var source = new ResponseSource<string>((progress, ct) =>
            {
                var args = new ContainerLogsParameters { Follow = false, ShowStderr = true, ShowStdout = true, Timestamps = true };
                if (size > 0)
                {
                    args.Tail = size.ToString();
                }
                if (since != null)
                {
                    args.Since = since.ToString();

                }
                if (until != null)
                {
                    args.Until = until.ToString();
                }

                return _docker.Containers.GetContainerLogsAsync(containerId, args, progress, cancellationToken);
            });



            await foreach (var lines in source.GetObservable(cancellationToken).Buffer(TimeSpan.FromSeconds(1), 100).ToAsyncEnumerable())
            {
                yield return lines;
            }

        }

        private bool _shouldMonitorDocker = true;
        private DateTime _monitorSince = DateTime.UtcNow;
        private async Task StartMonitorDocker()
        {
            while (_docker != null)
            {
                await Task.Delay(1000);

                if (!_shouldMonitorDocker)
                {
                    return;
                }
                try
                {
                    await _docker.System.MonitorEventsAsync(new ContainerEventsParameters { Since = ((int)(_monitorSince - DateTime.UnixEpoch).TotalSeconds).ToString() }, this);
                }
                catch (TimeoutException)
                {
                    await Task.Delay(1000);
                }
                catch (Exception ex)
                {
                    _logger.Log(LogLevel.Warning, "an error occured while querying docker for events : {ex}", ex);
                    await Task.Delay(1000);

                }
            }
        }

        void IProgress<Message>.Report(Message value)
        {
            // Docker API versions use either the legacy top-level id/status fields or
            // the event fields actor.id and action.
            var containerId = value.Actor?.ID;
            var status = value.Action;

            _logger.Log(LogLevel.Information, "Received message for Docker container {id}. Status: {status}.", containerId, status);

            _monitorSince = DateTime.UtcNow;
            if (status == "die" || status == "stop")
            {
                ServerContainer? server;
                lock (_lock)
                {
                    server = _trackedContainers.FirstOrDefault(kvp => kvp.Value.DockerContainerId == containerId).Value;
                    if (server != null)
                    {
                        _trackedContainers.Remove(server.Name);
                    }

                }
                if (server != null)
                {
                    using (server)
                    {

                        _logger.Log(LogLevel.Information, "Docker container {id} stopped: {status}.", containerId, status);


                        _ = CreateCrashReportIfNecessary(server, CancellationToken.None);
                        this.OnContainerStateChanged?.Invoke(new ServerContainerStateChange { Container = server, Status = ContainerEventType.Stop });
                        _messager.PostServerStoppedMessage(server);

                    }
                }
            }
            else if (status == "start")
            {
                var server = _trackedContainers.Values.FirstOrDefault(container => container.DockerContainerId == containerId);
                if (server != null)
                {
                    this.OnContainerStateChanged?.Invoke(new ServerContainerStateChange { Container = server, Status = ContainerEventType.Start });
                }
            }
        }

        private async Task CreateCrashReportIfNecessary(ServerContainer server, CancellationToken cancellationToken)
        {
            if (server.DockerContainerId == null || !server.CrashReportConfiguration.Enabled)
            {
                return;
            }
            var statusCode = await GetStatusCode(server.DockerContainerId);

            if (statusCode != 0)
            {
                Directory.CreateDirectory("reports");
                using var archive = new ZipArchive(File.Create($"reports/{server.Name}.zip"));

                var metadataJson = JsonConvert.SerializeObject(new
                {
                    image = server.Image,
                    name = server.Name,
                    containerId = server.DockerContainerId,

                });
                {
                    var entry = archive.CreateEntry("metadata.json", CompressionLevel.SmallestSize);
                    using var writer = new StreamWriter(entry.Open());
                    writer.Write(metadataJson);
                }
                if (server.CrashReportConfiguration.IncludeOutput)
                {

                    var entry = archive.CreateEntry("logs.txt", CompressionLevel.SmallestSize);
                    using var writer = new StreamWriter(entry.Open());

                    await foreach (var block in GetContainerLogsAsync(server.AgentId, server.Name, null, null, 0, false, cancellationToken))
                    {
                        foreach (var log in block)
                        {
                            writer.WriteLine(log);
                        }
                    }
                }

                foreach (var file in server.CrashReportConfiguration.AdditionalContainerFiles)
                {
                    if (file.StartsWith('/'))
                    {
                        var containerFile = await GetContainerFile(server.DockerContainerId, file, cancellationToken);
                        if (containerFile != null && containerFile.Stream != null)
                        {
                            var entry = archive.CreateEntry($"container-{file}.tar", CompressionLevel.SmallestSize);

                            await containerFile.Stream.CopyToAsync(entry.Open(), cancellationToken);
                        }
                    }
                }

                if (server.CrashReportConfiguration.IncludeDump && Options.CorePath != null)
                {
                    var containerFile = await GetContainerFile(server.DockerContainerId, Options.CorePath, cancellationToken);
                    if (containerFile != null && containerFile.Stream != null)
                    {
                        var entry = archive.CreateEntry($"core_dump.tar", CompressionLevel.SmallestSize);

                        await containerFile.Stream.CopyToAsync(entry.Open(), cancellationToken);
                    }
                }
            }
        }
        async Task<long?> GetStatusCode(string containerId)
        {

            var inspectResult = await _docker.Containers.InspectContainerAsync(containerId);
            return inspectResult.State?.ExitCode;

        }

        public Task<ContainerArchiveResponse> GetContainerFile(string containerId, string path, CancellationToken cancellationToken)
        {
            return _docker.Containers.GetArchiveFromContainerAsync(containerId, new ContainerPathStatParameters { Path = path }, false, cancellationToken);

        }
        internal async Task<AgentStatus> GetStatus()
        {
            try
            {
                var version = await _docker.System.GetVersionAsync();
                return new AgentStatus
                {
                    Claims = Options.Attributes,

                    AgentVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? string.Empty,
                    DockerVersion = version.Version,
                    ReservedCpu = this.UsedCpu,
                    TotalCpu = TotalCpu,
                    ReservedMemory = UsedMemory,
                    TotalMemory = TotalMemory
                };
            }
            catch (Exception ex)
            {
                return new AgentStatus
                {
                    Claims = Options.Attributes,

                    AgentVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? string.Empty,
                    DockerVersion = string.Empty,
                    Error = ex.ToString(),
                    ReservedCpu = this.UsedCpu,
                    TotalCpu = TotalCpu,
                    ReservedMemory = UsedMemory,
                    TotalMemory = TotalMemory
                };
            }
        }

        internal bool KeepAlive(int agentId, string containerId, DateTime newExpirationTime)
        {
            if (_trackedContainers.TryGetValue(containerId, out var container))
            {
                container.ExpiresOn = newExpirationTime;
                return true;
            }
            else
            {
                return false;
            }
        }


    }

    /// <summary>
    /// Status of an agent.
    /// </summary>
    public class AgentStatus
    {
        /// <summary>
        /// Gets or sets claims associated with the agent.
        /// </summary>
        public required Dictionary<string, string> Claims { get; set; }

        /// <summary>
        /// Gets or sets the version of docker run by the agent.
        /// </summary>
        public required string DockerVersion { get; set; }

        /// <summary>
        /// Version of the agent.
        /// </summary>
        public required string AgentVersion { get; set; }

        /// <summary>
        /// Optional error status of the agent.
        /// </summary>
        public string? Error { get; set; }

        /// <summary>
        /// Cpu reserved to the agent.
        /// </summary>
        public required float ReservedCpu { get; set; }

        /// <summary>
        /// Total cpu available to the agent.
        /// </summary>
        public required float TotalCpu { get; set; }

        /// <summary>
        /// Memory reserverd by the agent.
        /// </summary>
        public required long ReservedMemory { get; set; }


        /// <summary>
        /// Total memory available to the agent.
        /// </summary>
        public required long TotalMemory { get; set; }
    }

    /// <summary>
    /// Represents a container managed by the agent.
    /// </summary>
    public class ServerContainer : IDisposable
    {
        internal ServerContainer(int agentId, string name, string image, DateTime created, long memory, float cpuCount, Server.Plugins.GameSession.ServerProviders.CrashReportConfiguration crashReportConfiguration, DateTime? expiresOn)
        {
            AgentId = agentId;
            Name = name;
            Image = image;
            Created = created;
            Memory = memory;
            CpuQuota = cpuCount;
            CrashReportConfiguration = crashReportConfiguration;
            ExpiresOn = expiresOn;
        }

        /// <summary>
        /// id of the agent.
        /// </summary>
        public int AgentId { get; }

        /// <summary>
        /// Id of the container, if available.
        /// </summary>
        public string? DockerContainerId { get; set; }

        /// <summary>
        /// Name of the container
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Image used.
        /// </summary>
        public string Image { get; }

        /// <summary>
        /// Creation date of the container.
        /// </summary>
        public DateTime Created { get; }

        /// <summary>
        /// Memory quota allocated to the container.
        /// </summary>
        public long Memory { get; }

        /// <summary>
        /// Cpu quota allocated to the container.
        /// </summary>
        public float CpuQuota { get; }

        /// <summary>
        /// Crash report configuration of the container.
        /// </summary>
        public Server.Plugins.GameSession.ServerProviders.CrashReportConfiguration CrashReportConfiguration { get; }

        /// <summary>
        /// Gets or sets the time the container expires on.
        /// </summary>
        public DateTime? ExpiresOn { get; set; }

        /// <summary>
        /// Associates a resource with the container.
        /// </summary>
        /// <param name="resource"></param>
        public void AssociateResource(IDisposable resource)
        {
            _resources.Add(resource);
        }

        private List<IDisposable> _resources = new List<IDisposable>();

        /// <inheritdoc/>
        public void Dispose()
        {
            foreach (var resource in _resources)
            {
                resource.Dispose();
            }
        }
    }

    /// <summary>
    /// Container state changed event.
    /// </summary>
    public class ServerContainerStateChange
    {
        /// <summary>
        /// Container.
        /// </summary>
        public required ServerContainer Container { get; init; }

        /// <summary>
        /// Event type.
        /// </summary>
        public ContainerEventType Status { get; init; }
    }

    /// <summary>
    /// Results of a get logs request.
    /// </summary>
    public class GetLogsResult
    {
        /// <summary>
        /// Content of the std out logs.
        /// </summary>
        public required string StdOut { get; init; }

        /// <summary>
        /// Content of the standard error logs.
        /// </summary>
        public required string StdErr { get; init; }
    }
}
