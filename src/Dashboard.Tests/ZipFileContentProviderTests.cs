using System.IO;
using System.IO.Compression;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

namespace Jobbr.Dashboard.Tests
{
    [TestClass]
    public class ZipFileContentProviderTests
    {
        [TestMethod]
        public void ZipFileContentProvider_IndexAtRoot_HasIndex()
        {
            // Arrange
            using var zip = CreateZip("index.html", "assets/app.js");

            // Act
            var provider = new ZipFileContentProvider(zip);

            // Assert
            provider.HasIndex.ShouldBeTrue();
        }

        [TestMethod]
        public void ZipFileContentProvider_IndexInSubdirectory_HasNoIndex()
        {
            // Arrange
            using var zip = CreateZip("dist/index.html", "dist/assets/app.js");

            // Act
            var provider = new ZipFileContentProvider(zip);

            // Assert
            provider.HasIndex.ShouldBeFalse();
            provider.GetFileInfo("/").Exists.ShouldBeFalse();
        }

        private static MemoryStream CreateZip(params string[] entries)
        {
            var stream = new MemoryStream();

            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var entry in entries)
                {
                    using var writer = new StreamWriter(archive.CreateEntry(entry).Open());
                    writer.Write(entry);
                }
            }

            stream.Position = 0;

            return stream;
        }
    }
}
