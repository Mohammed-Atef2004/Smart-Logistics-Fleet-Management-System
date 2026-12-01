using Domain.Common;
using Domain.Inventory.Errors;
using Domain.SharedKernel;

namespace Domain.Inventory.ValueObjects
{
    /// <summary>
    /// Product identity/details of an inventory item. Values are trimmed and
    /// length-checked here, so the persistence configuration and the domain
    /// agree on the same limits.
    /// </summary>
    public sealed class ProductInfo : ValueObject
    {
        public const int MaxSkuLength = 100;
        public const int MaxNameLength = 300;
        public const int MaxDescriptionLength = 1000;

        public string Sku { get; }
        public string Name { get; }
        public string? Description { get; }

        private ProductInfo() { }

        private ProductInfo(string sku, string name, string? description)
        {
            Sku = sku;
            Name = name;
            Description = description;
        }

        public static Result<ProductInfo> Create(string sku, string name, string? description = null)
        {
            var normalizedSku = sku?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedSku))
                return Result<ProductInfo>.Failure(ProductInfoErrors.EmptySku);

            if (normalizedSku.Length > MaxSkuLength)
                return Result<ProductInfo>.Failure(ProductInfoErrors.SkuTooLong);

            var normalizedName = name?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedName))
                return Result<ProductInfo>.Failure(ProductInfoErrors.EmptyName);

            if (normalizedName.Length > MaxNameLength)
                return Result<ProductInfo>.Failure(ProductInfoErrors.NameTooLong);

            var normalizedDescription = string.IsNullOrWhiteSpace(description)
                ? null
                : description.Trim();

            if (normalizedDescription is { Length: > MaxDescriptionLength })
                return Result<ProductInfo>.Failure(ProductInfoErrors.DescriptionTooLong);

            return Result<ProductInfo>.Success(
                new ProductInfo(normalizedSku, normalizedName, normalizedDescription));
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Sku;
            yield return Name;
            yield return Description ?? string.Empty;
        }
    }
}
