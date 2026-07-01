var builder = DistributedApplication.CreateBuilder(args);

var bd = builder.AddSqlServer("bdservertest")
    .AddDatabase("bd");

builder.Build().Run();
