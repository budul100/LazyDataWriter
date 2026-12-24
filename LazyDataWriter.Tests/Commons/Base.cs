using System;
using System.Linq;
using System.Xml.Linq;
using LazyDataWriter.Tests.Models;

namespace LazyDataWriter.Tests.Commons;

public abstract class Base
{
    #region Protected Methods

    protected static string GetChildValue(XElement parent, string localName)
    {
        var result = parent.Elements()
            .Single(e => e.Name.LocalName == localName).Value;

        return result;
    }

    protected static SubTestClass GetSubTestClass()
    {
        return new SubTestClass
        {
            BoolProperty = true,
            DateTimeProperty = new DateTime(2020, 5, 17, 13, 45, 30),
            IntegerProperty = 12345,
            StringProperty = "Lorem ipsum",
        };
    }

    protected static TestClass GetTestClass()
    {
        return new TestClass
        {
            BoolProperty = true,
            DateTimeProperty = new DateTime(2020, 5, 17, 13, 45, 30),
            IntegerProperty = 12345,
            StringProperty = "Lorem ipsum",
            SubTestClass = GetSubTestClass()
        };
    }

    #endregion Protected Methods
}
