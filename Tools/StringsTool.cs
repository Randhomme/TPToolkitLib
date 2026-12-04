using System.Collections.Generic;
using System.IO;
using System.Text;
using TPToolkitLib.TPSettings;

namespace TPToolkitLib.Tools
{
    public static class StringsTool
    {
        public static Dictionary<string, string> LoadBaseStrings(string gameStringsEnglish)
        {
            return LoadBaseStrings_Private(gameStringsEnglish);
        }

        public static IList<TPGameHeaderStrings> LoadGameHeaderFiles(string directory, Dictionary<string, string> gameStrings)
        {
            IList<TPGameHeaderStrings> list = [];
            var files = Directory.GetFiles(directory, "*.h");
            for (int i = 0; i < files.Length; i++)
            {
                var file = files[i];
                list.Add(GetTPGameHeaderStringsFromHeaderFile(gameStrings, file));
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

        internal static TPGameHeaderStrings GetTPGameHeaderStringsFromHeaderFile(Dictionary<string, string> gameStrings, string file)
        {
            var tpghs = new TPGameHeaderStrings() { GameHeaderFile = Path.GetFileName(file) };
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
                    }
                }

            }
            return tpghs;
        }
    }
}
