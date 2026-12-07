using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TPToolkitLib.Strings;
using TPToolkitLib.Utils;

namespace TPToolkitLib.Tools
{
    public static class StringsTool
    {
        public static Dictionary<string, string> LoadBaseStrings(string gameStringsEnglish)
        {
            return LoadBaseStrings_Private(gameStringsEnglish);
        }

        public static IList<GameHeaderStrings> LoadGameHeaderFiles(string directory, Dictionary<string, string> gameStrings)
        {
            IList<GameHeaderStrings> list = [];
            var files = Directory.GetFiles(directory, "*.h");
            for (int i = 0; i < files.Length; i++)
            {
                var file = files[i];
                list.Add(GetTPGameHeaderStringsFromHeaderFile(gameStrings, file, true));
            }
            return list;
        }

        public static void ExportTranslationTxtFile(IEnumerable<GameHeaderStrings> gameHeaderStrings, string translationTxtFilePath)
        {
            WriteTranslationTxtFile(gameHeaderStrings, translationTxtFilePath);
        }

        public static void ExportGameHeaderFiles(IEnumerable<GameHeaderStrings> gameHeaderStrings, string gameHeaderFilesFolder)
        {
            WriteGameHeaderFiles(gameHeaderStrings, gameHeaderFilesFolder);
        }

        internal static GameHeaderStrings GetTPGameHeaderStringsFromHeaderFile(Dictionary<string, string> gameStrings, string file, bool includeUntranslatedStrings = false)
        {
            var tpghs = new GameHeaderStrings() { GameHeaderFileName = Path.GetFileNameWithoutExtension(file) };
            using (var reader = new StreamReader(File.OpenRead(file)))
            {
                while (!reader.EndOfStream)
                {
                    var line = reader.ReadLine();
                    if (line.StartsWith("#define"))
                    {
                        var key = line.Substring(8).Split(' ')[0]; // 8 is the length of "#define "
                        if (gameStrings.TryGetValue(key, out var valueString))
                        {
                            tpghs.Strings[key] = valueString;
                        }
                        else if (includeUntranslatedStrings)
                            tpghs.Strings[key] = null;
                    }
                }

            }
            return tpghs;
        }

        private static Dictionary<string, string> LoadBaseStrings_Private(string gameStringsEnglish)
        {
            var gameStrings = new Dictionary<string, string>();
            if (File.Exists(gameStringsEnglish))
            {
                using (var reader = new StreamReader(File.OpenRead(gameStringsEnglish), Encoding.GetEncoding("Windows-1252")))
                {
                    string key, value;
                    while ((key = reader.ReadLine()) != null)
                    {
                        if (string.IsNullOrEmpty(key) || key.StartsWith("\"") || key.EndsWith("\"") || key.StartsWith("//"))
                            continue;
                        if ((value = reader.ReadLine()) != null && (value = value.Trim('"')) != null)
                            gameStrings[key] = value;
                        else
                            gameStrings[key] = key;
                    }
                }
            }
            else
                throw new FileNotFoundException($"Game strings file '{gameStringsEnglish}' does not exist.");
            return gameStrings;
        }

        private static void WriteTranslationTxtFile(IEnumerable<GameHeaderStrings> gameHeaderStrings, string translationTxtFilePath)
        {
            var ordered = gameHeaderStrings.OrderBy((ghs) => ghs.GameHeaderFileName, new CustomComparer<string>(NaturalStringComparer.CompareNatural));
            using (var writer = new StreamWriter(File.Open(translationTxtFilePath, FileMode.Create), Encoding.GetEncoding("Windows-1252")))
            {
                foreach (var item in ordered)
                {
                    if (item.GameHeaderFileName.EndsWith("_GameStrings"))
                        writer.WriteLine($"// Section: {item.GameHeaderFileName.Substring(0, item.GameHeaderFileName.Length - 12)}");
                    else
                        writer.WriteLine($"// Section: {item.GameHeaderFileName}");
                    writer.WriteLine();
                    foreach (var kvp in item.Strings)
                    {
                        if (kvp.Value != null) // Empty strings work for a translated text
                        {
                            writer.WriteLine(kvp.Key);
                            writer.WriteLine($"\"{kvp.Value}\"");
                        }
                    }
					writer.WriteLine();
					writer.WriteLine();
                }
            }
        }

        private static void WriteGameHeaderFiles(IEnumerable<GameHeaderStrings> gameHeaderStrings, string gameHeaderFilesDirectory)
        {
            var ordered = gameHeaderStrings.OrderBy((ghs) => ghs.GameHeaderFileName, new CustomComparer<string>(NaturalStringComparer.CompareNatural));
            int keyCount = 48000;
            DeleteGameHeaderFiles(gameHeaderFilesDirectory);
            foreach (var item in ordered)
            {
                var nextKeyCount = keyCount + ((item.Strings.Count - 1) / 100 + 1) * 100;
                using (var writer = new StreamWriter(File.Open(Path.Combine(gameHeaderFilesDirectory, $"{item.GameHeaderFileName}.h"), FileMode.Create)))
                {
                    foreach (var kvp in item.Strings)
                    {
                        var spaceCount = 65 - kvp.Key.Length;
                        if (spaceCount < 4)
                            spaceCount = 4;
                        writer.Write($"#define {kvp.Key}");
                        for (int i = 0; i < spaceCount; i++)
                        {
                            writer.Write(' ');
                        }
                        writer.WriteLine(keyCount++);
                    }
                }
                keyCount = nextKeyCount;
            }
        }

        private static void DeleteGameHeaderFiles(string gameHeaderFilesFolder)
        {
            foreach (var file in Directory.GetFiles(gameHeaderFilesFolder, "*.h"))
            {
                File.Delete(file);
            }
        }
    }
}
