namespace CCChaos.Engine.UI;

/// <summary>Política de movimento de uma seleção linear de slots.</summary>
public enum SlotSelectionPolicy
{
    /// <summary>Mantém a seleção nos limites da contagem.</summary>
    Clamp,

    /// <summary>Continua do extremo oposto ao ultrapassar um limite.</summary>
    Wrap,
}

/// <summary>
/// Seleção linear pura. Não conhece grade, conteúdo, input ou gráficos.
/// Uma contagem zero usa índice -1 e não seleciona nada.
/// </summary>
public sealed class SlotSelection
{
    public int Count { get; }

    public int Index { get; private set; }

    public bool HasSelection => Count != 0;

    /// <summary>Cria a seleção no primeiro slot, ou vazia quando a contagem é zero.</summary>
    public SlotSelection(int count)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "A contagem de slots não pode ser negativa.");
        }

        Count = count;
        Index = count == 0 ? -1 : 0;
    }

    /// <summary>
    /// Seleciona um índice válido. Retorna true apenas quando o índice muda;
    /// pedidos inválidos retornam false e preservam a seleção anterior.
    /// </summary>
    public bool Select(int index)
    {
        if ((uint)index >= (uint)Count || index == Index)
        {
            return false;
        }

        Index = index;
        return true;
    }

    /// <summary>
    /// Move a seleção conforme a política. Retorna true apenas quando o índice muda;
    /// uma contagem vazia ou um movimento que não altera o índice retorna false.
    /// </summary>
    public bool Move(int delta, SlotSelectionPolicy policy)
    {
        if (policy is not SlotSelectionPolicy.Clamp and not SlotSelectionPolicy.Wrap)
        {
            throw new ArgumentOutOfRangeException(nameof(policy), "Política de seleção desconhecida.");
        }

        if (Count == 0)
        {
            return false;
        }

        long target = policy == SlotSelectionPolicy.Wrap
            ? ((long)Index + delta) % Count
            : Math.Clamp((long)Index + delta, 0, Count - 1);
        if (target < 0)
        {
            target += Count;
        }

        if (target == Index)
        {
            return false;
        }

        Index = (int)target;
        return true;
    }
}
