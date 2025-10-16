using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using BeachSearchPocApi.Models;
using Microsoft.AspNetCore.Mvc;
using NRedisStack;
using NRedisStack.RedisStackCommands;
using NRedisStack.Search;
using StackExchange.Redis;

namespace BeachSearchPocApi.Endpoints;

public static class BeachesEndpointExtensions
{
    private static IConnectionMultiplexer? _cache;
    public static void MapBeachesEndpoints(this IEndpointRouteBuilder endpoints, IConnectionMultiplexer redis)
    {
        endpoints.MapGet("beaches", HandleGetBeaches)
            .WithName("Get Beaches")
            .WithTags("Beaches")
            .Produces(StatusCodes.Status201Created)
            .WithOpenApi();
        
        endpoints.MapPost("beaches/seed", HandlePostBeaches)
            .WithName("Post Beaches")
            .WithTags("Beaches")
            .Produces(StatusCodes.Status201Created)
            .WithOpenApi();

        _cache =  redis;
    }

    private static async Task<IResult> HandleGetBeaches(string q) 
    {
        try
        {
            if (string.IsNullOrWhiteSpace(q))
                return Results.BadRequest("Query parameter 'q' é obrigatório");

            // ✅ SEM ReturnFields - retorna o documento JSON completo
            var query = new Query($"@name:{q}*")
                .Limit(0, 100);
        
            var db = _cache?.GetDatabase();
            var ft = db?.FT();
        
            if(ft == null)
                return Results.NoContent();
        
            var result = await ft.SearchAsync("idx:beaches", query);

            var beaches = result.Documents.Select(doc =>
            {
                var jsonStr = doc["json"].ToString();
            
                if (string.IsNullOrEmpty(jsonStr))
                    return null;
                
                return JsonSerializer.Deserialize<Beach>(jsonStr);
            }).Where(b => b != null).ToList();

            return Results.Ok(new SearchResponse(
                Total: (int)result.TotalResults,
                Results: beaches!
            ));
        }
        catch (ValidationException ex)
        {
            return Results.BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            return Results.Problem(
                title: "Erro ao buscar praias",
                detail: ex.Message
            );
        }
    }
    
    
    private static async Task<IResult> HandlePostBeaches()
        // [FromBody] CreateTimbreRequest request)
    {
        try
        {
            var sampleBeaches = new List<Beach>
            {
                new Beach("node", 416654172, -4.6432972, -37.5296529,
                    new BeachTags("Retiro Grande", "beach", "IBGE")),
                new Beach("node", 416654173, -4.6494535, -37.4741099,
                    new BeachTags("Redonda", "beach", "IBGE")),
                new Beach("node", 416657124, -23.1369845, -44.2826154,
                    new BeachTags("Sítio Forte", "beach", "IBGE")),
                new Beach("node", 416657125, -23.0123456, -44.1234567,
                    new BeachTags("Praia Grande", "beach", "IBGE")),
                new Beach("node", 416657126, -22.9876543, -43.9876543,
                    new BeachTags("Copacabana", "beach", "IBGE"))
            };
            
            var db = _cache?.GetDatabase();
            var json = db?.JSON();

            var tasks = sampleBeaches.Select(beach =>
            {
                var key = $"beach:{beach.Id}";
                return json?.SetAsync(key, "$", beach);
            });
    
            await Task.WhenAll(tasks);
    
            return Results.Ok(new { message = $"{sampleBeaches.Count} praias de exemplo adicionadas" });
        }
        catch (ValidationException ex)
        {
            return Results.BadRequest(ex.Message);
        }
    }
}