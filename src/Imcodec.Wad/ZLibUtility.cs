/*
BSD 3-Clause License

Copyright (c) 2024, Jooty

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are met:

1. Redistributions of source code must retain the above copyright notice, this
   list of conditions and the following disclaimer.

2. Redistributions in binary form must reproduce the above copyright notice,
   this list of conditions and the following disclaimer in the documentation
   and/or other materials provided with the distribution.

3. Neither the name of the copyright holder nor the names of its
   contributors may be used to endorse or promote products derived from
   this software without specific prior written permission.
*/

using System.IO.Compression;

namespace Imcodec.Wad;

public static class ZLibUtility {

    /// <summary>
    /// Decompresses a span of compressed data using the Zlib Inflate algorithm.
    /// </summary>
    /// <param name="compressedData">The compressed data.</param>
    /// <param name="expectedSize">The expected size of the decompressed data.</param>
    /// <returns>The decompressed data as a Memory.</returns>
    /// <exception cref="InvalidDataException">The stream did not inflate to exactly <paramref name="expectedSize"/> bytes.</exception>
    public static Memory<byte> Inflate(Memory<byte> compressedData, int expectedSize) {
        using var compressedStream = new MemoryStream(compressedData.ToArray(), writable: false);
        using var zLibStream = new ZLibStream(compressedStream, CompressionMode.Decompress);

        var buffer = new byte[expectedSize];
        var total = zLibStream.ReadAtLeast(buffer, expectedSize, throwOnEndOfStream: false);
        if (total != expectedSize || zLibStream.ReadByte() != -1) {
            throw new InvalidDataException("Decompressed data size does not match the expected size.");
        }

        return new Memory<byte>(buffer);
    }

    /// <summary>
    /// Decompresses a span of compressed data using the Zlib Inflate algorithm asynchronously.
    /// </summary>
    /// <param name="compressedData">The compressed data.</param>
    /// <param name="expectedSize">The expected size of the decompressed data.</param>
    /// <returns>The decompressed data as a Memory.</returns>
    /// <exception cref="InvalidDataException">The stream did not inflate to exactly <paramref name="expectedSize"/> bytes.</exception>
    public static async Task<Memory<byte>> InflateAsync(Memory<byte> compressedData, int expectedSize) {
        using var compressedStream = new MemoryStream(compressedData.ToArray(), writable: false);
        await using var zLibStream = new ZLibStream(compressedStream, CompressionMode.Decompress);

        var buffer = new byte[expectedSize];
        var total = await zLibStream.ReadAtLeastAsync(buffer, expectedSize, throwOnEndOfStream: false);
        if (total != expectedSize || await zLibStream.ReadAsync(new byte[1]) != 0) {
            throw new InvalidDataException("Decompressed data size does not match the expected size.");
        }

        return new Memory<byte>(buffer);
    }

    /// <summary>
    /// Compresses a span of data using the Zlib Deflate algorithm.
    /// </summary>
    /// <param name="data">The data to compress.</param>
    /// <returns>The compressed data as a Memory.</returns>
    public static Memory<byte> Deflate(Memory<byte> data) {
        var outputStream = new MemoryStream();
        using (var zLibStream = new ZLibStream(outputStream, CompressionLevel.Optimal, leaveOpen: true)) {
            zLibStream.Write(data.Span);
        }

        return new Memory<byte>(outputStream.ToArray());
    }

    /// <summary>
    /// Compresses a span of data using the Zlib Deflate algorithm asynchronously.
    /// </summary>
    /// <param name="data">The data to compress.</param>
    /// <returns>The compressed data as a Memory.</returns>
    public static async Task<Memory<byte>> DeflateAsync(Memory<byte> data) {
        var outputStream = new MemoryStream();
        await using (var zLibStream = new ZLibStream(outputStream, CompressionLevel.Optimal, leaveOpen: true)) {
            await zLibStream.WriteAsync(data);
        }

        return new Memory<byte>(outputStream.ToArray());
    }

}
