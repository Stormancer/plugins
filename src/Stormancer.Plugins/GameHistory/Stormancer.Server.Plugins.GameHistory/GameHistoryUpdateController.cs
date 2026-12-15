using Stormancer.Server.Plugins.API;
using Stormancer.Server.Plugins.GameSession;
using Stormancer.Server.Plugins.Users;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Stormancer.Server.Plugins.GameHistory
{
    /// <summary>
    /// Provides client APIs to update game history info for the current game.
    /// </summary>
    public class GameHistoryUpdateController : ControllerBase
    {
        private readonly GameHistoryService _gameHistory;
        private readonly IUserSessions _userSessions;
        private readonly IGameSessionService _gamesessionService;

        /// <summary>
        /// Creates a new <see cref="GameHistoryUpdateController"/>.
        /// </summary>
        /// <param name="gameHistory"></param>
        /// <param name="userSessions"></param>
        /// <param name="gamesessionService"></param>
        public GameHistoryUpdateController(GameHistoryService gameHistory, IUserSessions userSessions, IGameSessionService gamesessionService)
        {
            _gameHistory = gameHistory;
            _userSessions = userSessions;
            _gamesessionService = gamesessionService;
        }

        /// <summary>
        /// Updates the player data in the history record.
        /// </summary>
        /// <param name="peer"></param>
        /// <param name="playerData"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        [Api(ApiAccess.Public, ApiType.Rpc)]
        public async Task UpdatePlayerData(IScenePeerClient peer, JsonObject playerData, CancellationToken cancellationToken)
        {
            var session = await _userSessions.GetSession(peer, cancellationToken);
            if(session == null)
            {
                throw new ClientException("notAuthenticated");
            }
            await _gameHistory.UpdateParticipants([new GameParticipant { CustomData = JsonSerializer.SerializeToDocument(playerData), Session = session }]);
        }


        /// <summary>
        /// Gets data associated with the current player in the game session history record.
        /// </summary>
        /// <param name="peer"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        /// <exception cref="ClientException"></exception>
        [Api(ApiAccess.Public, ApiType.Rpc)]
        public async Task<JsonObject> GetPlayerData(IScenePeerClient peer, CancellationToken cancellationToken)
        {
            var session = await _userSessions.GetSession(peer, cancellationToken);
            if (session == null || session.User == null)
            {
                throw new ClientException("notAuthenticated");
            }

            var record = await _gameHistory.GetCurrentGameHistoryRecord();
            if(record == null)
            {
                return new JsonObject();
            }
            var userId = Guid.Parse(session.User.Id);

            var participant = record.Participants.FirstOrDefault(p => p.UserRecordId == userId);

            if(participant == null)
            {
                return new JsonObject();
            }

            return (JsonObject?)JsonSerializer.SerializeToNode(participant.CustomData) ?? new JsonObject();
            
        }
    }
}
