namespace LazyDataWriter.Soap;

/// <summary>
/// The body of a SOAP envelope, holding the serialized content.
/// </summary>
/// <typeparam name="T">The type of the content.</typeparam>
public class Body<T>
{
    #region Public Properties

    /// <summary>
    /// Gets or sets the content of the SOAP body.
    /// </summary>
    public T? Content { get; set; }

    #endregion Public Properties
}
