using System.Text.Json;
using ChessUniverse.Library.Progress;

namespace ChessUniverse.Mobile.Progress;

// Առաջընթացի ֆայլը (progress.json)՝ ծրագրի մասնավոր թղթապանակում։
//
//   { "version": 1, "events": [ { "type": "solved", ... }, { "type": "promoted", ... } ] }
//
// Version դաշտը պետք է, որ ապագայում ձևաչափը փոխելիս իմանանք՝ ինչպես կարդալ հին ֆայլերը։
public sealed class JsonProgressStore
{
    private const int CurrentVersion = 1;

    // public է, որ պահուստի ֆայլն էլ (BackupService) իրադարձությունները նույն ձևով գրի։
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        // Enum-ները պահում ենք տեքստով ("Brilliant", "Knight"), ոչ թե թվով.
        // այդպես ֆայլը ընթեռնելի է, և enum-ի հերթականությունը փոխելիս տվյալները չեն խառնվի։
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    private readonly string _path;
    private readonly SemaphoreSlim _lock = new(1, 1);   // միաժամանակ երկու պահպանում չլինի

    // Ֆայլի ձևը (DTO). միայն պահպանման համար է, խաղի տրամաբանություն չունի։
    private sealed class ProgressFile
    {
        public int Version { get; set; } = CurrentVersion;
        public List<ProgressEvent> Events { get; set; } = [];
    }

    public JsonProgressStore(string path)
    {
        _path = path;
    }

    public async Task<IReadOnlyList<ProgressEvent>> LoadAsync()
    {
        if (!File.Exists(_path))
            return [];   // առաջին գործարկում

        try
        {
            await using FileStream stream = File.OpenRead(_path);
            ProgressFile? file = await JsonSerializer.DeserializeAsync<ProgressFile>(stream, Options);
            return file?.Events ?? [];
        }
        catch (JsonException)
        {
            // Վնասված ֆայլ. ծրագիրը չպետք է փլվի։ Վնասված ֆայլը պահում ենք կողքին,
            // որ տվյալները ամբողջությամբ չկորչեն, և սկսում ենք նորից։
            File.Copy(_path, _path + ".broken", overwrite: true);
            return [];
        }
    }

    public async Task SaveAsync(IEnumerable<ProgressEvent> events)
    {
        await _lock.WaitAsync();
        try
        {
            // Ատոմար գրում. նախ ժամանակավոր ֆայլ, հետո փոխարինում։ Եթե ծրագիրը փակվի
            // գրելու կեսին, հին progress.json-ը կմնա անվնաս։
            string temp = _path + ".tmp";

            await using (FileStream stream = File.Create(temp))
            {
                var file = new ProgressFile { Events = events.ToList() };
                await JsonSerializer.SerializeAsync(stream, file, Options);
            }

            File.Move(temp, _path, overwrite: true);
        }
        finally
        {
            _lock.Release();
        }
    }
}
