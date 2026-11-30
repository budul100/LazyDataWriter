using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Serialization;
using LazyDataWriter.Writers;

namespace LazyDataWriter;

/// <summary>
/// Serializes objects of type <typeparamref name="T"/> to XML strings.
/// Instances are safe to use from multiple threads after construction.
/// </summary>
/// <typeparam name="T">The type of the objects to serialize.</typeparam>
public class XmlWriter<T>
{
    #region Private Fields

    // XmlSerializer instances created with overrides or a root attribute are not cached by the runtime,
    // every instance would emit a new dynamic assembly which is never unloaded. They are cached here instead.
    private static readonly ConcurrentDictionary<SerializerKey, Lazy<XmlSerializer>> serializers = new();

    private readonly XmlSerializerNamespaces allNamespaces = new();
    private readonly Encoding? encoding;
    private readonly string? rootElement;
    private readonly string? rootNamespace;
    private readonly Lock syncRoot = new();

    private string? defaultNamespace;
    private XmlSerializerNamespaces? namespaces;
    private XmlSerializer? serializer;

    #endregion Private Fields

    #region Public Constructors

    /// <summary>
    /// Creates an XML writer with a root namespace. The name of the root element is taken
    /// from the type or its <see cref="XmlRootAttribute"/>.
    /// </summary>
    /// <param name="rootNamespace">The namespace of the root element.</param>
    /// <param name="withoutXmlHeader">
    /// If <c>true</c>, the XML declaration is omitted and the output is indented.
    /// </param>
    /// <param name="encoding">The encoding used in the XML declaration, UTF-8 by default.</param>
    public XmlWriter(string rootNamespace, bool withoutXmlHeader = false, Encoding? encoding = default)
    {
        this.rootNamespace = rootNamespace;
        this.encoding = encoding;

        WithoutXmlHeader = withoutXmlHeader;
    }

    /// <summary>
    /// Creates an XML writer with a root element and an optional root namespace.
    /// </summary>
    /// <param name="rootElement">The name of the root element.</param>
    /// <param name="rootNamespace">The namespace of the root element.</param>
    /// <param name="withoutXmlHeader">
    /// If <c>true</c>, the XML declaration is omitted and the output is indented.
    /// </param>
    /// <param name="encoding">The encoding used in the XML declaration, UTF-8 by default.</param>
    public XmlWriter(string? rootElement, string? rootNamespace = default, bool withoutXmlHeader = false,
        Encoding? encoding = default)
    {
        this.rootElement = rootElement;
        this.rootNamespace = rootNamespace;
        this.encoding = encoding;

        WithoutXmlHeader = withoutXmlHeader;
    }

    /// <summary>
    /// Creates an XML writer which takes root element and namespace from the type.
    /// </summary>
    /// <param name="withoutXmlHeader">
    /// If <c>true</c>, the XML declaration is omitted and the output is indented.
    /// </param>
    /// <param name="encoding">The encoding used in the XML declaration, UTF-8 by default.</param>
    public XmlWriter(bool withoutXmlHeader = false, Encoding? encoding = default)
        : this(default, default, withoutXmlHeader, encoding)
    { }

    #endregion Public Constructors

    #region Protected Constructors

    /// <summary>
    /// Creates an XML writer for derived classes which configure the writer themselves.
    /// </summary>
    protected XmlWriter()
    { }

    #endregion Protected Constructors

    #region Protected Properties

    /// <summary>
    /// Gets the attribute overrides used to create the serializer.
    /// </summary>
    protected XmlAttributeOverrides Overrides { get; } = new();

    /// <summary>
    /// Gets or sets a value indicating whether the XML declaration is omitted.
    /// </summary>
    protected bool WithoutXmlHeader { get; set; }

    #endregion Protected Properties

    #region Public Methods

    /// <summary>
    /// Registers an additional namespace which is declared on the root element.
    /// Must be called before the first call of <see cref="Write(T)"/>.
    /// </summary>
    /// <param name="ns">The namespace. Empty values are ignored.</param>
    /// <param name="prefix">The prefix of the namespace. If omitted, the namespace is the default namespace.</param>
    /// <exception cref="InvalidOperationException"><see cref="Write(T)"/> was already called.</exception>
    public void AddNamespace(string? ns, string? prefix = default)
    {
        if (string.IsNullOrWhiteSpace(ns))
        {
            return;
        }

        lock (syncRoot)
        {
            if (serializer is not null)
            {
                throw new InvalidOperationException("Namespaces cannot be added after the first call of Write.");
            }

            allNamespaces.Add(
                prefix: prefix ?? string.Empty,
                ns: ns);
        }
    }

    /// <summary>
    /// Serializes the content to an XML string.
    /// </summary>
    /// <param name="content">The content to serialize.</param>
    /// <returns>The XML string.</returns>
    public virtual string Write(T content)
    {
        CreateSerializer<T>(
            rootElement: rootElement,
            rootNamespace: rootNamespace);

        var result = GetString(content);

        return result;
    }

    #endregion Public Methods

    #region Protected Methods

    /// <summary>
    /// Creates the serializer on the first call, later calls do nothing.
    /// The serializer is shared between writers with the same configuration.
    /// </summary>
    /// <typeparam name="TSerialize">The type to serialize.</typeparam>
    /// <param name="rootElement">The name of the root element.</param>
    /// <param name="rootNamespace">The namespace of the root element.</param>
    protected void CreateSerializer<TSerialize>(string? rootElement, string? rootNamespace)
    {
        lock (syncRoot)
        {
            if (serializer is not null)
            {
                return;
            }

            var root = GetRootAttribute(
                rootElement: rootElement,
                rootNamespace: rootNamespace);

            SetNamespaces();

            var key = new SerializerKey(
                WriterType: GetType(),
                SerializeType: typeof(TSerialize),
                RootElement: root?.ElementName,
                RootNamespace: root?.Namespace,
                DefaultNamespace: defaultNamespace);

            serializer = serializers.GetOrAdd(
                key: key,
                valueFactory: _ => new Lazy<XmlSerializer>(() => GetNewSerializer(
                    type: typeof(TSerialize),
                    root: root))).Value;
        }
    }

    /// <summary>
    /// Serializes the content with the serializer created by <see cref="CreateSerializer{TSerialize}(string, string)"/>.
    /// </summary>
    /// <param name="content">The content to serialize.</param>
    /// <returns>The XML string.</returns>
    /// <exception cref="InvalidOperationException">The serializer was not created yet.</exception>
    protected string GetString(object? content)
    {
        var activeSerializer = serializer
            ?? throw new InvalidOperationException("The serializer was not created yet.");

        // XmlSerializer is thread-safe, the namespaces are copied to be independent of concurrent calls
        var activeNamespaces = namespaces is null
            ? default
            : new XmlSerializerNamespaces(namespaces);

        using var textWriter = new DefinedEncodingWriter(encoding);

        if (WithoutXmlHeader)
        {
            using var fragmentWriter = new XmlFragmentWriter(textWriter);

            fragmentWriter.Formatting = Formatting.Indented;

            activeSerializer.Serialize(
                o: content,
                xmlWriter: fragmentWriter,
                namespaces: activeNamespaces);
        }
        else
        {
            activeSerializer.Serialize(
                o: content,
                textWriter: textWriter,
                namespaces: activeNamespaces);
        }

        var result = textWriter.ToString();

        return result;
    }

    /// <summary>
    /// Applies the root attribute to the serializer overrides. Called only if no serializer
    /// with the same configuration exists yet.
    /// </summary>
    /// <param name="root">The root attribute, <c>null</c> if the type defines the root element.</param>
    protected virtual void SetRoot(XmlRootAttribute? root)
    {
        if (root is not null)
        {
            var rootAttributes = new XmlAttributes
            {
                XmlRoot = root,
            };

            Overrides.Add(
                type: typeof(T),
                attributes: rootAttributes);
        }
    }

    #endregion Protected Methods

    #region Private Methods

    private XmlSerializer GetNewSerializer(Type type, XmlRootAttribute? root)
    {
        SetRoot(root);

        var result = new XmlSerializer(
            type: type,
            overrides: Overrides,
            extraTypes: null,
            root: root,
            defaultNamespace: defaultNamespace);

        return result;
    }

    private XmlRootAttribute? GetRootAttribute(string? rootElement, string? rootNamespace)
    {
        var result = default(XmlRootAttribute);

        if (!string.IsNullOrWhiteSpace(rootNamespace))
        {
            AddNamespace(
                prefix: string.Empty,
                ns: rootNamespace);
        }

        if (!string.IsNullOrWhiteSpace(rootElement))
        {
            result = new XmlRootAttribute
            {
                ElementName = rootElement
            };

            if (!string.IsNullOrWhiteSpace(rootNamespace))
            {
                result.Namespace = rootNamespace;
            }
        }

        return result;
    }

    private void SetNamespaces()
    {
        var result = new XmlSerializerNamespaces();

        var resultingNamespaces = allNamespaces
            .ToArray().GroupBy(n => n.Namespace)
            .Select(g => g.OrderBy(n => string.IsNullOrWhiteSpace(n.Name)).First()).ToArray();

        foreach (var resultingNamespace in resultingNamespaces)
        {
            result.Add(
                prefix: resultingNamespace.Name,
                ns: resultingNamespace.Namespace);

            if (defaultNamespace is null
                && string.IsNullOrWhiteSpace(resultingNamespace.Name))
            {
                defaultNamespace = resultingNamespace.Namespace;
            }
        }

        namespaces = result;
    }

    #endregion Private Methods
}
