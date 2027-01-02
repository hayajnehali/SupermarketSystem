using Branch.Application;
using Branch.Infrastructure;
using Branch.Worker.Synchronization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Supermarket.BuildingBlocks.Identity;
using Supermarket.Infrastructure.Shared.Execution;
using Supermarket.Infrastructure.Shared.Persistence;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddBranchApplication();
builder.Services.AddBranchInfrastructure(builder.Configuration);
// The worker has no HTTP request, so this actor replaces the one that reads the signed-in employee.
builder.Services.AddSingleton<ICurrentActor>(new ServiceActor(SynchronizationWorker.ActorId));
builder.Services.AddHostedService<SynchronizationWorker>();

var host = builder.Build();
await host.Services.EnsureDatabaseVersionAsync();
await host.RunAsync();
