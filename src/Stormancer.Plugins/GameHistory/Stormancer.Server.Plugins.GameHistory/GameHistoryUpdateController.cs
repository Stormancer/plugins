using Newtonsoft.Json.Linq;
using Stormancer.Server.Plugins.API;
using Stormancer.Server.Plugins.GameSession;
using Stormancer.Server.Plugins.Users;
using System;
using System.Linq;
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
        public async Task UpdatePlayerData(IScenePeerClient peer, JObject playerData, CancellationToken cancellationToken)
        {
            var session = await _userSessions.GetSession(peer, cancellationToken);
            if(session == null)
            {
                throw new ClientException("notAuthenticated");
            }
            var playerDataString = playerData.ToString(Newtonsoft.Json.Formatting.None);

            await _gameHistory.UpdateParticipants([new GameParticipant { CustomData = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonDocument>(playerDataString)!, Session = session }]);
        }


        /// <summary>
        /// Gets data associated with the current player in the game session history record.
        /// </summary>
        /// <param name="peer"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        /// <exception cref="ClientException"></exception>
        [Api(ApiAccess.Public, ApiType.Rpc)]
        public async Task<JObject> GetPlayerData(IScenePeerClient peer, CancellationToken cancellationToken)
        {
            var session = await _userSessions.GetSession(peer, cancellationToken);
            if (session == null || session.User == null)
            {
                throw new ClientException("notAuthenticated");
            }

            var record = await _gameHistory.GetCurrentGameHistoryRecord();
            if(record == null)
            {
                return new JObject();
            }
            var userId = Guid.Parse(session.User.Id);

            var participant = record.Participants.FirstOrDefault(p => p.UserRecordId == userId);

            if(participant?.CustomData == null)
            {
                return new JObject();
            }

            var customDataString = System.Text.Json.JsonSerializer.Serialize(participant.CustomData);

            return JObject.Parse(customDataString);
            
        }
    }
}
