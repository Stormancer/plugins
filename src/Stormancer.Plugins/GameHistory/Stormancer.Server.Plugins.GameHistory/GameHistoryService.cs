// MIT License
//
// Copyright (c) 2019 Stormancer
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using Nest;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Stormancer.Server.Plugins.Database;
using Stormancer.Server.Plugins.GameSession;
using Stormancer.Server.Plugins.Users;
using Stormancer.Server.Plugins.Users.Trust;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Stormancer.Server.Plugins.GameHistory
{
    /// <summary>
    /// A participant in a game.
    /// </summary>
    public class GameParticipant
    {
        /// <summary>
        /// The session of the participant.
        /// </summary>
        public required Session Session { get; init; }

        /// <summary>
        /// Custom json that should be associated with the participant in the history.
        /// </summary>
        public required JsonDocument CustomData { get; init; }
    }

    /// <summary>
    /// Provides services to interact with the game history.
    /// </summary>
    public class GameHistoryService
    {

        /// <summary>
        /// Creates a new <see cref="GameHistoryService"/>.
        /// </summary>
        /// <param name="gameSession"></param>
        /// <param name="trust"></param>
        /// <param name="storage"></param>
        public GameHistoryService(
            IGameSessionService gameSession,
            IUserTrustService trust,
            IGameHistoryStorage storage)
        {
            _gameSession = gameSession;
            _trust = trust;
            _storage = storage;
        }

        private readonly IGameSessionService _gameSession;
        private readonly IUserTrustService _trust;
        private readonly IGameHistoryStorage _storage;

        /// <summary>
        /// Gets the game history record associated with the current gamesession.
        /// </summary>
        /// <remarks>
        /// Must be called from the context of a game session scene.
        /// </remarks>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public Guid GetCurrentGameHistoryId()
        {
            if (Guid.TryParse(_gameSession.GameSessionId, out var guid))
            {
                return guid;
            }
            else
            {
                throw new InvalidOperationException("Failed to get game history entry id.");
            }
        }

        /// <summary>
        /// Creates a game history record for the current game session.
        /// </summary>
        /// <remarks>
        /// Must be called from the context of a game session scene.
        /// </remarks>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task<GameHistoryRecord> CreateGameHistoryRecord(JsonDocument customData, DateTime startTimeUtc)
        {
            var guid = GetCurrentGameHistoryId();

            var record = new GameHistoryRecord
            {
                Id = guid,
                CustomData = customData,
                Template = _gameSession.Scene.Template,
                Settings = System.Text.Json.JsonSerializer.SerializeToDocument(_gameSession.GetSettings().ToDictionary()),
                CreatedOn = startTimeUtc,
            };
            await _storage.AddHistoryRecordAsync(record);
            return record;

        }

        /// <summary>
        /// Updates the participants in the history record for the current game session.
        /// </summary>
        /// <remarks>
        /// Must be called from the context of a game session scene.
        /// </remarks>
        /// <param name="participants"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        public async Task UpdateParticipants(IEnumerable<GameParticipant> participants)
        {
            var gameId = GetCurrentGameHistoryId();

            var record = await GetGameHistory(gameId);
            if (record == null)
            {
                throw new InvalidOperationException($"Game history record '{gameId}' does not found.");
            }
            foreach (var participant in participants)
            {
                if (participant.Session.User != null)
                {
                    Guid? userId = Guid.TryParse(participant.Session.User.Id, out var guid) ? guid : null;
                    var current = record.Participants.FirstOrDefault(record => record.UserRecordId == userId);

                    if (current == null)
                    {
                        current = new UserGameHistoryRecord
                        {
                            GameHistoryRecordId = gameId,
                            UserRecordId = userId,
                            TrustLevel = await _trust.EvaluateTrustLevel(participant.Session, CancellationToken.None),
                            CustomData = participant.CustomData,
                            PlatformUserId = participant.Session.platformId.ToString()
                        };
                        record.Participants.Add(current);
                    }
                    else
                    {
                        current.CustomData = participant.CustomData;
                    }


                }
            }

            await _storage.UpdateGameHistoryRecordAsync(record);

        }

        /// <summary>
        /// Gets a game history record by its game session id.
        /// </summary>
        /// <param name="gameId"></param>
        /// <returns></returns>
        public Task<GameHistoryRecord?> GetGameHistory(Guid gameId)
        {
            return _storage.GetGameHistoryAsync(gameId);

        }

        /// <summary>
        /// Gets the game history record of the current game session.
        /// </summary>
        /// <returns></returns>
        public Task<GameHistoryRecord?> GetCurrentGameHistoryRecord()
        {
            var gameId = GetCurrentGameHistoryId();
            return _storage.GetGameHistoryAsync(gameId);

        }

        /// <summary>
        /// Updates the game history record.
        /// </summary>
        /// <param name="historyRecord"></param>
        /// <returns></returns>
        public Task UpdateGameHistoryRecordAsync(GameHistoryRecord historyRecord)
        {
            return _storage.UpdateGameHistoryRecordAsync(historyRecord);
        }
    }
}
