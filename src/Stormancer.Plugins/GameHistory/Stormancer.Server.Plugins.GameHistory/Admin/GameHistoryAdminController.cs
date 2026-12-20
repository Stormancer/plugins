using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using Stormancer.Server.Plugins.Database.EntityFrameworkCore;
using Stormancer.Server.Plugins.Users.Trust;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Stormancer.Server.Plugins.GameHistory
{

    /// <summary>
    /// Admin Web API controller for game history.
    /// </summary>
    [ApiController]
    [Route("_gameshistory")]
    public class GameHistoryAdminController : ODataController
    {
        private readonly DbContextAccessor _dbContextAccessor;

        /// <summary>
        /// Creates a new <see cref="GameHistoryAdminController"/> object.
        /// </summary>
        /// <param name="dbContextAccessor"></param>
        public GameHistoryAdminController(DbContextAccessor dbContextAccessor)
        {
            this._dbContextAccessor = dbContextAccessor;
        }

        /// <summary>
        /// Search through the game histories using ODATA.
        /// </summary>
        /// <param name="options"></param>
        /// <returns></returns>
        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<GameHistoryRecord>>> Get(ODataQueryOptions<GameHistoryRecord> options)
        {
            var dbContext = await _dbContextAccessor.GetDbContextAsync();

            
            var result = (IQueryable<GameHistoryRecord>)(options.ApplyTo(dbContext.Set<GameHistoryRecord>().Include(r => r.Participants)));
            return Ok((await result.ToListAsync()));
        }

        /// <summary>
        /// Gets a game history record.
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<GameHistoryRecord>> Details(Guid id)
        {
            var dbContext = await _dbContextAccessor.GetDbContextAsync();
            var r = await dbContext.Set<GameHistoryRecord>().Include(r => r.Participants).FirstOrDefaultAsync(r => r.Id == id);
            return Ok(r);
        }
    }
}
