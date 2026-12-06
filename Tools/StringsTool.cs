using System.Collections.Generic;
using System.IO;
using System.Text;
using TPToolkitLib.Strings;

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
    }
}
