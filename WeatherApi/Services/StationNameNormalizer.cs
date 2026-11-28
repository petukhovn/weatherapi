using System.Text;

namespace WeatherApi.Services;

public static class StationNameNormalizer
{
    public static string Normalize(string stationName)
    {
        var result = new StringBuilder(stationName.Length);
        bool newWord = true;

        foreach (char c in stationName)
        {
            if (char.IsWhiteSpace(c))
            {
                result.Append(c);
                newWord = true;
            }
            else if (char.IsLetter(c))
            {
                result.Append(newWord
                    ? char.ToUpperInvariant(c)
                    : char.ToLowerInvariant(c));

                newWord = false;
            }
            else
                result.Append(c);
        }

        return result.ToString();
    }
}
