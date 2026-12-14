using Asalapanlas.DuplicateFinder.Infrastructure.Services;
using Asalapanlas.DuplicateFinder.Shared.Models;

namespace Asalapanlas.DuplicateFinder.Tests;

public sealed class JsonReportServiceTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dfreport-" + Guid.NewGuid().ToString("N"));
    private readonly JsonReportService _service = new();

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void BuildFileName_UsesConsoleTimestampFormat()
    {
        var name = _service.BuildFileName(new DateTime(2026, 12, 11, 9, 5, 7, 42));

        Assert.Equal("duplicate-scan_20261211_090507_042.json", name);
    }

    [Fact]
    public async Task SaveToFileAsync_ThenLoadAsync_RoundTripsResult()
    {
        var path = Path.Combine(_folder, "report.json");
        var result = SampleResult();

        await _service.SaveToFileAsync(result, path, CancellationToken.None);
        var loaded = await _service.LoadAsync(path, CancellationToken.None);

        Assert.Equal(result.Summary, loaded.Summary);
        Assert.Single(loaded.DuplicateNames);
        Assert.Equal("photo", loaded.DuplicateNames[0].FileName);
        Assert.Equal(2, loaded.DuplicateNames[0].Files.Count);
    }

    [Fact]
    public async Task LoadAsync_ThrowsInvalidDataException_ForMalformedJson()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "broken.json");
        await File.WriteAllTextAsync(path, "{ not json");

        await Assert.ThrowsAsync<InvalidDataException>(() => _service.LoadAsync(path, CancellationToken.None));
    }

    [Fact]
    public async Task LoadAsync_ThrowsInvalidDataException_WhenRequiredSectionIsMissing()
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "partial.json");
        await File.WriteAllTextAsync(path, "{\"summary\": null}");

        await Assert.ThrowsAsync<InvalidDataException>(() => _service.LoadAsync(path, CancellationToken.None));
    }

    [Fact]
    public void Headline_UsesExactMatchesOnly()
    {
        var summary = new ScanSummary(
            TotalFiles: 10,
            TotalDuplicateByName: 5,
            TotalDuplicateBySize: 7,
            TotalDuplicateExact: 2,
            TotalDuplicateGroupsByName: 3,
            TotalDuplicateGroupsBySize: 4,
            TotalDuplicateGroupsExact: 1);

        Assert.Equal(1, summary.HeadlineGroups);
        Assert.Equal(2, summary.HeadlineExtraCopies);
    }

    private static ScanResult SampleResult()
    {
        var files = new List<FileInfoModel>
        {
            new() { FullName = "photo.jpg", Location = @"C:\a\photo.jpg", Size = 10, FileType = "jpg" },
            new() { FullName = "photo.jpg", Location = @"C:\b\photo.jpg", Size = 10, FileType = "jpg" }
        };

        return new ScanResult(
            new ScanSummary(
                TotalFiles: 2,
                TotalDuplicateByName: 1,
                TotalDuplicateBySize: 1,
                TotalDuplicateExact: 1,
                TotalDuplicateGroupsByName: 1,
                TotalDuplicateGroupsBySize: 1,
                TotalDuplicateGroupsExact: 1),
            [new DuplicateNameGroup("photo", files)],
            [new DuplicateSizeGroup(10, files)],
            [new DuplicateExactGroup("abc", files)],
            []);
    }
}