using System.IO;
using System.Text;

namespace LazyDataWriter.Writers;

internal sealed class DefinedEncodingWriter
    : StringWriter
{
    #region Public Constructors

    public DefinedEncodingWriter(Encoding? encoding = default)
    {
        Encoding = encoding ?? Encoding.UTF8;
    }

    #endregion Public Constructors

    #region Public Properties

    public override Encoding Encoding { get; }

    #endregion Public Properties
}
