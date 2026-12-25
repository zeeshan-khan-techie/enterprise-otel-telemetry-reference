using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Diagnostics;
using OpenTelemetry.Logs;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("payment-service"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddOtlpExporter(opt =>
        {
            opt.Endpoint = new Uri("http://localhost:4317");
        }));

builder.Logging.AddOpenTelemetry(logging =>
{
    logging.IncludeFormattedMessage = true;
    logging.IncludeScopes = true;
    logging.SetResourceBuilder(
        ResourceBuilder.CreateDefault().AddService("order-service")); // use "payment-service" in PaymentService
    logging.AddOtlpExporter(); // sends to http://localhost:4317 by default
});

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
app.Logger.LogInformation("Payment approved for provider {Provider}", "stripe");
app.Run("http://localhost:5002");