using System.Security.Cryptography;
using SiteBite.Core.Interfaces;

namespace SiteBite.Infrastructure.Services;

public class RandomShortCodeGenerator : IShortCodeGenerator
{
    private const string Alphabet =
        "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private const int CodeLength = 8;

    public string Generate()
    {
        var result = new char[CodeLength];

        for (var i = 0; i < CodeLength; i++)
        {
            var index = RandomNumberGenerator.GetInt32(Alphabet.Length);
            result[i] = Alphabet[index];
        }

        return new string(result);
    }
}