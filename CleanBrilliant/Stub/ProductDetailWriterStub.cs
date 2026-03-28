namespace CleanBrilliant.Stub
{
    // Stub implementation of Module 3 Team 5's IProductDetailWriter
    public class ProductDetailWriterStub(ILogger<ProductDetailWriterStub> logger) : IProductDetailWriter
    {
        public object CreateProductDetail(int productID, float volume, List<object> list)
        {
            if (logger.IsEnabled(LogLevel.Information))
                logger.LogInformation("[ProductDetailWriterStub] CreateProductDetail called — productID: {ProductID}, volume: {Volume}", productID, volume);
            return new { productID, volume, list };
        }
    }
}
