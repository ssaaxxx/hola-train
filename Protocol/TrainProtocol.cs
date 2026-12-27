using System.Text.Json.Serialization;

namespace Hola.Train;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TrainCommand(string OperationId, long? ExpectedVersion, string Action, int Id = -1,
    int Count = 0, bool Flag = false, string? Stops = null, int Mode = 0, char? Origin = null, int[]? Cars = null,
    char? Station = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TrainLoad[]? Load = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Peer = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? TripId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TrainQuote? Quote = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TrainQuote(char From, char To, int Fare, int Hosting);
public sealed record TrainDestination(string Peer, TrainQuote Quote, int Level, bool Landmark, int Engine, int[] Cars,
    int Completed, string? Unavailable);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TrainLoad(char To, string Kind, int Quantity);

// A retry acknowledges the original operation but must never roll a device back to an older snapshot.
public sealed record TrainResult(long Version, DateTimeOffset ServerTime, string State, string? Error,
    long ReceiptVersion, DateTimeOffset ReceiptTime,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TrainOffice? Office = null);

// A private projection for this viewer. Inaccessible visits carry no identity or station details.
public sealed record TrainOffice(bool Open, char Home, int Departures, long Credited, TrainVisit[] Visits,
    TrainDestination? Destination = null);
public sealed record TrainVisit(string TripId, bool Inbound, string? Peer, string? Name, char From, char To,
    DateTimeOffset Departed, DateTimeOffset Arrives, DateTimeOffset Leaves, DateTimeOffset Returns,
    int Passengers, int Tons, int Engine, int[] Cars, int Fare, int Hosting, bool Special, int Partnership, bool Paid);
