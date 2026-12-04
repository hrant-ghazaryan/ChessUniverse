using System.Xml.Linq;

namespace ChessTests;

// Ստուգում է, որ ամեն լեզվի ֆայլում բոլոր բանալիները կան և դատարկ չեն։
// Եթե նոր տեքստ ավելացնես անգլերենում և մոռանաս հայերենը, այս թեստը կձախողվի
// և ցույց կտա, թե որ բանալիներն են պակասում։
public sealed class LocalizationResourceTests
{
    private static readonly string StringsFolder = FindStringsFolder();

    public static TheoryData<string> TranslationFiles()
    {
        var data = new TheoryData<string>();
        foreach (string path in Directory.GetFiles(StringsFolder, "AppResources.*.resx"))
            data.Add(Path.GetFileName(path));
        return data;
    }

    [Fact]
    public void ArmenianTranslationExists()
    {
        Assert.True(File.Exists(Path.Combine(StringsFolder, "AppResources.hy.resx")));
    }

    [Theory]
    [MemberData(nameof(TranslationFiles))]
    public void TranslationHasExactlyTheSameKeysAsEnglish(string fileName)
    {
        Dictionary<string, string> english = ReadEntries("AppResources.resx");
        Dictionary<string, string> translation = ReadEntries(fileName);

        string[] missing = english.Keys.Except(translation.Keys).Order().ToArray();
        string[] extra = translation.Keys.Except(english.Keys).Order().ToArray();
        string[] empty = translation.Where(e => string.IsNullOrWhiteSpace(e.Value)).Select(e => e.Key).ToArray();

        Assert.True(missing.Length == 0, $"{fileName} is missing: {string.Join(", ", missing)}");
        Assert.True(extra.Length == 0, $"{fileName} has keys not in English: {string.Join(", ", extra)}");
        Assert.True(empty.Length == 0, $"{fileName} has empty values: {string.Join(", ", empty)}");
    }

    internal static Dictionary<string, string> ReadEntries(string fileName) =>
        XDocument.Load(Path.Combine(StringsFolder, fileName))
            .Root!
            .Elements("data")
            .ToDictionary(
                data => (string)data.Attribute("name")!,
                data => (string?)data.Element("value") ?? string.Empty);

    // Թեստը աշխատում է bin/... թղթապանակից. բարձրանում ենք վեր, մինչև գտնենք նախագծի արմատը։
    private static string FindStringsFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "ChessUniverse.Mobile", "Resources", "Strings");
            if (Directory.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not find ChessUniverse.Mobile/Resources/Strings.");
    }
}
