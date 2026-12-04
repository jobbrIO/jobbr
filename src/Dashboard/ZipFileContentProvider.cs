using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace Jobbr.Dashboard;

/// <summary>
/// Serves the dashboard app from a zip archive.
/// The archive is extracted into memory once, because a <see cref="ZipArchive"/> can't be read from concurrent requests.
/// </summary>
internal sealed class ZipFileContentProvider : IFileProvider
{
    private const string FallbackFile = "/index.html";

    private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);
    private readonly HashSet<string> _directories = new(StringComparer.Ordinal) { "/" };
    private readonly DateTimeOffset _lastModified = DateTimeOffset.UtcNow;

    public ZipFileContentProvider(Stream stream)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

        foreach (var entry in archive.Entries)
        {
            var path = NormalizePath(entry.FullName);

            if (entry.FullName.EndsWith('/'))
            {
                AddDirectories(path);
                continue;
            }

            using var entryStream = entry.Open();
            using var memoryStream = new MemoryStream();
            entryStream.CopyTo(memoryStream);

            _files[path] = memoryStream.ToArray();
            AddDirectories(GetParent(path));
        }
    }

    public bool HasIndex => _files.ContainsKey(FallbackFile);

    public IFileInfo GetFileInfo(string subpath)
    {
        var path = NormalizePath(subpath);

        if (_files.TryGetValue(path, out var content))
        {
            return new InMemoryFileInfo(path, content, _lastModified);
        }

        // Unknown paths are routes of the single page app, so they get the app itself
        if (_files.TryGetValue(FallbackFile, out var fallback))
        {
            return new InMemoryFileInfo(FallbackFile, fallback, _lastModified);
        }

        return new NotFoundFileInfo(subpath);
    }

    public IDirectoryContents GetDirectoryContents(string subpath)
    {
        var path = NormalizePath(subpath);

        if (!_directories.Contains(path))
        {
            return NotFoundDirectoryContents.Singleton;
        }

        var files = _files
            .Where(f => GetParent(f.Key) == path)
            .Select(f => (IFileInfo)new InMemoryFileInfo(f.Key, f.Value, _lastModified));

        var directories = _directories
            .Where(d => d != "/" && GetParent(d) == path)
            .Select(d => (IFileInfo)new InMemoryDirectoryInfo(d, _lastModified));

        return new InMemoryDirectoryContents(directories.Concat(files).ToList());
    }

    public IChangeToken Watch(string filter)
    {
        return NullChangeToken.Singleton;
    }

    private static string NormalizePath(string path)
    {
        var trimmed = (path ?? string.Empty).Replace('\\', '/').Trim('/');

        return "/" + trimmed;
    }

    private static string GetParent(string path)
    {
        var index = path.LastIndexOf('/');

        return index <= 0 ? "/" : path[..index];
    }

    private void AddDirectories(string path)
    {
        while (_directories.Add(path))
        {
            path = GetParent(path);
        }
    }

    private sealed class InMemoryFileInfo : IFileInfo
    {
        private readonly byte[] _content;

        public InMemoryFileInfo(string path, byte[] content, DateTimeOffset lastModified)
        {
            _content = content;
            Name = Path.GetFileName(path);
            LastModified = lastModified;
        }

        public bool Exists => true;

        public long Length => _content.Length;

        public string PhysicalPath => null;

        public string Name { get; }

        public DateTimeOffset LastModified { get; }

        public bool IsDirectory => false;

        public Stream CreateReadStream()
        {
            return new MemoryStream(_content, writable: false);
        }
    }

    private sealed class InMemoryDirectoryInfo : IFileInfo
    {
        public InMemoryDirectoryInfo(string path, DateTimeOffset lastModified)
        {
            Name = Path.GetFileName(path);
            LastModified = lastModified;
        }

        public bool Exists => true;

        public long Length => -1;

        public string PhysicalPath => null;

        public string Name { get; }

        public DateTimeOffset LastModified { get; }

        public bool IsDirectory => true;

        public Stream CreateReadStream()
        {
            throw new InvalidOperationException("Cannot create a stream for a directory.");
        }
    }

    private sealed class InMemoryDirectoryContents : IDirectoryContents
    {
        private readonly IReadOnlyList<IFileInfo> _entries;

        public InMemoryDirectoryContents(IReadOnlyList<IFileInfo> entries)
        {
            _entries = entries;
        }

        public bool Exists => true;

        public IEnumerator<IFileInfo> GetEnumerator()
        {
            return _entries.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
