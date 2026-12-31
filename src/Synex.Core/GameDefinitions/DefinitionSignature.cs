using System.Security.Cryptography;
using System.Text;
using Synex.Shared.GameDefinitions;

namespace Synex.Core.GameDefinitions;

/// <summary>Signs definitions at publish time and verifies them before they are loaded.</summary>
public static class DefinitionSignature
{
    private const int MaxPayloadBytes = 256 * 1024;

    /// <summary>Validates the definition, then signs its exact bytes.</summary>
    /// <exception cref="GameDefinitionValidationException">The definition is not acceptable.</exception>
    public static SignedDefinition Sign(string definitionJson, ECDsa privateKey)
    {
        ArgumentNullException.ThrowIfNull(definitionJson);
        ArgumentNullException.ThrowIfNull(privateKey);

        var definition = GameDefinitionLoader.LoadAndValidate(definitionJson);
        var payload = Encoding.UTF8.GetBytes(definitionJson);
        if (payload.Length > MaxPayloadBytes)
        {
            throw new GameDefinitionValidationException(["Definition is too large."]);
        }

        return new SignedDefinition(
            definition.GameId,
            definition.DefinitionVersion,
            Convert.ToBase64String(payload),
            Convert.ToBase64String(privateKey.SignData(payload, HashAlgorithmName.SHA256)));
    }

    /// <summary>
    /// Returns the definition only if the signature is valid, the content
    /// passes validation and it matches the envelope; otherwise null. Callers
    /// must also refuse a version older than the one they have.
    /// </summary>
    public static GameDefinition? Verify(SignedDefinition signed, ECDsa publicKey)
    {
        ArgumentNullException.ThrowIfNull(signed);
        ArgumentNullException.ThrowIfNull(publicKey);

        if (signed.Payload is null || signed.Signature is null || signed.Payload.Length > MaxPayloadBytes * 2)
        {
            return null;
        }

        try
        {
            var payload = Convert.FromBase64String(signed.Payload);
            if (!publicKey.VerifyData(payload, Convert.FromBase64String(signed.Signature), HashAlgorithmName.SHA256))
            {
                return null;
            }

            var definition = GameDefinitionLoader.LoadAndValidate(Encoding.UTF8.GetString(payload));

            return definition.GameId == signed.GameId && definition.DefinitionVersion == signed.DefinitionVersion
                ? definition
                : null;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or GameDefinitionValidationException)
        {
            return null;
        }
    }
}
