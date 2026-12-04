using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Jobbr.ComponentModel.ArtefactStorage;
using Jobbr.Server.Storage;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

namespace Jobbr.Server.UnitTests.Storage
{
    [TestClass]
    public class InMemoryArtefactsStorageTests
    {
        private readonly IArtefactsStorageProvider _provider;

        public InMemoryArtefactsStorageTests()
        {
            _provider = new InMemoryArtefactsStorage();
        }

        [TestMethod]
        public void Save_EmptyStream_ShouldSaveAllByteArray()
        {
            // Arrange
            var container = "container";
            var fileName = "filename.zip";
            using var stream = new MemoryStream();

            // Act
            _provider.Save(container, fileName, stream);

            // Assert
            var artefacts = _provider.GetArtefacts(container);
            artefacts.Count.ShouldBe(1);
            artefacts.First().FileName.ShouldBe(fileName);
        }

        [TestMethod]
        public void Save_Stream_ShouldSaveAllByteArray()
        {
            // Arrange
            var container = "container";
            var fileName = "filename.zip";
            var content = "Some content placeholder";
            using var inputStream = new MemoryStream(Encoding.UTF8.GetBytes(content));

            // Act
            _provider.Save(container, fileName, inputStream);

            // Assert
            using var outputStream = _provider.Load(container, fileName) as MemoryStream;
            outputStream.ShouldNotBeNull();
            var bytes = outputStream.ToArray();
            bytes.Length.ShouldBe(content.Length);

            var outputString = Encoding.UTF8.GetString(bytes);
            outputString.ShouldBe(content);
        }

        [Ignore("Save() initiates that the complete stream is saved.\n" +
            "However, the passed stream may have already been read up to a certain point and was not reset which may lead to unwanted behavior.")]
        [TestMethod]
        public void Save_StreamWithOffset_ShouldSaveAllByteArray()
        {
            // Arrange
            var container = "container";
            var fileName = "filename.zip";
            var content = "Some content placeholder";
            using var inputStream = new MemoryStream(Encoding.UTF8.GetBytes(content));
            inputStream.Position += 5;

            // Act
            _provider.Save(container, fileName, inputStream);

            // Assert
            using var outputStream = _provider.Load(container, fileName) as MemoryStream;
            outputStream.ShouldNotBeNull();
            var bytes = outputStream.ToArray();
            bytes.Length.ShouldBe(content.Length);

            var outputString = Encoding.UTF8.GetString(bytes);
            outputString.ShouldBe(content);
        }

        [TestMethod]
        public void Save_ClosedStream_ShouldSaveAllByteArray()
        {
            // Arrange
            using var inputStream = new MemoryStream();
            inputStream.Close();

            // Act & Assert
            Should.Throw<ObjectDisposedException>(() => _provider.Save("container", "filename.zip", inputStream));
        }

        [TestMethod]
        public void GetArtefacts_WithMultipleContainers_ShouldReturnListOfContainerArtefacts()
        {
            // Arrange
            var container = "container";
            var fileName = "filename.zip";
            using var stream = new MemoryStream();
            _provider.Save(container, fileName, stream);
            _provider.Save("another-container", "another-filename.zip", stream);

            // Act
            var result = _provider.GetArtefacts(container);

            // Assert
            result.ShouldNotBeNull();
            result.Count.ShouldBe(1);
            result.ShouldContain(file => file.FileName == fileName);
        }

        [TestMethod]
        public void GetArtefacts_MissingContainer_ShouldThrow()
        {
            // Act & Assert
            Should.Throw<ArgumentException>(() => _provider.GetArtefacts("container"), "Container not found");
        }

        [TestMethod]
        public void Load_ExistingFile_ShouldReturnStream()
        {
            // Arrange
            var container = "container";
            var fileName = "filename.zip";
            var content = "Some content placeholder";
            using var inputStream = new MemoryStream(Encoding.UTF8.GetBytes(content));
            _provider.Save(container, fileName, inputStream);

            // Act
            using var result = _provider.Load(container, fileName);

            // Assert
            result.ShouldBeOfType<MemoryStream>();
            var outputContent = Encoding.UTF8.GetString(((MemoryStream)result).ToArray());
            outputContent.ShouldBe(content);
        }

        [TestMethod]
        public void Load_MissingFile_ShouldThrow()
        {
            // Arrange
            var container = "container";
            var fileName = "filename.zip";
            using var stream = new MemoryStream();
            _provider.Save(container, "another-filename.zip", stream);

            // Act & Assert
            Should.Throw<FileNotFoundException>(() => _provider.Load(container, fileName), $"File {fileName} not found");
        }

        [TestMethod]
        public void GetArtefacts_ShouldReturnSizeAndMimeType()
        {
            // Arrange
            var content = Encoding.UTF8.GetBytes("{ \"key\": 1 }");
            using var stream = new MemoryStream(content);
            _provider.Save("container", "result.json", stream);

            // Act
            var artefact = _provider.GetArtefacts("container").Single();

            // Assert
            artefact.Size.ShouldBe(content.Length);
            artefact.MimeType.ShouldBe("application/json");
        }

        [TestMethod]
        public void GetArtefacts_UnknownExtension_ShouldReturnOctetStream()
        {
            // Arrange
            using var stream = new MemoryStream();
            _provider.Save("container", "result.unknown", stream);

            // Act
            var artefact = _provider.GetArtefacts("container").Single();

            // Assert
            artefact.MimeType.ShouldBe("application/octet-stream");
        }

        [TestMethod]
        public void Save_SameFileNameTwice_ShouldOverwrite()
        {
            // Arrange
            using var first = new MemoryStream(Encoding.UTF8.GetBytes("first"));
            using var second = new MemoryStream(Encoding.UTF8.GetBytes("second"));
            _provider.Save("container", "file.txt", first);

            // Act
            _provider.Save("container", "file.txt", second);

            // Assert
            _provider.GetArtefacts("container").Count.ShouldBe(1);
            using var reader = new StreamReader(_provider.Load("container", "file.txt"));
            reader.ReadToEnd().ShouldBe("second");
        }

        [TestMethod]
        public void Save_ConcurrentSaves_ShouldKeepAllFiles()
        {
            // Act
            Parallel.For(0, 1000, i =>
            {
                using var stream = new MemoryStream(Encoding.UTF8.GetBytes(i.ToString()));
                _provider.Save($"container-{i % 10}", $"file-{i}.txt", stream);
                _provider.GetArtefacts($"container-{i % 10}");
            });

            // Assert
            Enumerable.Range(0, 10).Sum(i => _provider.GetArtefacts($"container-{i}").Count).ShouldBe(1000);
        }
    }
}
