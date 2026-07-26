using Nirengi.Core.Entities;
using Nirengi.Core.Hashing;

namespace Nirengi.UnitTests.Entities;

public class DataRecordTests
{
    [Fact]
    public void ApplyIncoming_AyniHash_IcerigiDegistirmez_FalseDoner()
    {
        var hash = ContentHasher.Compute("payload-v1");
        var record = DataRecord.Create(
            datasetId: Guid.NewGuid(),
            externalId: "ext-1",
            title: "Eski başlık",
            payloadJson: "payload-v1",
            contentHash: hash);

        var firstSeen = record.FirstSeenAt;

        var changed = record.ApplyIncoming(
            title: "Eski başlık",
            payloadJson: "payload-v1",
            contentHash: hash,
            summary: null,
            category: null,
            occurredAt: null,
            neighborhoodId: null,
            latitude: null,
            longitude: null);

        Assert.False(changed);
        Assert.Equal("Eski başlık", record.Title);
        Assert.Equal(firstSeen, record.FirstSeenAt);
        Assert.True(record.LastSeenAt >= firstSeen);
    }

    [Fact]
    public void ApplyIncoming_FarkliHash_IcerigiGunceller_TrueDoner()
    {
        var oldHash = ContentHasher.Compute("payload-v1");
        var newHash = ContentHasher.Compute("payload-v2");
        var record = DataRecord.Create(
            datasetId: Guid.NewGuid(),
            externalId: "ext-1",
            title: "Eski",
            payloadJson: "payload-v1",
            contentHash: oldHash);

        var changed = record.ApplyIncoming(
            title: "Yeni",
            payloadJson: "payload-v2",
            contentHash: newHash,
            summary: "özet",
            category: "egitim",
            occurredAt: DateTimeOffset.Parse("2026-01-15T00:00:00Z"),
            neighborhoodId: null,
            latitude: 41.2,
            longitude: 28.7);

        Assert.True(changed);
        Assert.Equal("Yeni", record.Title);
        Assert.Equal("payload-v2", record.PayloadJson);
        Assert.Equal(newHash, record.ContentHash);
        Assert.Equal("özet", record.Summary);
        Assert.Equal(41.2, record.Latitude);
    }

    [Fact]
    public void Create_BosExternalId_Firlatir()
    {
        Assert.Throws<ArgumentException>(() =>
            DataRecord.Create(Guid.NewGuid(), "  ", "başlık", "{}", "abc"));
    }
}
