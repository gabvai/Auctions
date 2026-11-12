namespace AuctionApi.Models;

/// <summary>Kuro tipas. DB saugomas kaip tekstas (pvz., "Diesel").</summary>
public enum FuelType
{
    Petrol,
    Diesel,
    Hybrid,
    PluginHybrid,
    Electric,
    Lpg,
}

/// <summary>Pavarų dėžės tipas. DB saugomas kaip tekstas (pvz., "Automatic").</summary>
public enum Transmission
{
    Manual,
    Automatic,
}
