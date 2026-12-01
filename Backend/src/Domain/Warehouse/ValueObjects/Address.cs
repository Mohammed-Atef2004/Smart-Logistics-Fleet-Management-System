using Domain.Common;
using Domain.SharedKernel;
using Domain.Warehouse.Errors;

namespace Domain.Warehouse.ValueObjects
{
    /// <summary>
    /// Postal address of a warehouse. Values are trimmed and length-checked
    /// against the persistence configuration.
    /// </summary>
    public sealed class Address : ValueObject
    {
        public const int MaxStreetLength = 300;
        public const int MaxCityLength = 100;
        public const int MaxCountryLength = 100;
        public const int MaxZipCodeLength = 20;

        public string Street { get; }
        public string City { get; }
        public string Country { get; }
        public string ZipCode { get; }

        private Address() { }

        private Address(string street, string city, string country, string zipCode)
        {
            Street = street;
            City = city;
            Country = country;
            ZipCode = zipCode;
        }

        public static Result<Address> Create(string street, string city, string country, string zipCode)
        {
            var normalizedStreet = street?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedStreet))
                return Result<Address>.Failure(AddressErrors.EmptyStreet);

            if (normalizedStreet.Length > MaxStreetLength)
                return Result<Address>.Failure(AddressErrors.StreetTooLong);

            var normalizedCity = city?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedCity))
                return Result<Address>.Failure(AddressErrors.EmptyCity);

            if (normalizedCity.Length > MaxCityLength)
                return Result<Address>.Failure(AddressErrors.CityTooLong);

            var normalizedCountry = country?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedCountry))
                return Result<Address>.Failure(AddressErrors.EmptyCountry);

            if (normalizedCountry.Length > MaxCountryLength)
                return Result<Address>.Failure(AddressErrors.CountryTooLong);

            var normalizedZipCode = zipCode?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedZipCode))
                return Result<Address>.Failure(AddressErrors.EmptyZipCode);

            if (normalizedZipCode.Length > MaxZipCodeLength)
                return Result<Address>.Failure(AddressErrors.ZipCodeTooLong);

            return Result<Address>.Success(
                new Address(normalizedStreet, normalizedCity, normalizedCountry, normalizedZipCode));
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Street;
            yield return City;
            yield return Country;
            yield return ZipCode;
        }
    }
}
