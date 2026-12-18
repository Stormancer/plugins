using MessagePack;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;



#if MSGPACK_CLI
using MsgPack.Serialization;

using Key = MsgPack.Serialization.MessagePackMemberAttribute;
#endif

namespace Stormancer.Server.Plugins.GameSession.ServerProviders
{
    /// <summary>
    /// Crash report configuration of a container.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class CrashReportConfiguration
    {
       
        /// <summary>
        /// Gets or sets a bool indicating if crash reporting is enabled.
        /// </summary>
        [Key(0)]
        public bool Enabled { get; set; } = false;


        /// <summary>
        /// List of additional files in the container that should be bundled in the crash dump archive
        /// </summary>
        [Key(1)]
        public IEnumerable<string> AdditionalContainerFiles { get; set; } = Enumerable.Empty<string>();

        /// <summary>
        /// Includes
        /// </summary>
        [Key(2)]
        public bool IncludeOutput { get; set; } = true;

        /// <summary>
        /// Gets a boolean indicating if the crash report should include a crash dump.
        /// </summary>
        [Key(3)]
        public bool IncludeDump { get; set; } = true;
    }

    /// <summary>
    /// Parameters of a Get running containers request.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class GetRunningContainersParameters
    {

    }

    /// <summary>
    /// Response of a Get running container request.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class GetRunningContainersResponse
    {
        /// <summary>
        /// Gets the list of container on the agent.
        /// </summary>
        [Key(0)]
        public IEnumerable<ContainerDescription> Containers { get; set; } = Enumerable.Empty<ContainerDescription>();

        /// <summary>
        /// Total cpu available to the agent.
        /// </summary>
        [Key(1)]
        public float TotalCpuQuotaAvailable { get; set; }

        /// <summary>
        /// Cpu currently reserved by the agent.
        /// </summary>
        [Key(2)]
        public float CurrentCpuQuotaUsed { get; set; }

        /// <summary>
        /// Total memory used by the quota.
        /// </summary>
        [Key(3)]
        public int TotalMemoryQuotaAvailable { get; set; }

        /// <summary>
        /// Memory currently reserved by the agent.
        /// </summary>
        [Key(4)]
        public int CurrentMemoryQuotaUsed { get; set; }
    }

    /// <summary>
    /// Description of a container.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class ContainerDescription
    {
        /// <summary>
        /// Id of the container if it's running.
        /// </summary>
        /// <remarks>
        /// The container id is null while the container is being created.
        /// </remarks>
        [Key(0)]
        public string? ContainerId { get; init; }

        /// <summary>
        /// Image of the container.
        /// </summary>
        [Key(1)]
        public required string Image { get; init; }

        /// <summary>
        /// Time the container was created on.
        /// </summary>
        [Key(2)]
        public required DateTime CreatedOn { get; init; }

        /// <summary>
        /// Id of the agent hosting this container.
        /// </summary>
        [Key(3)]
        public required string AgentId { get; init; }

        /// <summary>
        /// Cpu quota allocated to the container.
        /// </summary>
        [Key(4)]
        public float CpuQuota { get; init; }

        /// <summary>
        /// Memory quota allocated to the container.
        /// </summary>
        [Key(5)]
        public long MemoryQuota { get; init; }

        /// <summary>
        /// Name of the container
        /// </summary>
        [Key(6)]
        public required string Name { get; init; }

      
    }

    /// <summary>
    /// Parameters for a container start request.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class ContainerStartParameters
    {
        
        /// <summary>
        /// Gets or sets the image to use for the container.
        /// </summary>
        [Key(0)]
        public string Image { get; set; } = default!;


        /// <summary>
        /// Gets or sets the name of the container.
        /// </summary>
        [Key(1)]
        public string name { get; set; } = default!;


        /// <summary>
        /// Gets the CPU reserved for the container on the agent.
        /// </summary>
        [Key(2)]
        public float reservedCpu { get; set; }

        /// <summary>
        /// Gets the Memory reserved for the container on the agent.
        /// </summary>
        [Key(3)]
        public long reservedMemory { get; set; }

        /// <summary>
        /// Gets or sets environment variables that must be set for the container.
        /// </summary>
        [Key(4)]
        public Dictionary<string, string> EnvironmentVariables { get; internal set; } = default!;

        /// <summary>
        /// Deployment id of the app controlling the agent.
        /// </summary>
        [Key(5)]
        public string? AppDeploymentId { get; set; }

        /// <summary>
        /// Gets or sets an hard cpu limit the container cannot exceed.
        /// </summary>
        [Key(6)]
        public float cpuLimit { get; set; }

        /// <summary>
        /// Gets or sets an hard memory limit the container cannot exceed.
        /// </summary>
        [Key(7)]
        public long memoryLimit { get; set; }

        /// <summary>
        /// Gets or sets the configuration of the crash reporting system for this container.
        /// </summary>
        [Key(8)]
        public CrashReportConfiguration? CrashReportConfiguration { get; set; }

        /// <summary>
        /// Gets or sets the time in seconds the server must be kept alive.
        /// </summary>
        [Key(9)]
        public int KeepAliveSeconds { get;  set; }

        /// <summary>
        /// Optional credentials.
        /// </summary>
        [Key(10)]
        public DockerCredentials? Credentials { get; set; }
    }

    /// <summary>
    /// Response of a container start request.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class ContainerStartResponse
    {
        /// <summary>
        /// Gets or sets a value indicating if the request was successful.
        /// </summary>
        [Key(0)]
        [MemberNotNullWhen(true,"Container")]
        [MemberNotNullWhen(false, "Error")]
        public bool Success { get; set; }

        /// <summary>
        /// Total cpu available to the agent.
        /// </summary>
        [Key(1)]
        public float TotalCpuQuotaAvailable { get; set; }

        /// <summary>
        /// Cpu the agent is reserving.
        /// </summary>
        [Key(2)]
        public float CurrentCpuQuotaUsed { get; set; }

        /// <summary>
        /// Total memory available to the agent.
        /// </summary>
        [Key(3)]
        public long TotalMemoryQuotaAvailable { get; set; }

        /// <summary>
        /// Memory the agent is currently reserving.
        /// </summary>
        [Key(4)]
        public long CurrentMemoryQuotaUsed { get; set; }

        /// <summary>
        /// Container
        /// </summary>
        [Key(5)]
        public ContainerDescription? Container { get; set; }

        /// <summary>
        /// Error details if success is false.
        /// </summary>
        [Key(6)]
        public string? Error { get; set; }
    }

    /// <summary>
    /// Arguments to stop a container.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class ContainerStopParameters
    {
        /// <summary>
        /// Id of the container
        /// </summary>
        [Key(0)]
        public required string ContainerId { get; init; }

        /// <summary>
        /// Time to wait for container shutdown before killing it in seconds.
        /// </summary>
        [Key(1)]
        public uint WaitBeforeKillSeconds { get; init; }
    }

    /// <summary>
    /// Response of a container stop request.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class ContainerStopResponse
    {
        /// <summary>
        /// Total cpu available to the agent.
        /// </summary>
        [Key(1)]
        public float TotalCpuQuotaAvailable { get; set; }

        /// <summary>
        /// Cpu currently reserved by the agent.
        /// </summary>
        [Key(2)]
        public float CurrentCpuQuotaUsed { get; set; }

        /// <summary>
        /// Total memory available to the agent.
        /// </summary>
        [Key(3)]
        public long TotalMemoryQuotaAvailable { get; set; }

        /// <summary>
        /// Memory currently reserved by the agent.
        /// </summary>
        [Key(4)]
        public long CurrentMemoryQuotaUsed { get; set; }
    }


    /// <summary>
    /// Arguments of a request log request operation.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class GetContainerLogsParameters
    {
        /// <summary>
        /// Id of the container to request logs for.
        /// </summary>
        [Key(0)]
        public required string ContainerId { get; init; }

        /// <summary>
        /// Optional start date.
        /// </summary>
        [Key(1)]
        public DateTime? Since { get;  set; }

        /// <summary>
        /// Optional end date.
        /// </summary>
        [Key(2)]
        public DateTime? Until { get;  set; }

        /// <summary>
        /// Max of log lines to return.
        /// </summary>
        /// <remarks>
        /// 0 to receive an unlimited number of lines.
        /// </remarks>
        [Key(3)]
        public uint Size { get;  set; }

        /// <summary>
        /// If true, the agent will stream logs in real time to the requester.
        /// </summary>
        [Key(4)]
        public bool Follow { get;  set; }
    }

    /// <summary>
    /// Argument to a KeepAlive RPC.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class KeepAliveContainerParameters
    {
        /// <summary>
        /// Gets or sets the id of the target container.
        /// </summary>
        [Key(0)]
        public string ContainerId { get; set; } = default!;

        /// <summary>
        /// Gets or sets the time to keep the container alive, in seconds.
        /// </summary>
        [Key(1)]
        public int KeepAliveSeconds { get; set; } = 30 * 60;
    }

    /// <summary>
    /// Response of a KeepAlive RPC.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class KeepAliveContainerResponse
    {
        /// <summary>
        /// Gets a boolean indicating if the operation was successful.
        /// </summary>
        [Key(0)]
        public bool Success { get; set; }
    }


    /// <summary>
    /// Container status update type.
    /// </summary>
#if MSGPACK_CLI
    [MessagePackEnum(SerializationMethod = EnumSerializationMethod.ByUnderlyingValue)]
#endif
    public enum ContainerStatusUpdateType
    {
        /// <summary>
        /// Container started.
        /// </summary>
        Start,

        /// <summary>
        /// Container stopped.
        /// </summary>
        Stop,
        
    }

    /// <summary>
    /// A container status update.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class ContainerStatusUpdate
    {
        /// <summary>
        /// Gets or sets the CPU amount reserved on the agent.
        /// </summary>
        [Key(0)]
        public float ReservedCpu { get; set; }

        /// <summary>
        /// Gets or sets the total CPU amount available on the agent.
        /// </summary>
        [Key(1)]
        public float TotalCpu { get; set; }

        /// <summary>
        /// Gets or sets the memory reserved on the agent.
        /// </summary>
        [Key(2)]
        public long ReservedMemory { get; set; }

        /// <summary>
        /// Gets or sets the total memory available for containers on the agent.
        /// </summary>
        [Key(3)]
        public long TotalMemory { get; set; }

        /// <summary>
        /// Gets or sets info about the container which state was updated.
        /// </summary>
        [Key(4)]
        public ContainerDescription Container { get; set; } = default!;

        /// <summary>
        /// Gets or sets the update type.
        /// </summary>
        [Key(5)]
        public ContainerStatusUpdateType EventType { get; set; }
    }


    /// <summary>
    /// Arguments of a container stats request operation.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class GetContainerStatsParameters
    {
        /// <summary>
        /// Id of the client to get stats from.
        /// </summary>
        [Key(0)]
        public required string ContainerId { get; init; }

        /// <summary>
        /// If true, stream the stats to the client.
        /// </summary>
        [Key(1)]
        public bool Stream { get;  set; }

    }

    /// <summary>
    /// Response message of a get container stats request.
    /// </summary>
    /// <remarks>
    /// If <see cref="GetContainerStatsParameters.Stream"/> is true, the agent will stream <see cref="GetContainerStatsResponse"/> objects.
    /// </remarks>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class GetContainerStatsResponse
    {

    }


    /// <summary>
    /// Status of an agent.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class AgentStatusDto
    {
        /// <summary>
        /// Claims
        /// </summary>
        [Key(0)]
        public required Dictionary<string, string> Claims { get; set; }

        /// <summary>
        /// Version of docker run by the agent.
        /// </summary>
        [Key(1)]
        public required string DockerVersion { get; set; }

        /// <summary>
        /// Version of the agent software.
        /// </summary>
        [Key(2)]
        public required string AgentVersion { get; set; }

        /// <summary>
        /// Details if the agent is in error state.
        /// </summary>
        [Key(3)]
        public string? Error { get; set; }

        /// <summary>
        /// Cpu reserved by the agent.
        /// </summary>
        [Key(4)]
        public float ReservedCpu { get; set; }

        /// <summary>
        /// Total Cpu available to the agent.
        /// </summary>
        [Key(5)]
        public float TotalCpu { get; set; }

        /// <summary>
        /// Memory reserved by the agent.
        /// </summary>
        [Key(6)]
        public long ReservedMemory { get; set; }

        /// <summary>
        /// Total memory available to the agent.
        /// </summary>
        [Key(7)]
        public long TotalMemory { get; set; }


    }


    /// <summary>
    /// Docker credentials
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class DockerCredentials
    {
        /// <summary>
        /// Gets or sets the docker repository login
        /// </summary>
        [Key(0)]
        public required string Login { get; set; }

        /// <summary>
        /// Gets or sets the docker repository password
        /// </summary>
        [Key(1)]
        public required string Password { get; set; }
    }

    /// <summary>
    /// Arguments to update the list of images
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class UpdatePreloadedImageListArguments
    {
        /// <summary>
        /// List of images to preload.
        /// </summary>
        [Key(0)]
        public IEnumerable<string> Images { get; set; } = Enumerable.Empty<string>();

        /// <summary>
        /// Credentials used to pull images.
        /// </summary>
        [Key(1)]
        public Dictionary<string, DockerCredentials> Credentials { get; set; } = new Dictionary<string, DockerCredentials>();
    }

    /// <summary>
    /// Contains arguments to pull an image in the agent.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class DownloadImageArguments
    {
        /// <summary>
        /// Image id to download.
        /// </summary>
        [Key(0)]
        public required string Image { get; set; }


        /// <summary>
        /// Optional docker credentials
        /// </summary>
        [Key(1)]
        public DockerCredentials? Credentials { get; set; }
    }


    /// <summary>
    /// Response to a download image operation.
    /// </summary>
#if !MSGPACK_CLI
    [MessagePackObject]
#endif
    public class VoidResponse
    {
        /// <summary>
        /// Was the operation successful.
        /// </summary>
        [Key(0)]
        public bool Success { get; set; }

        /// <summary>
        /// Error message.
        /// </summary>
        [Key(1)]
        public string? Error { get; set; }
    }


    /// <summary>
    /// An application the agent should connect to.
    /// </summary>
    public class ApplicationConfigurationOptions : IEquatable<ApplicationConfigurationOptions>
    {
        /// <inheritdoc/>
        public override string ToString()
        {
            return $"{StormancerEndpoint}/{StormancerAccount}/{StormancerApplication}";
        }

        /// <inheritdoc/>
        public bool Equals(ApplicationConfigurationOptions? other)
        {
            if (other == null) return false;
            if (StormancerEndpoint != other.StormancerEndpoint) return false;
            if (StormancerAccount != other.StormancerAccount) return false;
            if (StormancerApplication != other.StormancerApplication) return false;
            return true;
        }

        /// <summary>
        /// Gets or sets the endpoint to connect to.
        /// </summary>
        [System.ComponentModel.DataAnnotations.Required]
        public required string StormancerEndpoint { get; init; }

        /// <summary>
        /// Gets or sets the account of the app to connect to.
        /// </summary>
        [System.ComponentModel.DataAnnotations.Required]
        public required string StormancerAccount { get; init; }

        /// <summary>
        /// Gets or sets the name of the app to connect to.
        /// </summary>
        [System.ComponentModel.DataAnnotations.Required]
        public required string StormancerApplication { get; init; }


        ///<inheritdoc/>
        public override bool Equals(object? obj)
        {
            return Equals(obj as ApplicationConfigurationOptions);
        }
        ///<inheritdoc/>
        public override int GetHashCode()
        {
            return HashCode.Combine(StormancerEndpoint, StormancerAccount, StormancerApplication);
        }

        /// <inheritdoc/>
        public static bool operator ==(ApplicationConfigurationOptions? left, ApplicationConfigurationOptions? right)
        {
            return EqualityComparer<ApplicationConfigurationOptions>.Default.Equals(left, right);
        }

        ///<inheritdoc/>
        public static bool operator !=(ApplicationConfigurationOptions? left, ApplicationConfigurationOptions? right)
        {
            return !(left == right);
        }
    }
}
