namespace BeachSearchPocApi.Models;

public record Beach(
    string Type,
    long Id,
    double Lat,
    double Lon,
    BeachTags Tags
);

public record BeachTags(
    string Name,
    string Natural,
    string Source
);

public record SearchResponse(
    int Total,
    List<Beach> Results
);