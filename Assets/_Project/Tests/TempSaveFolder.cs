using System;
using System.IO;

namespace Game.Tests
{
    /// <summary>A throwaway folder, so tests never touch the real save.</summary>
    public sealed class TempSaveFolder : IDisposable
    {
        public string Path { get; } =
            System.IO.Path.Combine(System.IO.Path.GetTempPath(), "BlastPartyTests-" + Guid.NewGuid().ToString("N"));

        public TempSaveFolder() => Directory.CreateDirectory(Path);

        public void Write(string fileName, string content) =>
            File.WriteAllText(System.IO.Path.Combine(Path, fileName), content);

        public void Dispose() => Directory.Delete(Path, true);
    }
}
