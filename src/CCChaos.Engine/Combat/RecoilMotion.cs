using CCChaos.Engine.Collision;
using Microsoft.Xna.Framework;

namespace CCChaos.Engine.Combat;

public readonly record struct RecoilStepResult(Vector2 Position, float DistanceMoved, bool Completed, bool Blocked);

/// <summary>
/// Impulso físico curto e limitado. A distância total é consumida por tempo de simulação e cada
/// passo usa o movimento varrido existente (<see cref="TileCollision.Move"/>). O impulso substitui
/// o anterior em vez de acumular velocidade; ao encontrar um obstáculo, a tentativa é descartada
/// por inteiro e o impulso termina.
/// </summary>
public sealed class RecoilMotion
{
    private const float MinimumDirectionLengthSquared = 1e-8f;
    private const float DistanceEpsilon = 1e-4f;

    private Vector2 _direction;
    private float _remainingDistance;
    private float _distancePerSecond;
    private TimeSpan _remainingDuration;
    private bool _active;

    public bool IsActive => _active;
    public Vector2 Direction => _direction;
    public float RemainingDistance => _remainingDistance;

    /// <summary>
    /// Inicia um impulso que substitui qualquer impulso anterior. Uma direção nula usa a direção
    /// de fallback, mantendo o resultado determinístico para centros coincidentes.
    /// </summary>
    public void Start(Vector2 direction, Vector2 fallbackDirection, float distance, TimeSpan duration)
    {
        if (!IsFinite(direction) || !IsFinite(fallbackDirection))
        {
            throw new ArgumentOutOfRangeException(nameof(direction), "A direção do impulso deve ser finita.");
        }

        if (!float.IsFinite(distance) || distance <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(distance), "A distância do impulso deve ser positiva.");
        }

        if (duration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "A duração do impulso deve ser positiva.");
        }

        Vector2 resolved = direction.LengthSquared() > MinimumDirectionLengthSquared
            ? direction
            : fallbackDirection;
        if (resolved.LengthSquared() <= MinimumDirectionLengthSquared)
        {
            throw new ArgumentOutOfRangeException(nameof(fallbackDirection),
                "A direção de fallback deve ser não nula quando a direção principal é nula.");
        }

        _direction = Vector2.Normalize(resolved);
        _remainingDistance = distance;
        _distancePerSecond = distance / (float)duration.TotalSeconds;
        _remainingDuration = duration;
        _active = true;
    }

    /// <summary>
    /// Consome o impulso no tempo informado. O deslocamento é subdividido em passos menores que
    /// meio tile e resolvido por eixo pelo movimento varrido; um passo bloqueado não desloca o ator
    /// e conclui o impulso, evitando atravessar paredes mesmo com elapsed muito grande.
    /// </summary>
    public RecoilStepResult Advance(Vector2 position, Vector2 size, ICollisionSource collision,
        TimeSpan elapsed)
    {
        ArgumentNullException.ThrowIfNull(collision);
        if (!IsFinite(position) || !float.IsFinite(size.X) || !float.IsFinite(size.Y)
            || size.X <= 0f || size.Y <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(position), "Posição e tamanho do ator devem ser finitos e positivos.");
        }

        if (elapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsed), "O tempo de simulação não pode ser negativo.");
        }

        if (!_active)
        {
            return new RecoilStepResult(position, 0f, Completed: true, Blocked: false);
        }

        if (elapsed >= _remainingDuration)
        {
            elapsed = _remainingDuration;
        }

        float requestedDistance = _distancePerSecond * (float)elapsed.TotalSeconds;
        if (requestedDistance > _remainingDistance) requestedDistance = _remainingDistance;
        if (requestedDistance <= DistanceEpsilon)
        {
            CompleteIfSpent();
            return new RecoilStepResult(position, 0f, !_active, Blocked: false);
        }

        float maxStep = MathF.Min(collision.TileSize.X, collision.TileSize.Y) * 0.5f;
        if (!float.IsFinite(maxStep) || maxStep <= 0f)
        {
            throw new InvalidOperationException("A fonte de colisão precisa de tiles com dimensões positivas.");
        }

        if (TileCollision.IsBlocked(collision, position, size))
        {
            Cancel();
            return new RecoilStepResult(position, 0f, Completed: true, Blocked: true);
        }

        Vector2 current = position;
        float movedTotal = 0f;
        float remaining = requestedDistance;
        while (remaining > DistanceEpsilon)
        {
            float step = MathF.Min(maxStep, remaining);
            Vector2 candidate = current + _direction * step;
            Vector2 next = TileCollision.Move(collision, current, size, candidate - current);
            float moved = Vector2.Distance(current, next);
            if (moved + DistanceEpsilon < step)
            {
                // O movimento varrido pode ter resolvido um eixo antes de encontrar o outro.
                // Reverter o passo inteiro evita deslizar lateralmente contra o obstáculo.
                Cancel();
                return new RecoilStepResult(current, movedTotal, Completed: true, Blocked: true);
            }

            current = next;
            movedTotal += moved;
            remaining -= moved;
            float stepSeconds = moved / _distancePerSecond;
            _remainingDuration -= TimeSpan.FromSeconds(stepSeconds);
            if (_remainingDuration < TimeSpan.Zero) _remainingDuration = TimeSpan.Zero;
        }

        _remainingDistance -= movedTotal;
        if (_remainingDistance < DistanceEpsilon) _remainingDistance = 0f;
        CompleteIfSpent();
        return new RecoilStepResult(current, movedTotal, Completed: !_active, Blocked: false);
    }

    public void Cancel()
    {
        _active = false;
        _remainingDistance = 0f;
        _remainingDuration = TimeSpan.Zero;
    }

    private void CompleteIfSpent()
    {
        if (_remainingDistance <= DistanceEpsilon || _remainingDuration <= TimeSpan.Zero)
        {
            Cancel();
        }
    }

    private static bool IsFinite(Vector2 value) => float.IsFinite(value.X) && float.IsFinite(value.Y);
}
