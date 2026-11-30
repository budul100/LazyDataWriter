using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using IVUTrafficNetworkImportService;
using LazyDataWriter;
using LazyDataWriterTests.Commons;
using LazyDataWriterTests.Models;
using Xunit;

namespace LazyDataWriterTests;

public class XmlWriterTests
    : Base
{
    #region Public Methods

    [Fact]
    public void AddNamespace_AfterWrite_ThrowsInvalidOperationException()
    {
        var writer = new XmlWriter<TestClass>();
        writer.Write(GetTestClass());

        Assert.Throws<InvalidOperationException>(() => writer.AddNamespace("http://www.extra.de", "ex"));
    }

    [Fact]
    public void AddNamespace_WithPrefix_DeclaresPrefixOnRoot()
    {
        var writer = new XmlWriter<TestClass>();
        writer.AddNamespace("http://www.extra.de", "ex");

        var result = writer.Write(GetTestClass());

        var root = XDocument.Parse(result).Root;

        Assert.NotNull(root);
        Assert.Equal("ex", root.GetPrefixOfNamespace("http://www.extra.de"));
    }

    [Fact]
    public void Write_Iso88591Encoding_DeclaresEncodingInHeader()
    {
        var encodingText = "ISO-8859-1";
        var encoding = Encoding.GetEncoding(encodingText);

        var writer = new XmlWriter<TestClass>(encoding: encoding);

        var result = writer.Write(GetTestClass());

        Assert.Contains(encodingText, result, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Write_NewInstancesWithSameConfiguration_ReturnIdenticalResults()
    {
        var test = GetTestClass();

        var first = new XmlWriter<TestClass>("test", "http://www.subtest.de").Write(test);
        var second = new XmlWriter<TestClass>("test", "http://www.subtest.de").Write(test);

        Assert.Equal(first, second);
    }

    [Fact]
    public void Write_ParallelFirstCalls_ReturnIdenticalResults()
    {
        var test = GetTestClass();
        var writer = new XmlWriter<TestClass>("test", "http://www.subtest.de");

        var results = new string[32];

        Parallel.For(0, results.Length, i => results[i] = writer.Write(test));

        Assert.Single(results.Distinct());
    }

    [Fact]
    public void Write_RootElementAndNamespace_UsesGivenRoot()
    {
        var writer = new XmlWriter<TestClass>("test", "http://www.subtest.de");

        var result = writer.Write(GetTestClass());

        var root = XDocument.Parse(result).Root;

        Assert.NotNull(root);
        Assert.Equal(XName.Get("test", "http://www.subtest.de"), root.Name);
    }

    [Fact]
    public void Write_SimpleClass_ReturnsRootElementOfType()
    {
        var writer = new XmlWriter<TestClass>();

        var result = writer.Write(GetTestClass());

        var root = XDocument.Parse(result).Root;

        Assert.NotNull(root);
        Assert.Equal(XName.Get("TestClass", "http://www.test.de"), root.Name);
    }

    [Fact]
    public void Write_SimpleClass_WritesPropertyValues()
    {
        var writer = new XmlWriter<TestClass>();

        var result = writer.Write(GetTestClass());

        var root = XDocument.Parse(result).Root;

        Assert.NotNull(root);
        Assert.Equal("12345", GetChildValue(root, "IntegerProperty"));
        Assert.Equal("Lorem ipsum", GetChildValue(root, "StringProperty"));
    }

    [Fact]
    public void Write_SimpleClass_WritesXmlDeclarationWithUtf8()
    {
        var writer = new XmlWriter<TestClass>();

        var result = writer.Write(GetTestClass());

        Assert.StartsWith("<?xml", result);
        Assert.Contains("utf-8", result, StringComparison.OrdinalIgnoreCase);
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

        var writer = new XmlWriter<TrafficNetworkImportRequest>(rootNamespace: "http://intf.mb.ivu.de/network/standardimport/remote");

        var result = writer.Write(test);

        var distances = XDocument.Parse(result).Descendants()
            .Where(e => e.Name.LocalName == "distance")
            .Select(e => e.Value).ToArray();

        Assert.Equal("200", Assert.Single(distances));
    }

    [Fact]
    public void Write_Trans402_WritesBtbAbbreviation()
    {
        var test = new TRANS
        {
            DATA = new DATA
            {
                GRUNDDATEN = new GRUNDDATEN
                {
                    BETRIEBSBEREICHE = new BETRIEBSBEREICHE
                    {
                        BTB = [new BTB { KBEZ = "TEST" }]
                    }
                }
            }
        };

        var writer = new XmlWriter<TRANS>();

        var result = writer.Write(test);

        var document = XDocument.Parse(result);

        var values = document.Descendants().Attributes()
            .Where(a => a.Name.LocalName == "KBEZ").Select(a => a.Value)
            .Concat(document.Descendants()
                .Where(e => e.Name.LocalName == "KBEZ").Select(e => e.Value)).ToArray();

        Assert.NotNull(document.Root);
        Assert.Equal(XName.Get("TRANS", "trans.dtd"), document.Root.Name);
        Assert.Equal("TEST", Assert.Single(values));
    }

    [Fact]
    public void Write_WithoutXmlHeader_OmitsXmlDeclaration()
    {
        var writer = new XmlWriter<TestClass>(withoutXmlHeader: true);

        var result = writer.Write(GetTestClass());

        var root = XDocument.Parse(result).Root;

        Assert.DoesNotContain("<?xml", result);
        Assert.NotNull(root);
        Assert.Equal("TestClass", root.Name.LocalName);
    }

    #endregion Public Methods
}
