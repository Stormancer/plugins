using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Stormancer.Server.Plugins.Users.Trust
{
    /// <summary>
    /// Enable systems to determine how much a peer can be trusted.
    /// </summary>
    public interface ITrustService
    {
        /// <summary>
        /// Gets the trust level of a peer.
        /// </summary>
        /// <param name="sessionId"></param>
        /// <returns></returns>
        public Task<TrustLevel> GetTrustLevel(SessionId sessionId);

        /// <summary>
        /// Gets the trust level of a peer.
        /// </summary>
        /// <param name="session"></param>
        /// <returns></returns>
        public Task<TrustLevel> GetTrustLevel(Session session);
    }
}
