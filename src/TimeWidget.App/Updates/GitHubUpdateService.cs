using System.Buffers;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using TimeWidget.App.Persistence;
using TimeWidget.Core.Updates;

namespace TimeWidget.App.Updates;

internal sealed class GitHubUpdateService
{
    private const long MaximumInstallerBytes = 250L * 1024 * 1024;
    private static readonly Uri LatestReleaseUri = new(
        "https://api.github.com/repos/druid628/time-beacon/releases/latest");
    private static readonly HttpClient Client = CreateClient();

    public static ReleaseVersion CurrentVersion
    {
        get
        {
            var assemblyVersion = Assembly.GetEntryAssembly()?.GetName().Version;
            return new ReleaseVersion(
                Math.Max(0, assemblyVersion?.Major ?? 0),
                Math.Max(0, assemblyVersion?.Minor ?? 0),
                Math.Max(0, assemblyVersion?.Build ?? 0));
        }
    }

    public async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken)
    {
        using var response = await Client.GetAsync(
            LatestReleaseUri,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var release = await JsonSerializer.DeserializeAsync(
            responseStream,
            UpdateJsonContext.Default.GitHubReleaseResponse,
            cancellationToken);

        if (release is null ||
            release.Draft ||
            release.Prerelease ||
            !ReleaseVersion.TryParse(release.TagName, out var availableVersion) ||
            availableVersion.CompareTo(CurrentVersion) <= 0)
        {
            return UpdateCheckResult.UpToDate;
        }

        var expectedName = $"TimeBeacon-{availableVersion}-win-x64-setup.exe";
        var matchingAssets = release.Assets
            .Where(candidate =>
                string.Equals(candidate.Name, expectedName, StringComparison.Ordinal) &&
                string.Equals(candidate.State, "uploaded", StringComparison.Ordinal))
            .Take(2)
            .ToArray();
        var asset = matchingAssets.Length == 1 ? matchingAssets[0] : null;

        if (asset is null ||
            asset.Size is <= 0 or > MaximumInstallerBytes ||
            !TryGetTrustedUri(release.HtmlUrl, "github.com", out var releasePage) ||
            !TryGetTrustedUri(asset.BrowserDownloadUrl, "github.com", out var downloadUri) ||
            !TryNormalizeDigest(asset.Digest, out var digest))
        {
            throw new InvalidDataException(
                "The latest TimeBeacon release does not contain a verifiable Windows x64 installer.");
        }

        return UpdateCheckResult.Available(new UpdateRelease(
            availableVersion,
            releasePage,
            downloadUri,
            expectedName,
            asset.Size,
            digest));
    }

    public async Task<string> DownloadInstallerAsync(
        UpdateRelease release,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        var updateDirectory = Path.Combine(ProductDataPaths.CurrentDirectory, "updates");
        Directory.CreateDirectory(updateDirectory);
        var finalPath = Path.Combine(updateDirectory, release.InstallerFileName);
        var temporaryPath = finalPath + ".download";
        DeleteOldDownloads(updateDirectory, finalPath, temporaryPath);

        if (File.Exists(finalPath) &&
            await HasExpectedDigestAsync(finalPath, release.Sha256Digest, cancellationToken))
        {
            progress?.Report(1);
            return finalPath;
        }

        File.Delete(temporaryPath);
        try
        {
            using var response = await Client.GetAsync(
                release.InstallerDownload,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();

            if (response.Content.Headers.ContentLength is long contentLength &&
                contentLength != release.InstallerSize)
            {
                throw new InvalidDataException("The downloaded installer size did not match the release metadata.");
            }

            await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
            await using var destination = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.WriteThrough);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = ArrayPool<byte>.Shared.Rent(81920);
            long totalBytes = 0;

            try
            {
                while (true)
                {
                    var bytesRead = await source.ReadAsync(buffer, cancellationToken);
                    if (bytesRead == 0)
                    {
                        break;
                    }

                    totalBytes += bytesRead;
                    if (totalBytes > release.InstallerSize || totalBytes > MaximumInstallerBytes)
                    {
                        throw new InvalidDataException("The downloaded installer was larger than expected.");
                    }

                    hash.AppendData(buffer, 0, bytesRead);
                    await destination.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                    progress?.Report((double)totalBytes / release.InstallerSize);
                }
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }

            await destination.FlushAsync(cancellationToken);
            if (totalBytes != release.InstallerSize ||
                !string.Equals(
                    Convert.ToHexString(hash.GetHashAndReset()),
                    release.Sha256Digest,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("The downloaded installer failed its SHA-256 verification.");
            }

            File.Move(temporaryPath, finalPath, overwrite: true);
            progress?.Report(1);
            return finalPath;
        }
        catch
        {
            File.Delete(temporaryPath);
            throw;
        }
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(5)
        };
        client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        client.DefaultRequestHeaders.UserAgent.ParseAdd("TimeBeacon-Updater");
        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        return client;
    }

    private static bool TryGetTrustedUri(string value, string expectedHost, out Uri uri)
    {
        if (Uri.TryCreate(value, UriKind.Absolute, out var parsed) &&
            parsed.Scheme == Uri.UriSchemeHttps &&
            string.Equals(parsed.Host, expectedHost, StringComparison.OrdinalIgnoreCase))
        {
            uri = parsed;
            return true;
        }

        uri = null!;
        return false;
    }

    private static bool TryNormalizeDigest(string? value, out string digest)
    {
        const string prefix = "sha256:";
        if (value is not null && value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            var candidate = value[prefix.Length..];
            if (candidate.Length == 64 && candidate.All(Uri.IsHexDigit))
            {
                digest = candidate.ToUpper(CultureInfo.InvariantCulture);
                return true;
            }
        }

        digest = string.Empty;
        return false;
    }

    private static async Task<bool> HasExpectedDigestAsync(
        string path,
        string expectedDigest,
        CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        var digest = await SHA256.HashDataAsync(stream, cancellationToken);
        return string.Equals(
            Convert.ToHexString(digest),
            expectedDigest,
            StringComparison.OrdinalIgnoreCase);
    }

    private static void DeleteOldDownloads(
        string updateDirectory,
        string currentInstallerPath,
        string currentTemporaryPath)
    {
        try
        {
            foreach (var path in Directory.EnumerateFiles(
                         updateDirectory,
                         "TimeBeacon-*-win-x64-setup.exe*",
                         SearchOption.TopDirectoryOnly))
            {
                if (!string.Equals(path, currentInstallerPath, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(path, currentTemporaryPath, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(path);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Old update caches are nonessential and can be retried during a later update.
        }
    }
}
