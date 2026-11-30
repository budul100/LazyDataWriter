using System.IO;
using System.Text;

namespace LazyDataWriter.Writers;

internal sealed class DefinedEncodingWriter(Encoding? encoding = default)
    : StringWriter
{

    #region Public Properties

    public override Encoding Encoding { get; } = encoding ?? Encoding.UTF8;

    #endregion Public Properties
}
