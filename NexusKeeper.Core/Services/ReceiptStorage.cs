namespace NexusKeeper.Core.Services;

public interface IReceiptStorage
{
    /// <summary>Копирует файл чека в хранилище и возвращает имя, под которым он сохранён.</summary>
    string Save(string sourcePath);
    void Delete(string storedName);
    string GetFullPath(string storedName);
}

/// <summary>Хранилище чеков в папке приложения. Допустимо: jpg, jpeg, png, pdf до 5 МБ.</summary>
public class LocalReceiptStorage : IReceiptStorage
{
    public const long MaxBytes = 5 * 1024 * 1024;
    public static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".pdf" };

    private readonly string _root;

    public LocalReceiptStorage(string root)
    {
        _root = root;
        Directory.CreateDirectory(_root);
    }

    public string Save(string sourcePath)
    {
        sourcePath = (sourcePath ?? string.Empty).Trim().Trim('"');
        if (!File.Exists(sourcePath))
            throw new BusinessRuleException("Файл не найден.");

        var extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            throw new BusinessRuleException("Допустимые форматы чека: jpg, jpeg, png, pdf.");

        if (new FileInfo(sourcePath).Length > MaxBytes)
            throw new BusinessRuleException("Размер файла не должен превышать 5 МБ.");

        // Имя в хранилище генерируем сами — исходное имя не влияет на путь
        var storedName = Guid.NewGuid().ToString("N") + extension;
        File.Copy(sourcePath, Path.Combine(_root, storedName));
        return storedName;
    }

    public void Delete(string storedName)
    {
        var path = GetFullPath(storedName);
        if (File.Exists(path)) File.Delete(path);
    }

    public string GetFullPath(string storedName) => Path.Combine(_root, Path.GetFileName(storedName));
}
