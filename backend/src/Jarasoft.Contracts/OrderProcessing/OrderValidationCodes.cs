namespace Jarasoft.Contracts.OrderProcessing;

public static class OrderValidationCodes
{
    public const string EmptyOrder = "EMPTY_ORDER";
    public const string TooManyItems = "TOO_MANY_ITEMS";
    public const string InvalidQuantity = "INVALID_QUANTITY";
    public const string DuplicateProduct = "DUPLICATE_PRODUCT";
    public const string ProductNotFound = "PRODUCT_NOT_FOUND";
    public const string ProductInactive = "PRODUCT_INACTIVE";
    public const string InsufficientStock = "INSUFFICIENT_STOCK";
}
