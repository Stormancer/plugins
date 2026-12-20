using Stormancer.Diagnostics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Stormancer.Server.Plugins.Users.Trust
{
    /// <summary>
    /// Enable systems to determine how much a peer can be trusted.
    /// </summary>
    public interface IUserTrustService
    {
        /// <summary>
        /// Gets the trust level of a peer.
        /// </summary>
        /// <param name="sessionId"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task<TrustLevel> EvaluateTrustLevel(SessionId sessionId, CancellationToken cancellationToken);

        /// <summary>
        /// Gets the trust level of a peer.
        /// </summary>
        /// <param name="session"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public Task<TrustLevel> EvaluateTrustLevel(Session session, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Context passed to <see cref="IUserTrustProvider.OnEvaluateTrustLevel(EvaluateTrustLevelContext)"/>.
    /// </summary>
    public record EvaluateTrustLevelContext
    {
        /// <summary>
        /// The session of the user to test.
        /// </summary>
        public required Session Session { get; init; }

        /// <summary>
        /// The current estimated trust level.
        /// </summary>
        public TrustLevel TrustLevel { get; set; }

    }
    /// <summary>
    /// Class implementing this interface can add trust information to an user session.
    /// </summary>
    public interface IUserTrustProvider
    {
        /// <summary>
        /// Called when the system must evaluate the trust level of a session, in the current context.
        /// </summary>
        /// <remarks>
        /// Trust level might change during the lifetime of a session, and might depend on the scene it's evaluated. For instance, Anticheat tools might only provide protection in the context of a specific scene.
        /// </remarks>
        /// <param name="context"></param>
        /// <returns></returns>
        public Task OnEvaluateTrustLevel(EvaluateTrustLevelContext context);
    }

    internal class UserTrustService : IUserTrustService
    {
        private readonly IUserSessions _sessions;
        private readonly Lazy<IEnumerable<IUserTrustProvider>> _providers;
        private readonly ILogger _logger;

        public UserTrustService(IUserSessions sessions, Lazy<IEnumerable<IUserTrustProvider>> providers, ILogger logger)
        {
            _sessions = sessions;
            _providers = providers;
            _logger = logger;
        }

        public async Task<TrustLevel> EvaluateTrustLevel(SessionId sessionId, CancellationToken cancellationToken)
        {
            var session = await _sessions.GetSessionById(sessionId, cancellationToken);

            return await EvaluateTrustLevel(session, cancellationToken);
        }

        public async Task<TrustLevel> EvaluateTrustLevel(Session session, CancellationToken cancellationToken)
        {
            var context = new EvaluateTrustLevelContext { Session = session, TrustLevel = TrustLevel.None };

            await _providers.Value.RunEventHandler(h => h.OnEvaluateTrustLevel(context), ex => _logger.Log(LogLevel.Error, "trust", $"An error occurred while evaluating evaluating the trust level of user '{session.SessionId}'", new { session.SessionId, ex }));

            return context.TrustLevel;
        }
    }
}
