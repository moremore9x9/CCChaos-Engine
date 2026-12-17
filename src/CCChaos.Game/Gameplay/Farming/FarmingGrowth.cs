using System.Text;

namespace CCChaos.Game.Farming;

/// <summary>
/// Regras determinísticas de crescimento com Speed-Gro. A sequência-base de cada cultura é
/// reduzida em um orçamento inteiro; a aplicação tardia usa a mesma sequência e perde a
/// redução das fases já concluídas, sem redistribuir dias para fases futuras.
/// </summary>
internal static class FarmingGrowth
{
    /// <summary>Duração efetiva de cada fase considerando o fertilizante ativo.</summary>
    public static int[] EffectivePhaseDays(CropDefinition crop, string? fertilizerId)
    {
        ArgumentNullException.ThrowIfNull(crop);
        int[] effective = new int[crop.DaysInPhase.Count];
        for (int i = 0; i < effective.Length; i++) effective[i] = crop.DaysInPhase[i];

        int speedPercent = FertilizerCatalog.SpeedPercent(fertilizerId);
        if (speedPercent <= 0) return effective;

        long baseTotal = 0;
        for (int i = 0; i < effective.Length; i++) baseTotal += effective[i];
        double modifier = Math.Clamp(1d - speedPercent / 100d, 0d, 1d);
        int budget = (int)Math.Ceiling(baseTotal * modifier);
        int reduction = (int)Math.Max(0, baseTotal - budget);

        // Distribui uma redução por fase e por passagem, sem deixar fase abaixo de um dia.
        // O limite de três passagens reproduz o teto de aceleração observável do jogo.
        for (int pass = 0; pass < 3 && reduction > 0; pass++)
        {
            for (int phase = 0; phase < effective.Length && reduction > 0; phase++)
            {
                if (effective[phase] <= 1) continue;
                effective[phase]--;
                reduction--;
            }
        }

        return effective;
    }

    /// <summary>Maturidade considera a duração efetiva da fase madura.</summary>
    public static bool IsMature(CropState crop, CropDefinition definition, string? fertilizerId = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (crop.IsRegrowing || crop.CropId != definition.Id
            || crop.Phase != definition.MaturePhase) return false;
        int[] effective = EffectivePhaseDays(definition, fertilizerId);
        return crop.DaysInPhase >= effective[definition.MaturePhase];
    }

    /// <summary>Avança um dia de crescimento; regrowth não recebe redução de Speed-Gro.</summary>
    public static CropState Advance(CropState crop, CropDefinition definition, string? fertilizerId = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (crop.CropId != definition.Id)
            throw new ArgumentException("A cultura não corresponde à definição.", nameof(crop));

        if (crop.IsRegrowing)
        {
            if (crop.RegrowDaysRemaining <= 1)
                return crop with
                {
                    IsRegrowing = false,
                    RegrowDaysRemaining = 0,
                    Phase = definition.MaturePhase,
                    DaysInPhase = EffectivePhaseDays(definition, fertilizerId)[definition.MaturePhase],
                };
            return crop with { RegrowDaysRemaining = crop.RegrowDaysRemaining - 1 };
        }

        if (IsMature(crop, definition, fertilizerId)) return crop;

        int[] effective = EffectivePhaseDays(definition, fertilizerId);
        int days = crop.DaysInPhase + 1;
        if (days < effective[crop.Phase]) return crop with { DaysInPhase = days };
        if (crop.Phase < definition.MaturePhase)
            return crop with { Phase = crop.Phase + 1, DaysInPhase = 0 };
        return crop with { DaysInPhase = effective[crop.Phase] };
    }

    /// <summary>Roll determinístico de retenção por área, tile e dia.</summary>
    public static bool RetainsWater(string areaId, int tileX, int tileY, long day, string? fertilizerId)
    {
        int percent = FertilizerCatalog.RetentionPercent(fertilizerId);
        if (percent <= 0) return false;
        if (percent >= 100) return true;
        ulong hash = Hash(areaId, tileX, tileY, day);
        return (hash >> 11) * (1.0 / (1UL << 53)) < percent / 100d;
    }

    private static ulong Hash(string areaId, int tileX, int tileY, long day)
    {
        ulong hash = 14695981039346656037UL;
        byte[] bytes = Encoding.UTF8.GetBytes(areaId);
        for (int i = 0; i < bytes.Length; i++)
        {
            hash ^= bytes[i];
            hash *= 1099511628211UL;
        }

        hash ^= (ulong)(uint)tileX;
        hash *= 1099511628211UL;
        hash ^= (ulong)(uint)tileY;
        hash *= 1099511628211UL;
        hash ^= (ulong)day;
        hash *= 1099511628211UL;
        return Mix(hash);
    }

    private static ulong Mix(ulong value)
    {
        value += 0x9E3779B97F4A7C15UL;
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }
}
