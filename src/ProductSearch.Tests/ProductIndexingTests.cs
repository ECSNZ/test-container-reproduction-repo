using Elasticsearch.Net;
using Nest;
using NUnit.Framework;
using Testcontainers.Elasticsearch;

namespace ProductSearch.Tests;

[TestFixture]
public class ProductIndexingTests
{
    private ElasticsearchContainer _container = null!;
    private IElasticClient _client = null!;
    private const string IndexName = "products";
    private static readonly List<Product> SeededProducts = new();

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _container = new ElasticsearchBuilder("elasticsearch:8.11.0").Build();
        await _container.StartAsync();

        var connectionString = _container.GetConnectionString();
        var settings = new ConnectionSettings(new Uri(connectionString))
            .EnableApiVersioningHeader()
            .ServerCertificateValidationCallback(CertificateValidations.AllowAll)
            .DefaultIndex(IndexName);

        _client = new ElasticClient(settings);

        for (var i = 1; i <= 20; i++)
        {
            var product = new Product
            {
                Id = i.ToString(),
                Name = $"Product {i}",
                Description = $"Description for product {i}",
                Price = i * 10.00m
            };
            SeededProducts.Add(product);
            await _client.IndexDocumentAsync(product);
        }

        await _client.Indices.RefreshAsync(IndexName);
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _container.DisposeAsync();
        SeededProducts.Clear();
    }

    [Test]
    public async Task IndexProduct_ThenRetrieve_ShouldReturnIndexedProduct()
    {
        var expected = SeededProducts.First();

        var getResponse = await _client.GetAsync<Product>(expected.Id, g => g.Index(IndexName));

        Assert.That(getResponse.IsValid, Is.True, $"Get failed: {getResponse.DebugInformation}");
        Assert.That(getResponse.Source, Is.Not.Null);
        Assert.That(getResponse.Source!.Name, Is.EqualTo(expected.Name));
        Assert.That(getResponse.Source.Description, Is.EqualTo(expected.Description));
        Assert.That(getResponse.Source.Price, Is.EqualTo(expected.Price));
    }

    [Test]
    public async Task AllSeededProducts_ShouldBeRetrievable()
    {
        var searchResponse = await _client.SearchAsync<Product>(s => s
            .Index(IndexName)
            .MatchAll()
            .Size(20));

        Assert.That(searchResponse.IsValid, Is.True, $"Search failed: {searchResponse.DebugInformation}");
        Assert.That(searchResponse.Documents.Count, Is.EqualTo(SeededProducts.Count));
    }
}
