using Domain.SharedKernel;

namespace Domain.Warehouse.Errors
{
    public static class AddressErrors
    {
        public static readonly Error EmptyStreet =
            new("Address.EmptyStreet", "Street cannot be empty.");

        public static readonly Error EmptyCity =
            new("Address.EmptyCity", "City cannot be empty.");

        public static readonly Error EmptyCountry =
            new("Address.EmptyCountry", "Country cannot be empty.");

        public static readonly Error EmptyZipCode =
            new("Address.EmptyZipCode", "Zip code cannot be empty.");

        public static readonly Error StreetTooLong =
            new("Address.StreetTooLong", "Street cannot exceed 300 characters.");

        public static readonly Error CityTooLong =
            new("Address.CityTooLong", "City cannot exceed 100 characters.");

        public static readonly Error CountryTooLong =
            new("Address.CountryTooLong", "Country cannot exceed 100 characters.");

        public static readonly Error ZipCodeTooLong =
            new("Address.ZipCodeTooLong", "Zip code cannot exceed 20 characters.");
    }
}
