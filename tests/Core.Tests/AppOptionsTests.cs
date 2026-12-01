using Core.Configuration;

namespace Core.Tests;

public class AppOptionsTests
{
    [Fact]
    public void ResolveFullPath_Relative_IsUnderBaseDirectory_AndCreatesIt()
    {
        string baseDir = Path.Combine(Path.GetTempPath(), $"crossapp-opt-{Guid.NewGuid():N}");
        try
        {
            var storage = new StorageOptions { DataPath = Path.Combine("data", "store"), FileName = "items.json" };

            string full = storage.ResolveFullPath(baseDir);

            Assert.Equal(Path.Combine(Path.GetFullPath(baseDir), "data", "store", "items.json"), full);
            Assert.True(Directory.Exists(Path.GetDirectoryName(full)));
        }
        finally
        {
            Directory.Delete(baseDir, recursive: true);
        }
    }

    [Fact]
    public void ResolveFullPath_Absolute_IgnoresBaseDirectory()
    {
        string root = Path.Combine(Path.GetTempPath(), $"crossapp-abs-{Guid.NewGuid():N}");
        try
        {
            var storage = new StorageOptions { DataPath = root };

            Assert.Equal(Path.Combine(root, "items.json"), storage.ResolveFullPath("будь-який-каталог"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
