using System.Text.Json.Serialization;

namespace Hola.Train;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TrainCommand(string OperationId, long? ExpectedVersion, string Action, int Id = -1,
    int Count = 0, bool Flag = false, string? Stops = null, int Mode = 0, char? Origin = null, int[]? Cars = null,
    char? Station = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TrainLoad[]? Load = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TrainLoad(char To, string Kind, int Quantity);

// A retry acknowledges the original operation but must never roll a device back to an older snapshot.
public sealed record TrainResult(long Version, DateTimeOffset ServerTime, string State, string? Error,
    long ReceiptVersion, DateTimeOffset ReceiptTime);
