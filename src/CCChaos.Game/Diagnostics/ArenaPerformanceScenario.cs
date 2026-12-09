using System.Text.Json;
using CCChaos.Game.Combat;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

/// <summary>Roteiro de input para a visita real à Arena, com verificações sobre o estado observado.</summary>
internal sealed class ArenaPerformanceScenario
{
    private enum Step { Fight, Collect, ReadPending, CollectRestored, WriteCollected, ReadCollected, Exit, Reenter, ExitAgain, Done }

    private Step _step;
    private DemoScene? _scene;
    private int _neutralUpdates;
    private int _observations;
    private int _savedHealth;
    private int _captures;
    private int _loads;
    private int _transitions;
    private int _chases;
    private int _lunges;
    private int _hits;
    private int _guards;
    private int _contacts;
    private int _defeats;
    private int _pickups;
    private int _visualEvents;
    private bool _attackHeld;
    private bool _selectedSword;

    public int SampleIndex { get; private set; } = -1;

    public ulong NextActions()
    {
        if (_scene is null || _neutralUpdates > 0)
        {
            if (_neutralUpdates > 0) _neutralUpdates--;
            return 0;
        }

        GreenGel? enemy = _scene.FirstEnemy;
        switch (_step)
        {
            case Step.Fight:
                if (enemy is null) return 0;
                if (!_selectedSword)
                {
                    _selectedSword = true;
                    return Hold(DemoAction.HotbarSlot7);
                }
                if (enemy.IsDefeated)
                {
                    if (_scene.SlimeCount != 0 || enemy.Life.Pickup is null)
                        throw new InvalidOperationException("A coleta ocorreu antes do snapshot da recompensa pendente.");
                    _step = Step.Collect;
                    _savedHealth = _scene.PlayerHealth.CurrentHealth;
                    _captures++;
                    return Hold(DemoAction.SaveGame);
                }
                return Fight(enemy);
            case Step.Collect:
                if (_scene.SlimeCount == 1)
                {
                    _step = Step.ReadPending;
                    return Hold(DemoAction.LoadGame);
                }
                return WalkToPickup(enemy);
            case Step.CollectRestored:
                if (_scene.SlimeCount == 1)
                {
                    _step = Step.WriteCollected;
                    _captures++;
                    _neutralUpdates = 2;
                    return Hold(DemoAction.SaveGame);
                }
                return WalkToPickup(enemy);
            case Step.WriteCollected:
                _step = Step.ReadCollected;
                return Hold(DemoAction.LoadGame);
            case Step.Exit or Step.ExitAgain:
                return Hold(DemoAction.MoveLeft);
            case Step.Reenter:
                return Hold(DemoAction.MoveDown);
            default:
                return 0;
        }
    }

    private ulong Fight(GreenGel enemy)
    {
        DemoScene scene = _scene!;
        float dx = enemy.Hurtbox.Center.X - scene.PlayerCenter.X;
        float distance = MathF.Abs(dx);
        DemoAction toward = dx >= 0 ? DemoAction.MoveRight : DemoAction.MoveLeft;
        DemoAction away = dx >= 0 ? DemoAction.MoveLeft : DemoAction.MoveRight;
        if (scene.IsPlayerAttacking || scene.IsPlayerRecoiling || scene.IsPlayerGuarding)
        {
            _attackHeld = false;
            return 0;
        }

        if (scene.GuardBlocks == 0)
        {
            Point towardDirection = toward == DemoAction.MoveRight ? new Point(1, 0) : new Point(-1, 0);
            if (scene.PlayerFacing != towardDirection && distance <= 40) return Hold(toward);
            if (distance > 32) return Hold(toward);
            // A guarda dura 250 ms. Erguê-la no fim do aquecimento cobre o contato real; iniciar
            // no primeiro quadro do avanço chegava tarde para o deslocamento até o jogador.
            if (enemy.IsWindup && enemy.WindupRemaining <= TimeSpan.FromMilliseconds(90))
                return Hold(DemoAction.CheckAction);
            if (enemy.IsLunging && distance <= 20) return Hold(DemoAction.CheckAction);
            return 0;
        }

        if (scene.AcceptedContacts == 0)
            return distance > 44 ? Hold(toward) : 0;

        if (distance > 35) return Hold(toward);
        if (distance < (enemy.Health.CurrentHealth == 2 ? 17 : 5)) return Hold(away);
        if (_attackHeld) { _attackHeld = false; return 0; }
        _attackHeld = true;
        return Hold(toward) | Hold(DemoAction.UseTool);
    }

    private ulong WalkToPickup(GreenGel? enemy)
    {
        if (enemy?.Life.Pickup is not ArenaPickup pickup) return 0;
        Vector2 delta = pickup.Center - _scene!.PlayerCenter;
        ulong actions = 0;
        if (MathF.Abs(delta.Y) > 2)
            actions |= Hold(delta.Y >= 0 ? DemoAction.MoveDown : DemoAction.MoveUp);
        if (MathF.Abs(delta.X) > 2)
            actions |= Hold(delta.X >= 0 ? DemoAction.MoveRight : DemoAction.MoveLeft);
        return actions;
    }

    public void Observe(DemoScene scene, ulong actions)
    {
        bool sceneChanged = !ReferenceEquals(_scene, scene);
        bool fileAction = (actions & (Hold(DemoAction.LoadGame) | Hold(DemoAction.SaveGame))) != 0;
        _observations++;
        if (fileAction || (sceneChanged && _scene is not null)) SampleIndex = 2;
        else if (!scene.HasCombatArea || _observations <= 100 || _neutralUpdates > 0) SampleIndex = -1;
        else SampleIndex = _step == Step.Fight && scene.EnemyChases > 0 ? 1 : 0;
        if (!sceneChanged) return;

        if (_scene is not null)
        {
            AddCounters(_scene);
            _transitions++;
            _neutralUpdates = 2;
        }
        _scene = scene;
        switch (_step)
        {
            case Step.ReadPending:
                ValidateLoadedReward(scene, hasPickup: true);
                _step = Step.CollectRestored;
                break;
            case Step.ReadCollected:
                ValidateLoadedReward(scene, hasPickup: false);
                _step = Step.Done;
                break;
            case Step.Exit when scene.AreaId == "farm":
                _step = Step.Reenter;
                break;
            case Step.Reenter when scene.HasCombatArea:
                if (scene.FirstEnemy is not GreenGel fresh || fresh.Health.CurrentHealth != fresh.Health.MaximumHealth
                    || fresh.Life.Pickup is not null || scene.PlayerHealth.CurrentHealth != _savedHealth || scene.SlimeCount != 1)
                    throw new InvalidOperationException("A nova visita não preservou a saúde e o inventário ou reciclou o encontro anterior.");
                _step = Step.ExitAgain;
                break;
            case Step.ExitAgain when scene.AreaId == "farm":
                _step = Step.Done;
                break;
        }
    }

    private void ValidateLoadedReward(DemoScene scene, bool hasPickup)
    {
        if (scene.FirstEnemy is not { IsDefeated: true } enemy || (enemy.Life.Pickup is not null) != hasPickup
            || scene.SlimeCount != (hasPickup ? 0 : 1) || scene.PlayerHealth.CurrentHealth != _savedHealth)
            throw new InvalidOperationException("F9 não restaurou o snapshot coerente de HP, gel, recompensa e itens.");
        _loads++;
    }

    private void AddCounters(DemoScene scene)
    {
        _chases += scene.EnemyChases;
        _lunges += scene.EnemyLunges;
        _hits += scene.SwordHits;
        _guards += scene.GuardBlocks;
        _contacts += scene.AcceptedContacts;
        _defeats += scene.EnemyDefeats;
        _pickups += scene.PickupsCollected;
        _visualEvents += scene.VisualEvents;
    }

    public void Report()
    {
        if (_scene is not null) AddCounters(_scene);
        Console.WriteLine("PROFILE " + JsonSerializer.Serialize(new
        {
            scenario = "arenaLifecycle", step = _step.ToString(), chases = _chases, lunges = _lunges,
            swordHits = _hits, guardBlocks = _guards, acceptedContacts = _contacts,
            defeats = _defeats, pickups = _pickups, visualEvents = _visualEvents, saveRequests = _captures, loads = _loads,
            transitions = _transitions, savedHealth = _savedHealth, finalSlimeCount = _scene?.SlimeCount,
            player = _scene?.PlayerPosition.ToString(), enemy = _scene?.FirstEnemy?.Position.ToString(),
        }));
        if (_step != Step.Done || _chases == 0 || _lunges == 0 || _guards == 0 || _contacts == 0
            || _hits != 12 || _defeats != 1 || _pickups != 2 || _loads != 2
            || _visualEvents != _hits + _contacts + _guards + _pickups)
            throw new InvalidOperationException("O roteiro não completou combate, ida e volta e dois snapshots no treino da Fazenda.");
    }

    private static ulong Hold(DemoAction action) => 1UL << (int)action;
}
