using System;
using System.IO;
using UnityEngine;

namespace Yawa.Bazaar
{
    /// <summary>Kaydı tek dosyada tutar. Depolama hatası oyunu durdurmaz, loga yazılır.</summary>
    public sealed class SaveFile
    {
        private readonly string path;

        public SaveFile(string path) => this.path = path;

        public string? Read()
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogException(problem);
                return null;
            }
        }

        public void Write(string text)
        {
            // Önce yan dosyaya yazılır: yazarken kapanan telefon eski kaydı bozmasın.
            string draft = path + ".yeni";
            try
            {
                File.WriteAllText(draft, text);
                if (File.Exists(path))
                {
                    File.Replace(draft, path, null);
                }
                else
                {
                    File.Move(draft, path);
                }
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogException(problem);
            }
        }
    }
}
