using WhatTheFact.Data;

namespace WhatTheFact.Tests;

public sealed class MediaStoreTests
{
    [Fact]
    public void UrlFor_points_at_the_media_endpoint()
    {
        var id = Guid.Parse("0ab97550-8965-47dd-a676-3bec7cb784da");
        Assert.Equal("/api/media/0ab97550-8965-47dd-a676-3bec7cb784da", MediaStore.UrlFor(id));
        Assert.Null(MediaStore.UrlFor(null));
    }

    [Fact]
    public void HashOf_is_lowercase_sha256_hex()
    {
        // SHA-256 of "abc"
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", MediaStore.HashOf("abc"u8.ToArray()));
    }
}
