using System;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using Story.Model;
using Image = System.Drawing.Image;

namespace Story.Persistence
{
    public class ArchiveRepository : IDisposable
    {
        private ZipArchive? _archive;
        private readonly Dictionary<string, Image> _imageCache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        public StoryDefinition LoadStoryPackage(string zipFilePath)
        {
            DisposeCurrentArchive();

            FileStream fileStream = new FileStream(zipFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            _archive = new ZipArchive(fileStream, ZipArchiveMode.Read);

            var jsonEntry = _archive.GetEntry("story.json");
            if (jsonEntry == null)
                throw new FileNotFoundException("Pachetul ZIP nu conține fișierul principal 'story.json'.");

            StoryDefinition? story;
            using (StreamReader reader = new StreamReader(jsonEntry.Open()))
            {
                string jsonContent = reader.ReadToEnd();
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                story = JsonSerializer.Deserialize<StoryDefinition>(jsonContent, options);
            }

            if (story == null) throw new InvalidDataException("Fișierul JSON a generat un model nul.");

            PerformIntegrityValidations(story);
            return story;
        }

        public Image? RetrieveImageDetached(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath) || _archive == null) return null;

            string normalizedPath = relativePath.Replace("\\", "/");
            if (_imageCache.TryGetValue(normalizedPath, out Image? cachedImage)) return cachedImage;

            var entry = _archive.GetEntry(normalizedPath);
            if (entry == null) return null;

            using (Stream entryStream = entry.Open())
            {
                MemoryStream memoryStream = new MemoryStream();
                entryStream.CopyTo(memoryStream);
                memoryStream.Position = 0;

                Image img = Image.FromStream(memoryStream);
                _imageCache[normalizedPath] = img;
                return img;
            }
        }

        private void PerformIntegrityValidations(StoryDefinition story)
        {
            if (string.IsNullOrWhiteSpace(story.StartBlock))
                throw new Exception("Documentul nu specifică un StartBlock valid.");

            var allBlockIds = story.Blocks.Select(b => b.Id).ToList();
            if (!allBlockIds.Contains(story.StartBlock))
                throw new Exception($"Blocul de start '{story.StartBlock}' lipsește din blocurile declarate.");

            foreach (var prop in story.Properties)
            {
                if (prop.Min > prop.Initial || prop.Initial > prop.Max)
                    throw new Exception($"Proprietatea '{prop.Key}' are setări incompatibile (min <= initial <= max).");
            }
        }

        private void DisposeCurrentArchive()
        {
            foreach (var image in _imageCache.Values) image.Dispose();
            _imageCache.Clear();
            _archive?.Dispose();
        }

        public void Dispose() => DisposeCurrentArchive();
    }
}