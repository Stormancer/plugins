using Docker.DotNet.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Stormancer.GameServers.Agent;

var builder = WebApplication.CreateBuilder();

//Configuration
builder.Configuration.Sources.Clear();
builder.Configuration.AddJsonFile(Path.Combine(Environment.CurrentDirectory, "appsettings.json"), optional: false, reloadOnChange: true)
        .AddJsonFile(Path.Combine(Environment.CurrentDirectory, $"appsettings.{builder.Environment.EnvironmentName}.json"), optional: true, reloadOnChange: true)
        .AddEnvironmentVariables(prefix: "STRM_GS_AGENT_")
        .AddCommandLine(args);

builder.Services.AddHostedService<Worker>();
builder.Services.AddSingleton<Messager>();
builder.Services.AddSingleton<DockerService>();
builder.Services.AddSingleton<PortsManager>();
builder.Services.AddSingleton<AgentController>();
builder.Services.AddSingleton<ClientsManager>();
builder.Services.AddAuthorization();
builder.Services.AddLogging();

builder.Services.AddOptions<DockerAgentConfigurationOptions>()
    .Bind(builder.Configuration.GetSection(DockerAgentConfigurationOptions.ConfigurationSectionName))
    .ValidateDataAnnotations();

builder.WebHost.UseKestrel((ctx,kestrel) => 
{
    var options = ctx.Configuration.GetRequiredSection(DockerAgentConfigurationOptions.ConfigurationSectionName).Get<DockerAgentConfigurationOptions>();
    kestrel.ListenAnyIP(options?.HttpPort ?? 30001);
});

var app = builder.Build();

app.UseRouting();

//Disable web Apis used to control the agent.
//app.UseAuthentication();
//app.UseAuthorization();

//AdminApi.Map(app);
app.MapGet("/", () =>
{
    return Results.Ok();
});

await app.RunAsync();
