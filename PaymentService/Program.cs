using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("payment-service"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddOtlpExporter(opt =>
        {
            opt.Endpoint = new Uri("http://localhost:4317");
        }));

var app = builder.Build();

app.MapPost("/pay", async () =>
{
    // Simulate a payment gateway taking 50-150ms
    await Task.Delay(Random.Shared.Next(50, 150));

    var currentSpan = Activity.Current;
    currentSpan?.SetTag("payment.provider", "stripe-mock");
    currentSpan?.SetTag("payment.status", "approved");

    return Results.Ok(new { status = "approved", transactionId = Guid.NewGuid() });
});

app.Run("http://localhost:5002");