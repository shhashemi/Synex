namespace Synex.Shared.GameDefinitions;

/// <summary>
/// A published game definition. <see cref="Payload"/> is the base64 of the
/// exact definition JSON bytes and <see cref="Signature"/> (base64 ECDSA
/// P-256 / SHA-256) covers those bytes. The other fields are a convenience and
/// must match the payload.
/// </summary>
public sealed record SignedDefinition(string GameId, int DefinitionVersion, string Payload, string Signature);

/// <summary>One entry of <c>GET /api/definitions</c>.</summary>
public sealed record DefinitionVersionInfo(string GameId, int DefinitionVersion);
