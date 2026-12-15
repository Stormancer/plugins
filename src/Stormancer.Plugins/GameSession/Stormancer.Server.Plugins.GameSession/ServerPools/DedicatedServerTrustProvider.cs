using Stormancer.Server.Plugins.Users.Trust;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Stormancer.Server.Plugins.GameSession
{
    internal class DedicatedServerTrustProvider : IUserTrustProvider
    {
        public Task OnEvaluateTrustLevel(EvaluateTrustLevelContext context)
        {
            if(context.Session.platformId.Platform.StartsWith("gameServer"))
            {
                context.TrustLevel = TrustLevel.FullTrust;
            }
            return Task.CompletedTask;
        }
    }
}
