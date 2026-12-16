using System.Collections.Generic;

namespace TPToolkitLib.Strings
{
    /// <summary>
    /// Links a game header file to a string dictionnary, containing the strings in the game header file
    /// </summary>
    public class GameHeaderStrings
    {
        public string GameHeaderFileName { get; set; } = string.Empty;
        public Dictionary<string, string?> Strings { get; } = []; // Key is the real string, Value is the translated string. Value is null when the Key is not translated.
        public override string ToString() => GameHeaderFileName;
    }
}
