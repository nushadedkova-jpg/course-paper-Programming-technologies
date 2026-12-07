using NexusKeeper.Core;
using NexusKeeper.Core.Services;
using Xunit;

namespace NexusKeeper.Tests;

public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Hash_ShouldNotContainPlainPassword_AndShouldVerify()
    {
        var hash = _hasher.Hash("secret123");

        Assert.DoesNotContain("secret123", hash);
        Assert.True(_hasher.Verify("secret123", hash));
    }

    [Fact]
    public void Verify_ShouldReturnFalse_ForWrongPassword() =>
        Assert.False(_hasher.Verify("wrong", _hasher.Hash("secret123")));

    [Fact]
    public void Hash_ShouldUseRandomSalt() =>
        Assert.NotEqual(_hasher.Hash("same"), _hasher.Hash("same"));

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("1.2.3.4")]
    [InlineData("abc.def.ghi")]
    public void Verify_ShouldReturnFalse_ForMalformedHash(string hash) =>
        Assert.False(_hasher.Verify("password", hash));
}

public class ReceiptStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "nk-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _source;

    public ReceiptStorageTests()
    {
        Directory.CreateDirectory(_root);
        _source = Path.Combine(_root, "source");
        Directory.CreateDirectory(_source);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private LocalReceiptStorage CreateStorage() => new(Path.Combine(_root, "store"));

    private string CreateFile(string name, int size)
    {
        var path = Path.Combine(_source, name);
        File.WriteAllBytes(path, new byte[size]);
        return path;
    }

    [Fact]
    public void Save_ShouldCopyFile_UnderGeneratedName()
    {
        var storage = CreateStorage();

        var stored = storage.Save(CreateFile("check.PDF", 100));

        Assert.EndsWith(".pdf", stored);
        Assert.True(File.Exists(storage.GetFullPath(stored)));
    }

    [Fact]
    public void Save_ShouldThrow_ForUnsupportedExtension()
    {
        var storage = CreateStorage();

        Assert.Throws<BusinessRuleException>(() => storage.Save(CreateFile("virus.exe", 10)));
    }

    [Fact]
    public void Save_ShouldThrow_WhenFileIsTooLarge()
    {
        var storage = CreateStorage();

        Assert.Throws<BusinessRuleException>(() =>
            storage.Save(CreateFile("big.png", (int)LocalReceiptStorage.MaxBytes + 1)));
    }

    [Fact]
    public void Save_ShouldThrow_WhenFileDoesNotExist()
    {
        var storage = CreateStorage();

        Assert.Throws<BusinessRuleException>(() => storage.Save(Path.Combine(_source, "nothing.jpg")));
    }

    [Fact]
    public void Delete_ShouldRemoveStoredFile()
    {
        var storage = CreateStorage();
        var stored = storage.Save(CreateFile("a.jpg", 10));

        storage.Delete(stored);

        Assert.False(File.Exists(storage.GetFullPath(stored)));
    }
}
