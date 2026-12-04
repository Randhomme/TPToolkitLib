using System.Collections.Generic;

namespace TPToolkitLib.Strings
{
    /// <summary>
    /// Links a game header file to a string dictionnary, containing the strings in the game header file
    /// </summary>
    public class GameHeaderStrings
    {
        public string GameHeaderFile { get; set; } = string.Empty;
        public Dictionary<string, string> Strings { get; } = [];
        public override string ToString() => GameHeaderFile;
    }
}
