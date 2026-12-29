using System.Globalization;

namespace CCChaos.Game;

/// <summary>
/// Mensagem de item recebido no canto inferior esquerdo, no formato HUDMessage de Stardew
/// Valley: mesmo item soma a quantidade e reinicia a permanência, sem criar outra caixa.
/// </summary>
internal sealed class PickupNotice
{
    public string ItemId { get; }
    public string DisplayName { get; }
    public int Quantity { get; private set; }
    public string QuantityText { get; private set; }
    public float TimeLeftMs { get; set; }
    public float Transparency { get; set; }

    public PickupNotice(string itemId, string displayName, int quantity)
    {
        ItemId = itemId;
        DisplayName = displayName;
        Quantity = quantity;
        QuantityText = quantity.ToString(CultureInfo.InvariantCulture);
        TimeLeftMs = PickupNoticeFeed.DurationMs;
        Transparency = 1f;
    }

    /// <summary>Escala de entrada do ícone: 1,55× ao surgir, voltando a 1× em 0,5 s.</summary>
    public float PopScale => 1f + Math.Max(0f, (TimeLeftMs - 3000f) / 900f);

    public void Merge(int quantity)
    {
        Quantity += quantity;
        QuantityText = Quantity.ToString(CultureInfo.InvariantCulture);
        TimeLeftMs = PickupNoticeFeed.DurationMs;
        Transparency = 1f;
    }
}

/// <summary>
/// Fila de notificações de item recebido. Reproduz o HUDMessage.ForItemGained do Stardew
/// Valley 1.6: 3,5 s de permanência, taxa de 0,02 de transparência por atualização ao
/// expirar e mesclagem por tipo (ID do item) somando a quantidade.
/// </summary>
internal sealed class PickupNoticeFeed
{
    public const float DurationMs = 3500f;
    public const float FadePerUpdate = 0.02f;

    private readonly List<PickupNotice> _notices = new();

    public int Count => _notices.Count;
    public IReadOnlyList<PickupNotice> Notices => _notices;

    public void Add(string itemId, string displayName, int quantity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(itemId);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        for (int index = 0; index < _notices.Count; index++)
        {
            if (!string.Equals(_notices[index].ItemId, itemId, StringComparison.Ordinal)) continue;
            _notices[index].Merge(quantity);
            return;
        }

        _notices.Add(new PickupNotice(itemId, displayName, quantity));
    }

    public void Update(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O tempo decorrido não pode ser negativo.");

        float elapsedMs = (float)elapsed.TotalMilliseconds;
        int alive = 0;
        for (int index = 0; index < _notices.Count; index++)
        {
            PickupNotice notice = _notices[index];
            notice.TimeLeftMs -= elapsedMs;
            if (notice.TimeLeftMs < 0f)
            {
                notice.Transparency -= FadePerUpdate;
                if (notice.Transparency < 0f) continue;
            }
            else if (notice.Transparency < 1f)
            {
                notice.Transparency = Math.Min(1f, notice.Transparency + FadePerUpdate);
            }
            _notices[alive++] = notice;
        }
        if (alive < _notices.Count) _notices.RemoveRange(alive, _notices.Count - alive);
    }

    public void Clear() => _notices.Clear();
}
