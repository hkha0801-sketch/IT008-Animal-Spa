using System.Globalization;
using Animal_Spa.Models;

namespace Animal_Spa.Services;

internal static class BookingPricing
{
    internal static bool TryWeight(string text, out decimal kg) =>
        decimal.TryParse(text.Replace("kg", "", StringComparison.OrdinalIgnoreCase).Trim().Replace(',', '.'),
            NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out kg) && kg > 0;

    internal static ApiServiceOption Resolve(IEnumerable<ApiServiceOption> options, PetDetailItem pet)
    {
        bool weighed = TryWeight(pet.Weight, out decimal kg);
        var matches = options.Where(o => o.Status == "ACTIVE" &&
            string.Equals(o.Species, pet.Type, StringComparison.OrdinalIgnoreCase) &&
            (o.MinWeight == null || weighed && kg >= o.MinWeight.Value) &&
            (o.MaxWeight == null || weighed && kg <= o.MaxWeight.Value)).ToArray();
        return matches.Length switch
        {
            1 => matches[0],
            0 when !weighed => throw new InvalidOperationException("Update the pet's weight before booking."),
            0 => throw new InvalidOperationException("No price matches this pet's species and weight."),
            _ => throw new InvalidOperationException("Multiple prices match this pet. Check the service weight ranges.")
        };
    }
}
