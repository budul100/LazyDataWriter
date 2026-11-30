using System;

namespace LazyDataWriter.Writers;

internal readonly record struct SerializerKey(
    Type WriterType,
    Type SerializeType,
    string? RootElement,
    string? RootNamespace,
    string? DefaultNamespace);
