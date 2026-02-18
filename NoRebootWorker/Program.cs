using NoRebootWorker;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<RebootWatchdog>();
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "NoRebootService";
});
IHost host = builder.Build();
host.Run();
