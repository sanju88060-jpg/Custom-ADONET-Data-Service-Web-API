namespace CustomAdoNetDataService.Models;

public sealed class CacheSettings
{
    public const string SectionName = "CacheSettings";
    public int ProductsCacheExpirationSeconds { get; set; } = 60;
}
