using System.Text.Json;
using Core;
using MongoDB.Driver;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;

var builder = WebApplication.CreateBuilder(args);
var mongo = new MongoClient(builder.Configuration["MONGO_URL"] ?? "mongodb://localhost:27017");
builder.Services.AddSingleton(mongo.GetDatabase("water").GetCollection<Stored>("readings"));
builder.Services.AddHostedService<Ingest>();
var app = builder.Build();
var window = builder.Configuration.GetValue("LEAK_WINDOW", 60);

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/meters/{id}", async (string id, IMongoCollection<Stored> db) =>
{
    var rows = await db.Find(x => x.MeterId == id).SortByDescending(x => x.Time)
        .Limit(Math.Max(window, 60)).ToListAsync();
    var readings = rows.Select(x => new Reading(x.MeterId, new DateTimeOffset(x.Time), x.Liters)).ToList();
    return new { leak = Rules.IsLeak(readings, window), readings = readings.Take(60).Reverse() };
});
app.Run();

public record Stored(string Id, string MeterId, DateTime Time, double Liters);

public class Ingest(IMongoCollection<Stored> db, IConfiguration config, ILogger<Ingest> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        var client = new MqttFactory().CreateMqttClient();
        // Fast id + gemt session: brokeren holder målinger, mens backend er nede
        var options = new MqttClientOptionsBuilder()
            .WithTcpServer(config["MQTT_HOST"] ?? "localhost")
            .WithClientId("water-backend").WithCleanSession(false).Build();
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        client.ApplicationMessageReceivedAsync += async e =>
        {
            Reading? r = null;
            try { r = JsonSerializer.Deserialize<Reading>(e.ApplicationMessage.PayloadSegment, json); }
            catch (JsonException) { }
            if (!Rules.IsValid(r, e.ApplicationMessage.Topic, DateTimeOffset.UtcNow))
            {
                log.LogWarning("Afviste ugyldig måling");
                return;
            }
            var row = new Stored($"{r!.MeterId}|{r.Time:O}", r.MeterId, r.Time.UtcDateTime, r.Liters);
            while (true) // kvitter først, når målingen er gemt
            {
                try
                {
                    await db.ReplaceOneAsync(x => x.Id == row.Id, row, new ReplaceOptions { IsUpsert = true }, stop);
                    return;
                }
                catch (Exception ex) when (!stop.IsCancellationRequested)
                {
                    log.LogError(ex, "Kunne ikke gemme, prøver igen");
                    await Task.Delay(2000, stop);
                }
            }
        };

        while (!stop.IsCancellationRequested)
        {
            try
            {
                if (!client.IsConnected)
                {
                    await client.ConnectAsync(options, stop);
                    await client.SubscribeAsync("meters/+", MqttQualityOfServiceLevel.AtLeastOnce, stop);
                    log.LogInformation("Forbundet til MQTT");
                }
            }
            catch (Exception ex) when (!stop.IsCancellationRequested)
            {
                log.LogWarning("MQTT ikke tilgængelig: {Message}", ex.Message);
            }
            await Task.Delay(3000, stop);
        }
    }
}
