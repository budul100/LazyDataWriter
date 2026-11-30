using System.Linq;
using System.Xml.Linq;
using IVUTrafficNetworkImportService;
using LazyDataWriter;
using LazyDataWriterTests.Commons;
using LazyDataWriterTests.Models;
using Xunit;

namespace LazyDataWriterTests;

public class SoapWriterTests
    : Base
{
    #region Private Fields

    private static readonly XNamespace soapNamespace = "http://schemas.xmlsoap.org/soap/envelope/";

    #endregion Private Fields

    #region Public Methods

    [Fact]
    public void Write_AddedNamespace_DeclaresPrefixOnRoot()
    {
        var writer = new SoapWriter<TestClass>(withoutXmlHeader: true);
        writer.AddNamespace("http://www.subtest.de", "test");

        var result = writer.Write(GetTestClass());

        var root = XDocument.Parse(result).Root;

        Assert.NotNull(root);
        Assert.Equal("test", root.GetPrefixOfNamespace("http://www.subtest.de"));
    }

    [Fact]
    public void Write_NewInstances_ReturnIdenticalResults()
    {
        var test = GetTestClass();

        var first = new SoapWriter<TestClass>().Write(test);
        var second = new SoapWriter<TestClass>().Write(test);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Write_SimpleClass_ReturnsEnvelopeWithHeaderAndBody()
    {
        var writer = new SoapWriter<TestClass>();

        var result = writer.Write(GetTestClass());

        var root = XDocument.Parse(result).Root;

        Assert.NotNull(root);
        Assert.Equal(soapNamespace + "Envelope", root.Name);
        Assert.Equal("soap", root.GetPrefixOfNamespace(soapNamespace));
        Assert.NotNull(root.Element(soapNamespace + "Header"));
        Assert.NotNull(root.Element(soapNamespace + "Body"));
    }

    [Fact]
    public void Write_SimpleClass_WrapsContentInBody()
    {
        var writer = new SoapWriter<TestClass>();

        var result = writer.Write(GetTestClass());

        var body = XDocument.Parse(result).Root?.Element(soapNamespace + "Body");

        Assert.NotNull(body);

        var content = Assert.Single(body.Elements());

        Assert.Equal("TestClass", content.Name.LocalName);
        Assert.Equal("12345", GetChildValue(content, "IntegerProperty"));
    }

    [Fact]
    public void Write_TrafficNetworkRequest_WritesLinkDistance()
    {
        var test = new TrafficNetworkImportRequest
        {
            trafficNetwork = new trafficNetwork
            {
                links = [new Link { distance = "200" }]
            }
        };

        var writer = new SoapWriter<TrafficNetworkImportRequest>();

        var result = writer.Write(test);

        var distances = XDocument.Parse(result).Descendants()
            .Where(e => e.Name.LocalName == "distance")
            .Select(e => e.Value).ToArray();

        Assert.Equal("200", Assert.Single(distances));
    }

    [Fact]
    public void Write_WithoutXmlHeader_OmitsXmlDeclaration()
    {
        var writer = new SoapWriter<TestClass>(withoutXmlHeader: true);

        var result = writer.Write(GetTestClass());

        Assert.DoesNotContain("<?xml", result);
    }

    #endregion Public Methods
}
