using System.Collections.ObjectModel;

namespace CCChaos.Engine.Containers;

/// <summary>
/// Pilha independente de apresentação. Atributos fazem parte da identidade da pilha e nunca
/// são descartados por uma transferência.
/// </summary>
public sealed record ItemStack
{
    private static readonly IReadOnlyDictionary<string, string> NoAttributes =
        new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(StringComparer.Ordinal));

    public ItemStack(string itemId, int quantity, IReadOnlyDictionary<string, string>? attributes = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ItemId = itemId;
        Quantity = quantity;
        Attributes = attributes is null ? NoAttributes : Normalize(attributes);
    }

    public string ItemId { get; }
    public int Quantity { get; }
    public IReadOnlyDictionary<string, string> Attributes { get; }

    public bool HasSameKindAs(ItemStack other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return string.Equals(ItemId, other.ItemId, StringComparison.Ordinal)
            && AttributesEqual(Attributes, other.Attributes);
    }

    public ItemStack WithQuantity(int quantity) => new(ItemId, quantity, Attributes);

    private static IReadOnlyDictionary<string, string> Normalize(IReadOnlyDictionary<string, string> attributes)
    {
        var copy = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach ((string key, string value) in attributes)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);
            ArgumentNullException.ThrowIfNull(value);
            copy.Add(key, value);
        }
        return new ReadOnlyDictionary<string, string>(copy);
    }

    private static bool AttributesEqual(IReadOnlyDictionary<string, string> left, IReadOnlyDictionary<string, string> right)
    {
        if (left.Count != right.Count) return false;
        foreach ((string key, string value) in left)
            if (!right.TryGetValue(key, out string? other) || !string.Equals(value, other, StringComparison.Ordinal))
                return false;
        return true;
    }
}

/// <summary>Política injetável de capacidade e aceitação de uma coleção de slots.</summary>
public interface IContainerPolicy
{
    /// <summary>Capacidade máxima de uma pilha; deve ser maior que zero.</summary>
    int MaxStack(string itemId);

    /// <summary>Se o item pode existir neste contêiner.</summary>
    bool Accepts(string itemId);

    /// <summary>Se duas pilhas podem compartilhar o mesmo slot.</summary>
    bool CanStack(ItemStack existing, ItemStack incoming);
}

/// <summary>Política neutra reutilizável para catálogos simples ou fixtures da Engine.</summary>
public sealed class FixedContainerPolicy : IContainerPolicy
{
    private readonly Dictionary<string, int> _maxStacks;
    private readonly HashSet<string>? _accepted;
    private readonly int _defaultMaxStack;

    public FixedContainerPolicy(int defaultMaxStack,
        IReadOnlyDictionary<string, int>? maxStacks = null,
        IEnumerable<string>? acceptedItems = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(defaultMaxStack);
        _defaultMaxStack = defaultMaxStack;
        _maxStacks = maxStacks is null
            ? new Dictionary<string, int>(StringComparer.Ordinal)
            : new Dictionary<string, int>(maxStacks, StringComparer.Ordinal);
        foreach ((string itemId, int maximum) in _maxStacks)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximum);
        }
        _accepted = acceptedItems is null ? null : new HashSet<string>(acceptedItems, StringComparer.Ordinal);
    }

    public int MaxStack(string itemId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        return _maxStacks.TryGetValue(itemId, out int maximum) ? maximum : _defaultMaxStack;
    }

    public bool Accepts(string itemId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        return _accepted is null || _accepted.Contains(itemId);
    }

    public bool CanStack(ItemStack existing, ItemStack incoming)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(incoming);
        return existing.HasSameKindAs(incoming);
    }
}
