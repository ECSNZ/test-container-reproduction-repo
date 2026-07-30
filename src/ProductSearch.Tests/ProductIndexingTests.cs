using Elasticsearch.Net;
using Nest;
using Testcontainers.Elasticsearch;

namespace ProductSearch.Tests;

public class ProductIndexingTests : IAsyncLifetime
{
    private readonly ElasticsearchContainer _container;
    private IElasticClient _client = null!;
    private const string IndexName = "products";

    public ProductIndexingTests()
    {
        _container = new ElasticsearchBuilder("elasticsearch:8.6.1").Build();
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var connectionString = _container.GetConnectionString();
        var settings = new ConnectionSettings(new Uri(connectionString))
            .EnableApiVersioningHeader()
            .ServerCertificateValidationCallback(CertificateValidations.AllowAll)
            .DefaultIndex(IndexName);

        _client = new ElasticClient(settings);
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    [Fact]
    public async Task IndexProduct_ThenRetrieve_ShouldReturnIndexedProduct()
    {
        // Arrange
        var product = new Product
        {
            Id = "1",
            Name = "Test Product",
            Description = "A product used for testing",
            Price = 9.99m
        };

        // Act: index the product
        var indexResponse = await _client.IndexDocumentAsync(product);
        Assert.True(indexResponse.IsValid, $"Indexing failed: {indexResponse.DebugInformation}");

        // Refresh the index so the document is immediately searchable
        await _client.Indices.RefreshAsync(IndexName);

        // Act: retrieve the product by id
        var getResponse = await _client.GetAsync<Product>(product.Id, g => g.Index(IndexName));
        Assert.True(getResponse.IsValid, $"Get failed: {getResponse.DebugInformation}");
        Assert.NotNull(getResponse.Source);
        Assert.Equal(product.Name, getResponse.Source.Name);
        Assert.Equal(product.Description, getResponse.Source.Description);
        Assert.Equal(product.Price, getResponse.Source.Price);
    }
}
