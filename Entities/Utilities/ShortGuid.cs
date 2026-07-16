using System.Text;

namespace ServiceTemplate.Entities.Utilities;

/// <summary>
/// Generates a compact, human-readable ID by base-32-encoding a random GUID
/// and prepending a 3-character entity prefix.
/// Example output: "EXM" + 19-char base32 = "EXMA4BXKL7MNP2QRSTU9V"
/// </summary>
public static class ShortGuid
{
    private const string Base32Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    /// <summary>
    /// Generates a new short ID with the given 3-character prefix seed.
    /// </summary>
    /// <param name="seed">Exactly 3 uppercase letters identifying the entity type (e.g. "EXM").</param>
    public static string NewId(string seed)
    {
        if (string.IsNullOrWhiteSpace(seed) || seed.Length != 3)
            throw new ArgumentException("Id seed must be exactly 3 characters.", nameof(seed));

        byte[] bytes = Guid.NewGuid().ToByteArray();

        StringBuilder sb = new();
        int bitBuffer = 0;
        int bitCount = 0;

        foreach (byte b in bytes)
        {
            bitBuffer = (bitBuffer << 8) | b;
            bitCount += 8;
            while (bitCount >= 5)
            {
                bitCount -= 5;
                sb.Append(Base32Chars[(bitBuffer >> bitCount) & 0x1F]);
            }
        }

        if (bitCount > 0)
            sb.Append(Base32Chars[(bitBuffer << (5 - bitCount)) & 0x1F]);

        return seed.ToUpperInvariant() + sb.ToString()[..19];
    }
}
