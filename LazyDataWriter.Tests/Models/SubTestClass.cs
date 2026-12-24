using System;
using System.Xml.Serialization;

namespace LazyDataWriter.Tests.Models;

[XmlRoot(ElementName = "SubTestClass")]
[XmlType(Namespace = "http://www.subtest.de")]
public class SubTestClass
{
    #region Public Properties

    public bool BoolProperty { get; set; }

    public DateTime DateTimeProperty { get; set; }

    public int IntegerProperty { get; set; }

    public string? StringProperty { get; set; }

    #endregion Public Properties
}
