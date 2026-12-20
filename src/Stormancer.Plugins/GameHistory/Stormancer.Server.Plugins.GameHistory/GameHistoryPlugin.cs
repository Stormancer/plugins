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

using Org.BouncyCastle.Crypto.Modes;
using Stormancer.Cluster;
using Stormancer.Core;
using Stormancer.Diagnostics;
using Stormancer.Plugins;
using Stormancer.Server.Plugins.AdminApi;
using Stormancer.Server.Plugins.Database.EntityFrameworkCore;
using Stormancer.Server.Plugins.GameSession;
using Stormancer.Server.Plugins.Users;
using Stormancer.Server.Plugins.Users.Trust;
using System.Reflection;

namespace Stormancer.Server.Plugins.GameHistory
{
    class GameHistoryPlugin : IHostPlugin
    {
        public void Build(HostPluginBuildContext ctx)
        {
            ctx.ConfigureHostDependencies((IDependencyBuilder builder) =>
            {
                builder.Register(static r => new GameHistoryUpdateController(r.Resolve<GameHistoryService>(), r.Resolve<IUserSessions>(), r.Resolve<IGameSessionService>())).InstancePerRequest();
                builder.Register(static r => new GameHistoryService(r.Resolve<IGameSessionService>(), r.Resolve<IUserTrustService>(), r.Resolve<IGameHistoryStorage>())).InstancePerRequest();
                builder.Register(static r => new GameHistoryStorage(r.Resolve<DbContextAccessor>())).As<IGameHistoryStorage>();
                builder.Register(static r => new GameHistoryGameSessionEventHandler(r.Resolve<GameHistoryService>(), r.Resolve<DbContextAccessor>(), r.Resolve<ISceneHost>(), r.Resolve<ILogger>())).As<IGameSessionEventHandler>().InstancePerRequest();
                builder.Register(static r => new GameHistoryDbModelBuilder()).As<IDbModelBuilder>();
                builder.Register(static r => new AdminWebApiConfig()).As<IAdminWebApiConfig>().SingleInstance();
                builder.Register(static r => new GameHistoryAdminController(r.Resolve<DbContextAccessor>())).InstancePerRequest();
            });

            ctx.SceneCreated += (ISceneHost scene) =>
            {
                if (scene.TemplateMetadata.ContainsKey(GameSessionConstants.METADATA_KEY))
                {
                    scene.TemplateMetadata.Add(GameHistoryConstants.GAMESESSION_HISTORY_METADATA, Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0.0");
                }

                if (scene.TemplateMetadata.ContainsKey(GameHistoryConstants.GAMESESSION_HISTORY_METADATA))
                {
                    scene.AddController<GameHistoryUpdateController>();
                }
            };

            ctx.SceneCreated += (ISceneHost scene) =>
            {
                if (scene.TemplateMetadata.ContainsKey(GameSessionConstants.METADATA_KEY))
                {
                    scene.TemplateMetadata.Add(GameHistoryConstants.GAMESESSION_HISTORY_METADATA, Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0.0");
                }

                if (scene.TemplateMetadata.ContainsKey(GameHistoryConstants.GAMESESSION_HISTORY_METADATA))
                {
                    scene.AddController<GameHistoryUpdateController>();
                }
            };
        }
    }
}
