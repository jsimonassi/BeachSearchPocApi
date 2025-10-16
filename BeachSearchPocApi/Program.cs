using BeachSearchPocApi.Endpoints;
using NRedisStack.RedisStackCommands;
using NRedisStack.Search;
using NRedisStack.Search.Literals.Enums;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();

// Configurar Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(serviceProvider =>
{
    var redisConfig = ConfigurationOptions.Parse("localhost:6379");
    redisConfig.AbortOnConnectFail = false;
    redisConfig.ConnectTimeout = 5000;
    redisConfig.AsyncTimeout = 5000;
    return ConnectionMultiplexer.Connect(redisConfig);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "BeachSearchPoc API v1");
        options.DocumentTitle = "BeachSearchPoc API";
    });
}

// Inicializar Redis e criar índice
var redis = app.Services.GetRequiredService<IConnectionMultiplexer>();
var db = redis.GetDatabase();
var ft = db.FT();

try
{
    await ft.DropIndexAsync("idx:beaches");
}
catch 
{ 
    // Índice não existe, ok continuar
}

var schema = new Schema()
    // ✅ CORRETO: $.Tags.Name (com maiúsculas)
    .AddTextField(new FieldName("$.Tags.Name", "name"))
    .AddTagField(new FieldName("$.Tags.Natural", "type"))
    .AddNumericField(new FieldName("$.Lat", "lat"))
    .AddNumericField(new FieldName("$.Lon", "lon"))
    .AddNumericField(new FieldName("$.Id", "id"));

await ft.CreateAsync("idx:beaches", new FTCreateParams()
        .On(IndexDataType.JSON)
        .Prefix("beach:"),
    schema);

Console.WriteLine("✅ Índice criado com sucesso!");

// Mapear endpoints
var v1 = app.MapGroup("api/v1");
v1.MapBeachesEndpoints(redis);

app.UseHttpsRedirection();
app.Run();