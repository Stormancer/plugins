using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Stormancer.GameServers.Agent
{
    internal class PortsManager
    {
        private readonly IOptionsMonitor<DockerAgentConfigurationOptions>  _options;

        public PortsManager(IOptionsMonitor<DockerAgentConfigurationOptions> configuration)
        {
            _options = configuration;
        }

        private HashSet<ushort> _acquiredPorts = new HashSet<ushort>();
        private object _syncRoot = new object();
        public PortReservation AcquirePort(ushort port = 0)
        {
            lock (_syncRoot)
            {
                if (port != 0)
                {
                    if (!_acquiredPorts.Contains(port))
                    {
                        _acquiredPorts.Add(port);
                        return new PortReservation(port, this);
                    }
                    else
                    {
                        throw new InvalidOperationException($"Port {port} unavailable.");
                    }
                }
                else
                {
                    for (port = (ushort)_options.CurrentValue.MinPort; port <= _options.CurrentValue.MaxPort; port++)
                    {
                        if (!_acquiredPorts.Contains(port))
                        {
                            _acquiredPorts.Add(port);
                            return new PortReservation(port, this);
                        }
                    }
                }
            }

            throw new InvalidOperationException("No port available.");
        }
        public void ReleasePort(ushort port)
        {
            lock (_syncRoot)
            {
                _acquiredPorts.Remove(port);
            }
        }
    }

    /// <summary>
    /// Represents a port reservation associated with a container.
    /// </summary>
    public class PortReservation : IDisposable
    {

        private readonly PortsManager _portsManager;

        internal PortReservation(ushort port, PortsManager portsManager)
        {
            Port = port;
            _portsManager = portsManager;

        }
        /// <summary>
        /// Reservered port.
        /// </summary>
        public ushort Port { get; }

        /// <summary>
        /// Cancels the port reservation.
        /// </summary>
        public void Dispose()
        {
            _portsManager.ReleasePort(Port);

        }
    }
}
