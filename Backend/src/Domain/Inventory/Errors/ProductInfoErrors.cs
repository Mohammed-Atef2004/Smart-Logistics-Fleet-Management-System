using Domain.SharedKernel;

namespace Domain.Inventory.Errors
{
    public static class ProductInfoErrors
    {
        public static readonly Error EmptySku =
            new("ProductInfo.EmptySku", "SKU cannot be empty.");

        public static readonly Error EmptyName =
            new("ProductInfo.EmptyName", "Product name cannot be empty.");

        public static readonly Error SkuTooLong =
            new("ProductInfo.SkuTooLong", "SKU cannot exceed 100 characters.");

        public static readonly Error NameTooLong =
            new("ProductInfo.NameTooLong", "Product name cannot exceed 300 characters.");

        public static readonly Error DescriptionTooLong =
            new("ProductInfo.DescriptionTooLong", "Product description cannot exceed 1000 characters.");

        public static readonly Error DuplicateSku =
            new("ProductInfo.DuplicateSku", "An inventory item with the same SKU already exists.");
    }
}
