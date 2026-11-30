# LazyDataWriter

[![NuGet](https://img.shields.io/nuget/v/budul.LazyDataWriter.svg)](https://www.nuget.org/packages/budul.LazyDataWriter)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

File writer for simple data serialization. Serializes plain .NET objects to XML or to SOAP 1.1 envelopes, with optional root element, namespaces, encoding and without XML declaration.

## Installation

```
dotnet add package budul.LazyDataWriter
```

The package targets `net10.0`.

## Usage

### XML

```csharp
using LazyDataWriter;

var writer = new XmlWriter<Customer>();
string xml = writer.Write(customer);
```

Constructor variants:

```csharp
// Custom root element and root namespace
var writer = new XmlWriter<Customer>("customer", "http://example.org/customer");

// Root namespace only, the root element name comes from the type or its XmlRoot attribute
var writer = new XmlWriter<Customer>(rootNamespace: "http://example.org/customer");

// Without XML declaration (the output is indented in this mode)
var writer = new XmlWriter<Customer>(withoutXmlHeader: true);

// Encoding used in the XML declaration, UTF-8 by default
var writer = new XmlWriter<Customer>(encoding: Encoding.GetEncoding("ISO-8859-1"));
```

Additional namespace prefixes must be registered before the first call of `Write`:

```csharp
writer.AddNamespace("http://example.org/extra", "ex");
```

Code pages beyond UTF-8 and ISO-8859-1 (for example Windows-1252) require `CodePagesEncodingProvider` to be registered by the caller.

### SOAP

```csharp
var writer = new SoapWriter<TrafficNetworkImportRequest>();
string soap = writer.Write(request);
```

The content is wrapped in a SOAP 1.1 envelope (`soap` prefix) with an empty header and the content as body. `SoapWriter<T>` supports `withoutXmlHeader` and `AddNamespace` like `XmlWriter<T>`.

## Migration to 2.0.0

- The target frameworks `netstandard2.0` and `netstandard2.1` were dropped, the package targets `net10.0` only. Stay on 1.12.x for older runtimes.
- `AddNamespace` called after the first `Write` throws an `InvalidOperationException`. Before, the call was silently ignored.
- Serializers are cached and writers are safe to use from multiple threads.

## Build and test

Requires Visual Studio 2026 and the .NET 10 SDK (see `global.json`).

```
dotnet build
dotnet test
```

Tests use xUnit v3 on Microsoft.Testing.Platform.

## License

MIT, see [LICENSE](LICENSE).
