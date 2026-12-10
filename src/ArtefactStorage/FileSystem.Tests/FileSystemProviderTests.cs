using System.IO;
using System.Linq;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jobbr.ArtefactStorage.FileSystem.Tests
{
    [TestClass]
    public class FileSystemProviderTests
    {
        [TestCleanup]
        public void CleanupAfterEachTest()
        {
            if (Directory.Exists("container"))
            {
                Directory.Delete("container", true);
            }
        }

        [TestMethod]
        public void SaveFile_WithValidName_ContainerIsCreated()
        {
            var provider = GivenArtefactStorageProviderInCurrentPath();

            provider.Save("container", "test123.txt", new MemoryStream(500));

            Assert.IsTrue(Directory.Exists("container"));
        }

        [TestMethod]
        public void SaveFile_WithValidName_FileIsCreated()
        {
            var provider = GivenArtefactStorageProviderInCurrentPath();

            provider.Save("container", "test123.txt", new MemoryStream(500));

            Assert.IsTrue(File.Exists("container/test123.txt"));
        }

        [TestMethod]
        public void SaveFile_WithValidName_ContentIsSaved()
        {
            var provider = GivenArtefactStorageProviderInCurrentPath();

            provider.Save("container", "test123.txt", new MemoryStream(Encoding.UTF8.GetBytes("HelloWorld")));

            var fileContent = File.ReadAllText("container/test123.txt", Encoding.UTF8);
            Assert.AreEqual("HelloWorld", fileContent);
        }

        [TestMethod]
        public void SaveFile_WithExistingFile_FileIsOverwritten()
        {
            var provider = GivenArtefactStorageProviderInCurrentPath();

            provider.Save("container", "test123.txt", new MemoryStream(Encoding.UTF8.GetBytes("HelloWorld")));
            provider.Save("container", "test123.txt", new MemoryStream(Encoding.UTF8.GetBytes("NewValue")));

            var fileContent = File.ReadAllText("container/test123.txt", Encoding.UTF8);
            Assert.AreEqual("NewValue", fileContent);
        }

        [TestMethod]
        [DataRow("YYZ_-_Daily_Reports_(All)_2016-04-12_12-00-29-UTC.pdf")]
        [DataRow("file with spaces.txt")]
        [DataRow("Report (Copy).txt")]
        [DataRow("Prüfung_äöü.txt")]
        [DataRow("#1 & more.txt")]
        [DataRow("a+b.txt")]
        [DataRow("it's.txt")]
        [DataRow("100%.txt")]
        [DataRow("[brackets].txt")]
        [DataRow("{braces}.txt")]
        public void SaveFile_WithSpecialCharactersInName_FileCanBeListedAndLoaded(string fileName)
        {
            var provider = GivenArtefactStorageProviderInCurrentPath();

            provider.Save("container", fileName, new MemoryStream(Encoding.UTF8.GetBytes("HelloWorld")));

            var artefacts = provider.GetArtefacts("container");
            Assert.AreEqual(1, artefacts.Count);
            Assert.AreEqual(fileName, artefacts[0].FileName);

            var stream = provider.Load("container", fileName);
            Assert.IsNotNull(stream);

            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                Assert.AreEqual("HelloWorld", reader.ReadToEnd());
            }
        }

        [TestMethod]
        public void ExistingContainerWithFiles_GetArtefacts_ReturnsList()
        {
            GivenAContainerWithFourArbitraryFiles("container");
            var provider = GivenArtefactStorageProviderInCurrentPath();

            var artefacts = provider.GetArtefacts("container");

            Assert.IsNotNull(artefacts);
            Assert.AreEqual(4, artefacts.Count);
        }

        [TestMethod]
        public void ExistingContainerWithFiles_GetArtefacts_AllHaveFileName()
        {
            GivenAContainerWithFourArbitraryFiles("container");
            var provider = GivenArtefactStorageProviderInCurrentPath();

            var artefacts = provider.GetArtefacts("container");

            var itemsWithoutFileNames = artefacts.Where(a => string.IsNullOrWhiteSpace(a.FileName)).ToList();

            Assert.IsNotNull(artefacts);
            Assert.AreEqual(0, itemsWithoutFileNames.Count);
        }

        [TestMethod]
        public void ExistingContainerWithFiles_GetArtefacts_AllHaveFileSize()
        {
            GivenAContainerWithFourArbitraryFiles("container");
            var provider = GivenArtefactStorageProviderInCurrentPath();

            var artefacts = provider.GetArtefacts("container");

            var itemsWithoutFileSizes = artefacts.Where(a => a.Size == 0).ToList();

            Assert.IsNotNull(artefacts);
            Assert.AreEqual(0, itemsWithoutFileSizes.Count, "The following files did not supply their Size: " + string.Join(", ", itemsWithoutFileSizes.Select(a => a.FileName)));
        }

        [TestMethod]
        public void ExistingContainerWithFiles_GetArtefacts_AllHaveMimeType()
        {
            GivenAContainerWithFourArbitraryFiles("container");
            var provider = GivenArtefactStorageProviderInCurrentPath();

            var artefacts = provider.GetArtefacts("container");

            var itemsWithoutFileSizes = artefacts.Where(a => string.IsNullOrWhiteSpace(a.MimeType)).ToList();

            Assert.IsNotNull(artefacts);
            Assert.AreEqual(0, itemsWithoutFileSizes.Count, "The following files did not supply their MimeType: " + string.Join(", ", itemsWithoutFileSizes.Select(a => a.FileName)));
        }

        [TestMethod]
        public void ExistingContainerWithFiles_GetStream_StreamContainsData()
        {
            GivenAContainerWithFourArbitraryFiles("container");
            var provider = GivenArtefactStorageProviderInCurrentPath();

            var artefacts = provider.GetArtefacts("container");

            foreach (var jobbrArtefact in artefacts)
            {
                using (var stream = provider.Load("container", jobbrArtefact.FileName))
                {
                    Assert.IsNotNull(stream);
                    Assert.IsTrue(stream.Length > 0);
                }
            }
        }

        [TestMethod]
        public void ExistingContainerWithFiles_GetStreamOfNonExistentFile_ReturnsNull()
        {
            GivenAContainerWithFourArbitraryFiles("container");
            var provider = GivenArtefactStorageProviderInCurrentPath();

            provider.GetArtefacts("container");

            var stream = provider.Load("container", "blupp.pdf");
            Assert.IsNull(stream);
        }

        [TestMethod]
        public void NoContainer_GetStream_ReturnsNull()
        {
            var provider = GivenArtefactStorageProviderInCurrentPath();

            var stream = provider.Load("blabla", "blupp.pdf");
            Assert.IsNull(stream);
        }

        private static FileSystemArtefactsStorageProvider GivenArtefactStorageProviderInCurrentPath()
        {
            return new FileSystemArtefactsStorageProvider(new() { DataDirectory = Directory.GetCurrentDirectory() });
        }

        private static void GivenAContainerWithFourArbitraryFiles(string container)
        {
            Directory.CreateDirectory(container);
            File.WriteAllText(Path.Join(container, "file1.txt"), "Hello1");
            File.WriteAllText(Path.Join(container, "file2.doc"), "some bites");
            File.WriteAllText(Path.Join(container, "file3.log"), "Debug[] blablalb");
            File.WriteAllText(Path.Join(container, "file4.pdf"), "some bites");
        }
    }
}
