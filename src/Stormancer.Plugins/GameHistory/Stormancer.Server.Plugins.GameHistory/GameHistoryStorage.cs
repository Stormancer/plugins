using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;
using Stormancer.Server.Plugins.Database.EntityFrameworkCore;
using Stormancer.Server.Plugins.Users;
using Stormancer.Server.Plugins.Users.Trust;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Stormancer.Server.Plugins.GameHistory
{
    /// <summary>
    /// Join entity between <see cref="GameHistoryRecord"/> and <see cref="UserRecord"/>.
    /// </summary>
    [PrimaryKey(nameof(Id))]
    [Index(nameof(UserRecordId),nameof(GameHistoryRecordId))]
    public class UserGameHistoryRecord
    {
        /// <summary>
        /// Id of the document.
        /// </summary>
        public  Guid Id { get; set; }
        /// <summary>
        /// Gets or sets the id of the user associated with the relation.
        /// </summary>
        public required Guid? UserRecordId { get; set; }

        /// <summary>
        /// User record.
        /// </summary>
        [ForeignKey(nameof(UserRecordId))]
        public UserRecord? User { get; set; }

        /// <summary>
        /// Gets or sets the id of the game associated with the relation.
        /// </summary>
        public required Guid GameHistoryRecordId { get; set; }

        /// <summary>
        /// Gets or sets custom data associated with the game.
        /// </summary>
        [Column(TypeName = "jsonb")]
        public required JsonDocument CustomData { get; set; }

        /// <summary>
        /// Gets or sets the type of trust relationship the user has with the game session:
        /// </summary>
        public required TrustLevel TrustLevel { get; set; }

        /// <summary>
        /// The main user identity.
        /// </summary>
        public required string PlatformUserId { get; set; }
    }

    /// <summary>
    /// A game history record
    /// </summary>
    [PrimaryKey(nameof(Id))]
    public class GameHistoryRecord : IDisposable
    {
        /// <summary>
        /// Gets or sets the id of the record.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Template of the game session.
        /// </summary>
        public required string Template { get; set; }

        /// <summary>
        /// Settings of the game session.
        /// </summary>
        [Column(TypeName = "jsonb")]
        public required JsonDocument Settings { get; set; }

        /// <summary>
        /// Gets or sets the participants to the game.
        /// </summary>
        public List<UserGameHistoryRecord> Participants { get; set; } = new();

        /// <summary>
        /// Gets or sets the date the game was created, UTC.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets the date the game was completed, UTC.
        /// </summary>
        public DateTime? CompletedOn { get; set; }

        /// <summary>
        /// Gets or sets custom data associated with the game.
        /// </summary>
        [Column(TypeName = "jsonb")]
        public required JsonDocument CustomData { get; set; }

        ///<inheritdoc/>
        public void Dispose()
        {
            CustomData?.Dispose();
        }

    }

    /// <summary>
    /// Provides an abstraction to store Game history related data.
    /// </summary>
    public interface IGameHistoryStorage
    {
        /// <summary>
        /// Adds a record to the game history.
        /// </summary>
        /// <param name="record"></param>
        /// <returns></returns>
        Task AddHistoryRecordAsync(GameHistoryRecord record);


        /// <summary>
        /// Returns the most recent history records a player participated in.
        /// </summary>
        /// <param name="participantId"></param>
        /// <param name="skip"></param>
        /// <param name="limit"></param>
        /// <returns></returns>
        Task<IEnumerable<GameHistoryRecord>> GetLatestHistoryRecordAsync(Guid participantId, int skip = 0, int limit = 20);

        /// <summary>
        /// Gets a game history record by the game session id.
        /// </summary>
        /// <param name="gameId"></param>
        /// <returns></returns>
        Task<GameHistoryRecord?> GetGameHistoryAsync(Guid gameId);

        /// <summary>
        /// Updates a game history record.
        /// </summary>
        /// <param name="historyRecord"></param>
        /// <returns></returns>
        Task UpdateGameHistoryRecordAsync(GameHistoryRecord historyRecord);
    }

    internal class GameHistoryStorage : IGameHistoryStorage
    {
        private readonly DbContextAccessor _dbContextAccessor;

        public GameHistoryStorage(DbContextAccessor dbContextAccessor)
        {
            _dbContextAccessor = dbContextAccessor;
        }

        public async Task AddHistoryRecordAsync(GameHistoryRecord record)
        {
            var ctx = await _dbContextAccessor.GetDbContextAsync();
            ctx.Set<GameHistoryRecord>().Add(record);

            await ctx.SaveChangesAsync();
        }

        public async Task<IEnumerable<GameHistoryRecord>> GetLatestHistoryRecordAsync(Guid participantId,int skip = 0, int limit = 20)
        {
            var ctx = await _dbContextAccessor.GetDbContextAsync();
            return await ctx.Set<GameHistoryRecord>()
                .Include(r => r.Participants)
                .Where(r => r.Participants.Any(p => p.UserRecordId == participantId))
                .Take(limit)
                .Skip(skip)
                .OrderByDescending(r=>r.CreatedOn)
                .ToListAsync();
        }

        public async Task<GameHistoryRecord?> GetGameHistoryAsync(Guid gameId)
        {
            var ctx = await _dbContextAccessor.GetDbContextAsync();

            return await ctx.Set<GameHistoryRecord>().Include(r=>r.Participants).FirstOrDefaultAsync(r=>r.Id == gameId);
        }

        public async Task UpdateGameHistoryRecordAsync(GameHistoryRecord historyRecord)
        {
            var ctx = await _dbContextAccessor.GetDbContextAsync();
            ctx.Set<GameHistoryRecord>().Update(historyRecord);
            await ctx.SaveChangesAsync();
        }
    }

    internal class GameHistoryDbModelBuilder : IDbModelBuilder
    {
        public void OnModelCreating(ModelBuilder modelBuilder, string contextId, Dictionary<string, object> customData)
        {

            modelBuilder.Entity<GameHistoryRecord>();
            modelBuilder.Entity<UserGameHistoryRecord>();
        }
    }
}
