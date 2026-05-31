using System.IO;
using System.Text.Json;
using ResolutionSwitcher.Display;

namespace ResolutionSwitcher.QuickSlots;

public sealed class QuickSlotStore
{
    public const int DefaultSlotCount = 1;
    public const int MaxSlotCount = 5;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly Dictionary<int, QuickSlot> _slots;
    private int _activeSlotCount;

    public QuickSlotStore(string filePath)
    {
        _filePath = filePath;
        var settings = LoadSettings(filePath);
        _activeSlotCount = ClampSlotCount(settings.ActiveSlotCount);
        _slots = settings.Slots
            .Where(slot => IsValidSlotNumber(slot.SlotNumber))
            .ToDictionary(slot => slot.SlotNumber);
    }

    public static QuickSlotStore CreateDefault()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ResolutionSwitcher");

        return new QuickSlotStore(Path.Combine(directory, "quick-slots.json"));
    }

    public IReadOnlyList<QuickSlot?> GetSlots()
    {
        return Enumerable.Range(1, _activeSlotCount)
            .Select(slotNumber => _slots.GetValueOrDefault(slotNumber))
            .ToList();
    }

    public IReadOnlyList<QuickSlot> GetConfiguredSlots()
    {
        return _slots.Values
            .Where(slot => slot.SlotNumber <= _activeSlotCount)
            .OrderBy(slot => slot.SlotNumber)
            .ToList();
    }

    public int GetActiveSlotCount()
    {
        return _activeSlotCount;
    }

    public void SetActiveSlotCount(int slotCount)
    {
        _activeSlotCount = ClampSlotCount(slotCount);
        Save();
    }

    public QuickSlot SaveSlot(int slotNumber, DisplayDevice display, DisplayMode mode)
    {
        if (!IsValidSlotNumber(slotNumber))
        {
            throw new ArgumentOutOfRangeException(nameof(slotNumber), slotNumber, $"Slot number must be between 1 and {MaxSlotCount}.");
        }

        var slot = QuickSlot.Create(slotNumber, display, mode);
        _slots[slotNumber] = slot;
        Save();
        return slot;
    }

    private void Save()
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var settings = new QuickSlotSettings(_activeSlotCount, _slots.Values.OrderBy(slot => slot.SlotNumber).ToList());
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(_filePath, json);
    }

    private static QuickSlotSettings LoadSettings(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return new QuickSlotSettings(DefaultSlotCount, []);
        }

        try
        {
            var json = File.ReadAllText(filePath);

            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind == JsonValueKind.Array)
            {
                var legacySlots = JsonSerializer.Deserialize<List<QuickSlot>>(json, JsonOptions) ?? [];
                return new QuickSlotSettings(DefaultSlotCount, legacySlots);
            }

            return JsonSerializer.Deserialize<QuickSlotSettings>(json, JsonOptions)
                ?? new QuickSlotSettings(DefaultSlotCount, []);
        }
        catch (JsonException)
        {
            return new QuickSlotSettings(DefaultSlotCount, []);
        }
        catch (IOException)
        {
            return new QuickSlotSettings(DefaultSlotCount, []);
        }
        catch (UnauthorizedAccessException)
        {
            return new QuickSlotSettings(DefaultSlotCount, []);
        }
    }

    private static bool IsValidSlotNumber(int slotNumber)
    {
        return slotNumber is >= 1 and <= MaxSlotCount;
    }

    private static int ClampSlotCount(int slotCount)
    {
        return Math.Clamp(slotCount, 1, MaxSlotCount);
    }

    private sealed record QuickSlotSettings(int ActiveSlotCount, List<QuickSlot> Slots);
}
