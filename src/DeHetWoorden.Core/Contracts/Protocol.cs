namespace DeHetWoorden.Core.Contracts;

/// <summary>Names the client and the server must agree on, besides the DTOs. Clients cached on players' devices use them: never change.</summary>
public static class Protocol
{
    /// <summary>Header that carries the organizer's secret token.</summary>
    public const string HostTokenHeader = "X-Host-Token";

    /// <summary>Path of the live game hub, relative to the site root.</summary>
    public const string LiveHubPath = "hubs/live";
}
