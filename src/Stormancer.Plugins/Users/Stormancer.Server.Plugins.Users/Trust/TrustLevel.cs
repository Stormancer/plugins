using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Stormancer.Server.Plugins.Users.Trust
{
    /// <summary>
    /// Peer trust level.
    /// </summary>
    public enum TrustLevel
    {
        /// <summary>
        /// Peer is not authenticated or authenticated using a low trust system.
        /// </summary>
        None = 0,

       

        /// <summary>
        /// Peer is authenticated by a platform.
        /// </summary>
        PlatformAuthenticated = 1,

        /// <summary>
        /// Peer is running in a protected environment: for instance consoles or with anticheat protection.
        /// </summary>
        Protected = 2,

        /// <summary>
        /// The peer is running authenticated with a developer account.
        /// </summary>
        Dev = 3,

        /// <summary>
        /// Peer can be fully trusted, for instance studio managed game servers.
        /// </summary>
        FullTrust = 4,

      
    }
}
