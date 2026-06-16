using System.Xml.Serialization;

namespace ZodiacQuiz.Core;

public sealed class ZodiacXmlRepository
{
    private readonly XmlSerializer serializer = new(typeof(ZodiacCatalog));

    public ZodiacXmlRepository(string xmlPath)
    {
        XmlPath = xmlPath;
    }

    public string XmlPath { get; }

    /// <summary>
    /// Loads zodiac information from XML and validates the minimal catalog shape.
    /// </summary>
    public ZodiacCatalog Load()
    {
        if (!File.Exists(XmlPath))
        {
            throw new FileNotFoundException("Zodiac XML file was not found.", XmlPath);
        }

        using FileStream stream = File.OpenRead(XmlPath);
        ZodiacCatalog? catalog = serializer.Deserialize(stream) as ZodiacCatalog;
        if (catalog is null)
        {
            throw new InvalidDataException("Zodiac XML file has invalid format.");
        }

        Validate(catalog);
        return catalog;
    }

    /// <summary>
    /// Serializes the catalog to XML. The folder is created automatically for first launch.
    /// </summary>
    public void Save(ZodiacCatalog catalog)
    {
        Validate(catalog);

        string? directory = Path.GetDirectoryName(XmlPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using FileStream stream = File.Create(XmlPath);
        serializer.Serialize(stream, catalog);
    }

    public void AddOrUpdate(ZodiacSign sign)
    {
        ZodiacCatalog catalog = Load();
        int index = catalog.Signs.FindIndex(item => item.Id.Equals(sign.Id, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
        {
            catalog.Signs[index] = sign;
        }
        else
        {
            catalog.Signs.Add(sign);
        }

        Save(catalog);
    }

    public bool Delete(string signId)
    {
        ZodiacCatalog catalog = Load();
        ZodiacSign? sign = catalog.Signs.FirstOrDefault(item => item.Id.Equals(signId, StringComparison.OrdinalIgnoreCase));
        if (sign is null)
        {
            return false;
        }

        catalog.Signs.Remove(sign);
        Save(catalog);
        return true;
    }

    public static void Validate(ZodiacCatalog catalog)
    {
        if (catalog.Signs.Count == 0)
        {
            throw new InvalidDataException("Zodiac catalog must contain at least one sign.");
        }

        HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);
        foreach (ZodiacSign sign in catalog.Signs)
        {
            if (string.IsNullOrWhiteSpace(sign.Id))
            {
                throw new InvalidDataException("Every sign must have a non-empty id.");
            }

            if (!ids.Add(sign.Id))
            {
                throw new InvalidDataException($"Duplicate zodiac sign id: {sign.Id}.");
            }

            if (string.IsNullOrWhiteSpace(sign.Name))
            {
                throw new InvalidDataException($"Sign '{sign.Id}' must have a name.");
            }

            _ = sign.StartDate;
            _ = sign.EndDate;
        }
    }
}
