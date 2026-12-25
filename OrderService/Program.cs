using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Diagnostics;
using OpenTelemetry.Logs;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient();

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("order-service"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation() // Automatically attaches W3C traceparent header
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

app.MapPost("/orders", async (IHttpClientFactory httpClientFactory) =>
{
    var orderId = $"ORD-{Random.Shared.Next(1000, 9999)}";
    Activity.Current?.SetTag("order.id", orderId);
    Activity.Current?.SetTag("customer.tier", "enterprise");

    var client = httpClientFactory.CreateClient();
    var response = await client.PostAsync("http://localhost:5002/pay", null);
    var paymentResult = await response.Content.ReadAsStringAsync();

    return Results.Ok(new { orderId, payment = paymentResult });
});
var orderId = Guid.NewGuid().ToString("N").Substring(0, 8);
app.Logger.LogInformation("Processing order {OrderId} for customer tier {Tier}", orderId, "gold");
app.Run("http://localhost:5001");