using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Jobbr.ComponentModel.ArtefactStorage;
using Jobbr.ComponentModel.ArtefactStorage.Model;

namespace Jobbr.Server.Storage
{
    /// <summary>
    /// In-memory artifact storage. Intended for backup use.
    /// </summary>
    public class InMemoryArtefactsStorage : IArtefactsStorageProvider
    {
        private const string DefaultMimeType = "application/octet-stream";

        private static readonly IReadOnlyDictionary<string, string> MimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".csv", "text/csv" },
            { ".gif", "image/gif" },
            { ".htm", "text/html" },
            { ".html", "text/html" },
            { ".jpeg", "image/jpeg" },
            { ".jpg", "image/jpeg" },
            { ".json", "application/json" },
            { ".log", "text/plain" },
            { ".pdf", "application/pdf" },
            { ".png", "image/png" },
            { ".svg", "image/svg+xml" },
            { ".txt", "text/plain" },
            { ".xls", "application/vnd.ms-excel" },
            { ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" },
            { ".xml", "application/xml" },
            { ".zip", "application/zip" },
        };

        // Job runs save artefacts while the web API lists and loads them, so every access goes through this lock.
        private readonly object _sync = new();
        private readonly Dictionary<string, List<InMemoryFile>> _files = new();

        /// <summary>
        /// Save artifact.
        /// </summary>
        /// <param name="container">Container name.</param>
        /// <param name="fileName">File name.</param>
        /// <param name="content">Artifact content to save.</param>
        public void Save(string container, string fileName, Stream content)
        {
            using var memoryStream = new MemoryStream();

            content.CopyTo(memoryStream);

            var item = new InMemoryFile
            {
                Name = fileName,
                Data = memoryStream.ToArray()
            };

            lock (_sync)
            {
                if (_files.TryGetValue(container, out var list) == false)
                {
                    list = new List<InMemoryFile>();
                    _files.Add(container, list);
                }

                // Same behavior as a file system: saving a name again overwrites the earlier file.
                list.RemoveAll(p => string.Equals(p.Name, fileName, StringComparison.OrdinalIgnoreCase));
                list.Add(item);
            }
        }

        /// <summary>
        /// Load artifact.
        /// </summary>
        /// <param name="container">Container name.</param>
        /// <param name="fileName">File name.</param>
        /// <returns>Artifact as a stream.</returns>
        /// <exception cref="FileNotFoundException">File not found.</exception>
        public Stream Load(string container, string fileName)
        {
            InMemoryFile file;

            lock (_sync)
            {
                file = GetFilesFromContainer(container).FirstOrDefault(p => string.Equals(p.Name, fileName, StringComparison.OrdinalIgnoreCase));
            }

            if (file == null)
            {
                throw new FileNotFoundException($"File {fileName} not found");
            }

            return new MemoryStream(file.Data, false);
        }

        /// <summary>
        /// Get all container artifacts.
        /// </summary>
        /// <param name="container">Container name.</param>
        /// <returns>List of artifacts.</returns>
        public List<JobbrArtefact> GetArtefacts(string container)
        {
            lock (_sync)
            {
                return GetFilesFromContainer(container)
                    .Select(s => new JobbrArtefact
                    {
                        FileName = s.Name,
                        Size = s.Data.LongLength,
                        MimeType = GetMimeType(s.Name),
                    })
                    .ToList();
            }
        }

        private static string GetMimeType(string fileName)
        {
            var extension = Path.GetExtension(fileName);

            return extension != null && MimeTypes.TryGetValue(extension, out var mimeType) ? mimeType : DefaultMimeType;
        }

        private List<InMemoryFile> GetFilesFromContainer(string container)
        {
            if (_files.TryGetValue(container, out var files) == false)
            {
                throw new ArgumentException("Container not found");
            }

            return files;
        }

        private class InMemoryFile
        {
            public string Name { get; init; }

            public byte[] Data { get; init; }
        }
    }
}
