using System.Xml.Serialization;

namespace LazyDataWriter.Soap;

/// <summary>
/// A SOAP 1.1 envelope with an empty header and a body holding the content.
/// </summary>
/// <typeparam name="T">The type of the content in the body.</typeparam>
[XmlRoot(ElementName = RootElementName, Namespace = SoapEnvelopeNs)]
public class Envelope<T>
{
    #region Public Fields

    /// <summary>
    /// The name of the root element of a SOAP envelope.
    /// </summary>
    public const string RootElementName = "Envelope";

    /// <summary>
    /// The XML namespace of SOAP 1.1 envelopes.
    /// </summary>
    public const string SoapEnvelopeNs = "http://schemas.xmlsoap.org/soap/envelope/";

    #endregion Public Fields

    #region Public Properties

    /// <summary>
    /// Gets or sets the body of the envelope.
    /// </summary>
    [XmlElement("Body", Namespace = SoapEnvelopeNs, Order = 2)]
    public Body<T>? Body { get; set; }

    /// <summary>
    /// Gets or sets the header of the envelope.
    /// </summary>
    [XmlElement("Header", Namespace = SoapEnvelopeNs, Order = 1)]
    public Header Header { get; set; } = new();

    #endregion Public Properties
}
