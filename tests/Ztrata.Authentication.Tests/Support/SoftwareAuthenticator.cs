using System.Buffers.Binary;
using System.Buffers.Text;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ztrata.Authentication.Tests;

/// <summary>Creates and uses a passkey as a browser and a device do, with real signatures.</summary>
internal sealed class SoftwareAuthenticator : IDisposable
{
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private string? _userHandle;

    public byte[] CredentialId { get; } = RandomNumberGenerator.GetBytes(32);

    public string Origin { get; set; } = "http://localhost";

    public uint SignCount { get; set; }

    /// <summary>Whether the device asked for a fingerprint or a PIN.</summary>
    public bool VerifiesUser { get; set; } = true;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>Asks for the options, and answers them.</summary>
    public async Task<HttpResponseMessage> AddAsync(HttpClient client, string name = "Laptop") =>
        await SendAsync(client, HttpMethod.Post, "/passkeys", new { name, credential = Create(await GetOptionsAsync(client, "/passkeys/options")) });

    public async Task<HttpResponseMessage> SignInAsync(HttpClient client, bool remember = false) =>
        await SendAsync(client, HttpMethod.Post, "/passkeylogin", new { credential = Sign(await GetOptionsAsync(client, "/passkeylogin/options")), remember });

    public async Task<HttpResponseMessage> ConfirmAsync(HttpClient client) =>
        await SendAsync(client, HttpMethod.Put, "/passkeylogin", new { credential = Sign(await GetOptionsAsync(client, "/passkeylogin/options")) });

    public static async Task<JsonElement> GetOptionsAsync(HttpClient client, string url)
    {
        using var response = await client.PostAsync(url, null, Token);
        return await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<JsonElement>(Token);
    }

    /// <summary>Sends a request with the header that browsers add, which Identity checks.</summary>
    public async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string url, object body)
    {
        using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body) };
        request.Headers.Add("Origin", "http://localhost");
        return await client.SendAsync(request, Token);
    }

    /// <summary>What <c>navigator.credentials.create()</c> returns.</summary>
    public JsonObject Create(JsonElement options)
    {
        _userHandle = options.GetProperty("user").GetProperty("id").GetString();
        var data = GetData(options.GetProperty("rp").GetProperty("id").GetString()!, isNew: true);
        byte[] attestation =
        [
            0xA3, // A map with 3 items.
            .. Text("fmt"), .. Text("none"),
            .. Text("attStmt"), 0xA0,
            .. Text("authData"), .. Bytes(data),
        ];
        return ToCredential(new()
        {
            ["clientDataJSON"] = Encode(GetClientData("webauthn.create", options)),
            ["attestationObject"] = Encode(attestation),
            ["transports"] = new JsonArray("internal", "made-up"),
        });
    }

    /// <summary>What <c>navigator.credentials.get()</c> returns.</summary>
    public JsonObject Sign(JsonElement options)
    {
        SignCount += SignCount > 0 ? 1u : 0;
        var data = GetData(options.GetProperty("rpId").GetString()!, isNew: false);
        var clientData = GetClientData("webauthn.get", options);
        return ToCredential(new()
        {
            ["clientDataJSON"] = Encode(clientData),
            ["authenticatorData"] = Encode(data),
            ["signature"] = Encode(_key.SignData(
                [.. data, .. SHA256.HashData(clientData)], HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence)),
            ["userHandle"] = _userHandle,
        });
    }

    public void Dispose() => _key.Dispose();

    private JsonObject ToCredential(JsonObject response) => new()
    {
        ["id"] = Encode(CredentialId),
        ["rawId"] = Encode(CredentialId),
        ["type"] = "public-key",
        ["clientExtensionResults"] = new JsonObject(),
        ["response"] = response,
    };

    private byte[] GetClientData(string type, JsonElement options) => JsonSerializer.SerializeToUtf8Bytes(
        new { type, challenge = options.GetProperty("challenge").GetString(), origin = Origin, crossOrigin = false });

    private byte[] GetData(string domain, bool isNew)
    {
        var count = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(count, SignCount);
        var flags = (byte)(0x01 | (VerifiesUser ? 0x04 : 0) | (isNew ? 0x40 : 0));
        byte[] data = [.. SHA256.HashData(Encoding.UTF8.GetBytes(domain)), flags, .. count];
        return isNew ? [.. data, .. new byte[16], 0, (byte)CredentialId.Length, .. CredentialId, .. GetPublicKey()] : data;
    }

    /// <summary>In the COSE format: an ES256 key, on the P-256 curve.</summary>
    private byte[] GetPublicKey()
    {
        var point = _key.ExportParameters(includePrivateParameters: false).Q;
        return [0xA5, 0x01, 0x02, 0x03, 0x26, 0x20, 0x01, 0x21, .. Bytes(point.X!), 0x22, .. Bytes(point.Y!)];
    }

    private static byte[] Text(string text) => [(byte)(0x60 + text.Length), .. Encoding.ASCII.GetBytes(text)];

    private static byte[] Bytes(byte[] bytes) => [0x58, checked((byte)bytes.Length), .. bytes];

    private static string Encode(byte[] bytes) => Base64Url.EncodeToString(bytes);
}
