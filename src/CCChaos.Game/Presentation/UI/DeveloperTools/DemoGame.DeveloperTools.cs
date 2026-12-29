using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using CCChaos.Engine.Diagnostics;
using CCChaos.Engine.Rendering;
using CCChaos.Engine.Simulation;
using CCChaos.Engine.Targeting;
using CCChaos.Game.Calendar;
using CCChaos.Game.Combat;
using CCChaos.Game.Economy;
using CCChaos.Game.Farming;
using CCChaos.Game.Resources;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace CCChaos.Game;

internal sealed partial class DemoGame
{
#if DEBUG
    private const string DeveloperBuildLabel = "DEBUG";
#else
    private const string DeveloperBuildLabel = "RELEASE";
#endif

    private static readonly string[] DeveloperPageLabels = ["Visão", "Tempo", "Clima", "Fazenda", "Ouro", "Jogador", "NPCs", "Mundo", "Combate", "Engine"];
    private static readonly string[] DeveloperSeasonLabels = ["Primavera", "Verão", "Outono", "Inverno"];
    private static readonly string[] DeveloperWeatherLabels = ["Sol", "Chuva", "Vento", "Tempestade", "Neve"];
    private static readonly long[] DeveloperPreviewTimeOffsets =
        [0, 6 * TimeSpan.TicksPerHour, 12 * TimeSpan.TicksPerHour, 18 * TimeSpan.TicksPerHour, 20 * TimeSpan.TicksPerHour];
    private static readonly string[] DeveloperOverviewButtons = ["Salvar sandbox", "Ir para Fazenda", "Ir para Casa"];
    private static readonly string[] DeveloperTimeButtons =
    [
        "+10 min · simular", "-10 min · override", "+1 hora · override", "-1 hora · override",
        "Data +1 dia · override", "Data -1 dia · override", "Avançar 1 dia", "Avançar 3 dias",
        "Rewind último dia", "Cancelar avanço", "Restaurar checkpoint",
    ];
    private static readonly string[] DeveloperWeatherButtons =
    [
        "Preview próximo clima", "Aplicar preview hoje", "Aplicar preview amanhã",
        "Limpar preview visual", "Desfazer override climático",
    ];
    private static readonly string[] DeveloperFarmButtons =
    [
        "Preview próxima estação", "Limpar preview sazonal", "Preview próxima hora", "Limpar preview de hora",
        "Conceder aspersores (sandbox)", "Desbloquear estufa (sandbox)",
    ];
    private static readonly long[] DeveloperGoldAmounts = [100, 1_000, 10_000, 100_000, 1_000_000];
    private static readonly string[] DeveloperGoldButtons =
        ["Adicionar 100g", "Adicionar 1.000g", "Adicionar 10.000g", "Adicionar 100.000g", "Adicionar 1.000.000g"];
    private static readonly string[] DeveloperPlayerButtons = ["Restaurar HP máximo", "Slot anterior", "Próximo slot"];
    private static readonly string[] DeveloperWorldButtons = ["Ir para Fazenda", "Ir para Casa", "Alternar overlay de colisão"];
    private static readonly string[] DeveloperEngineButtons = ["Alternar overlay de colisão"];

    private readonly DeveloperPanelState _developerPanel = new();
    private readonly DeveloperSnapshotHistory _developerSnapshots = new();
    private Guid _developerSessionId = Guid.NewGuid();
    private DeveloperSnapshot? _developerCheckpoint;
    private DeveloperWeatherCheckpoint? _developerWeatherCheckpoint;
    private KeyboardState _developerKeys;
    private Point? _developerPointer;
    private bool _developerWaitForPointerRelease;
    private bool _developerDirty;
    private bool _developerOverrideUnsimulated;
    private int? _developerSeasonPreview;
    private long? _developerClockPreviewOffset;
    private WeatherKind? _developerWeatherPreview;
    private bool _developerCollisionOverlay;
    private string _developerStatus = "Pronto; alterações no sandbox ainda não gravadas.";

    private string DeveloperProfileIdentity => _selectedSlot?.Id ?? Path.GetFullPath(_saveStore.FilePath);
    private bool CanUndoDeveloperWeatherOverride => _developerWeatherCheckpoint is { } checkpoint
        && checkpoint.SessionId == _developerSessionId
        && string.Equals(checkpoint.ProfileIdentity, DeveloperProfileIdentity, StringComparison.Ordinal);

    private sealed record DeveloperWeatherCheckpoint(ValleyWeather Weather, Guid SessionId, string ProfileIdentity);

    private void ResetDeveloperSession()
    {
        _developerPanel.Close();
        _developerSnapshots.Clear();
        _developerCheckpoint = null;
        _developerWeatherCheckpoint = null;
        _developerSessionId = Guid.NewGuid();
        _developerDirty = false;
        _developerOverrideUnsimulated = false;
        _developerSeasonPreview = null;
        _developerClockPreviewOffset = null;
        _developerWeatherPreview = null;
        _developerCollisionOverlay = false;
        _developerWaitForPointerRelease = false;
        _developerPointer = null;
        _developerKeys = default;
        _developerStatus = "Pronto; alterações no sandbox ainda não gravadas.";
        if (_scenes.Current is DemoScene scene)
        {
            scene.SetSeasonPreview(null);
            scene.SetCollisionOverlay(false);
        }
    }

    private void ApplyDeveloperVisualState(DemoScene? scene)
    {
        scene?.SetSeasonPreview(_developerSeasonPreview);
        scene?.SetCollisionOverlay(_developerCollisionOverlay);
    }

    private void ApplyDeveloperWeatherOverride(bool tomorrow)
    {
        if (_developerWeatherPreview is not WeatherKind selected
            || _scenes.Current is not DemoScene scene)
        {
            _developerStatus = "Selecione um clima no preview antes de aplicar.";
            return;
        }

        ValleyWeather previous = _weather;
        long day = GameCalendar.DayIndex(_simulationClock.WorldTicks);
        ValleyWeather candidate = tomorrow
            ? previous.OverrideTomorrow(selected)
            : previous.OverrideToday(selected);
        try
        {
            candidate.Validate(day);
            candidate.ValidateSoil(_farming!.State.CaptureState(), MapDefinitions());
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or InvalidOperationException)
        {
            _developerStatus = $"Override climático recusado; estado preservado: {exception.Message}";
            return;
        }

        _developerWeatherCheckpoint = new DeveloperWeatherCheckpoint(
            previous, _developerSessionId, DeveloperProfileIdentity);
        _weather = candidate;
        scene.SetWeather(candidate);
        _audio!.SetWeather(scene.OutdoorWeather);
        _developerWeatherPreview = null;
        _developerDirty = true;
        _developerStatus = tomorrow
            ? $"WEATHER OVERRIDE — previsão de amanhã definida para {ValleyWeather.Label(selected)}; os efeitos serão processados na virada canônica. Salve o sandbox para gravar em disco."
            : $"WEATHER OVERRIDE — hoje definido para {ValleyWeather.Label(selected)}; sem efeitos retroativos. O clima permanece após fechar o painel; salve o sandbox para gravar em disco.";
    }

    private void UndoDeveloperWeatherOverride()
    {
        if (_developerWeatherCheckpoint is not DeveloperWeatherCheckpoint checkpoint)
        {
            _developerStatus = "Não há override climático nesta sessão para desfazer.";
            return;
        }
        if (checkpoint.SessionId != _developerSessionId
            || !string.Equals(checkpoint.ProfileIdentity, DeveloperProfileIdentity, StringComparison.Ordinal))
        {
            _developerWeatherCheckpoint = null;
            _developerStatus = "Desfazer bloqueado: o override pertence a outra sessão ou perfil.";
            return;
        }

        if (_scenes.Current is not DemoScene scene)
        {
            _developerStatus = "Desfazer bloqueado: não há cena jogável ativa.";
            return;
        }
        try
        {
            checkpoint.Weather.Validate(GameCalendar.DayIndex(_simulationClock.WorldTicks));
            checkpoint.Weather.ValidateSoil(_farming!.State.CaptureState(), MapDefinitions());
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or InvalidOperationException)
        {
            _developerStatus = $"Desfazer bloqueado; clima atual preservado: {exception.Message}";
            return;
        }

        _weather = checkpoint.Weather;
        scene.SetWeather(_weather);
        _audio!.SetWeather(scene.OutdoorWeather);
        _developerWeatherCheckpoint = null;
        _developerDirty = true;
        _developerStatus = "Último override climático desfeito; o clima anterior foi restaurado na sessão. Salve o sandbox para gravar em disco.";
    }

    /// <summary>Intercepta input antes da simulação; sem a flag este caminho não consulta teclado.</summary>
    private bool UpdateDeveloperPanel(GameTime gameTime)
    {
        if (!_developerToolsEnabled) return false;
        long started = Stopwatch.GetTimestamp();
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();

        KeyboardState keys = IsActive ? Keyboard.GetState() : default;
        bool iPressed = keys.IsKeyDown(Keys.I) && _developerKeys.IsKeyUp(Keys.I);
        bool escapePressed = keys.IsKeyDown(Keys.Escape) && _developerKeys.IsKeyUp(Keys.Escape);
        bool tabPressed = keys.IsKeyDown(Keys.Tab) && _developerKeys.IsKeyUp(Keys.Tab);
        bool upPressed = keys.IsKeyDown(Keys.Up) && _developerKeys.IsKeyUp(Keys.Up);
        bool downPressed = keys.IsKeyDown(Keys.Down) && _developerKeys.IsKeyUp(Keys.Down);
        bool activatePressed = (keys.IsKeyDown(Keys.Enter) && _developerKeys.IsKeyUp(Keys.Enter))
            || (keys.IsKeyDown(Keys.Space) && _developerKeys.IsKeyUp(Keys.Space));
        _developerKeys = keys;

        if (!_developerPanel.IsOpen)
        {
            bool modalOpen = _uiState.IsMenuOpen || _uiState.IsSleepPromptOpen || _dialogue!.IsOpen
                || _chestSession is not null || _shippingSession is not null
                || HasPendingShippingSummary || _collapseBlocked;
            bool eligible = DeveloperPanelState.CanOpen(_developerToolsEnabled,
                activeSession: !_showTitle && _scenes.Current is DemoScene,
                applicationActive: IsActive,
                textCapture: _textInputAttached,
                modalOpen,
                transitionPending: _transitionInProgress || _pendingAreaTransition.HasValue || _areaFade.IsActive,
                playerDefeated: _playerCombat.Health.IsDefeated,
                playableTime: GameCalendar.IsPlayable(_simulationClock.WorldTicks));
            if (!iPressed || !eligible) return false;

            _developerPanel.Open();
            _developerPanel.SelectPage(DeveloperPanelPage.Overview);
            _developerWaitForPointerRelease = _mouseSource.IsLeftDown || _mouseSource.IsRightDown;
            _developerPointer = null;
            _input.SuppressUntilAllReleased();
            _gameplayInput.Update(modalActive: true, anyGameplayActionHeld: false);
            _simulationClock.Pause();
            _developerStatus = "Mundo pausado. I/Esc fecha; overrides aplicados ficam na sessão e não são salvos automaticamente.";
            _developerKeys = keys;
            UpdateCount++;
            base.Update(gameTime);
            _diagnostics.RecordUpdate(Stopwatch.GetElapsedTime(started),
                GC.GetAllocatedBytesForCurrentThread() - allocatedBefore);
            return true;
        }

        _simulationClock.Pause();
        _gameplayInput.Update(modalActive: true, anyGameplayActionHeld: false);
        _developerPointer = IsPresentationLayoutCurrent() && TryGetLogicalCursor(out Point cursor) ? cursor : null;
        if (_developerWaitForPointerRelease)
        {
            _developerWaitForPointerRelease = _mouseSource.IsLeftDown || _mouseSource.IsRightDown;
            if (_developerWaitForPointerRelease) _developerPointer = null;
        }

        if (iPressed || escapePressed)
        {
            CloseDeveloperPanel();
            _developerKeys = keys;
            UpdateCount++;
            base.Update(gameTime);
            _diagnostics.RecordUpdate(Stopwatch.GetElapsedTime(started),
                GC.GetAllocatedBytesForCurrentThread() - allocatedBefore);
            return true;
        }

        int buttonCount = DeveloperButtonCount(_developerPanel.Page);
        int visibleButtons = DeveloperVisibleButtonCount();
        if (tabPressed)
        {
            int next = ((int)_developerPanel.Page + (keys.IsKeyDown(Keys.LeftShift)
                || keys.IsKeyDown(Keys.RightShift) ? DeveloperPageLabels.Length - 1 : 1))
                % DeveloperPageLabels.Length;
            _developerPanel.SelectPage((DeveloperPanelPage)next);
        }
        else if (upPressed) _developerPanel.MoveFocus(-1, buttonCount, visibleButtons);
        else if (downPressed) _developerPanel.MoveFocus(1, buttonCount, visibleButtons);
        else if (activatePressed && _developerPanel.FocusedControl >= 0)
        {
            if (IsDeveloperButtonEnabled(_developerPanel.FocusedControl))
                ActivateDeveloperButton(_developerPanel.FocusedControl);
            else _developerStatus = DeveloperDisabledReason(_developerPanel.FocusedControl);
        }

        if (_developerPointer is Point point)
        {
            if (_mouseSource.WheelDelta != 0)
                _developerPanel.MoveScroll(-Math.Sign(_mouseSource.WheelDelta), buttonCount, visibleButtons);
            if (_mouseSource.WasLeftPressed) HandleDeveloperClick(point, buttonCount, visibleButtons);
        }

        if (_developerPanel.PendingDays > 0) AdvanceDeveloperBatchOneDay();
        _simulationClock.Pause();
        UpdateCount++;
        base.Update(gameTime);
        _diagnostics.RecordUpdate(Stopwatch.GetElapsedTime(started),
            GC.GetAllocatedBytesForCurrentThread() - allocatedBefore);
        _developerKeys = keys;
        return true;
    }

    private void CloseDeveloperPanel()
    {
        _developerPanel.Close();
        _developerPanel.CancelAdvance();
        ApplyDeveloperVisualState(_scenes.Current as DemoScene);
        _input.SuppressUntilAllReleased();
        _suppressInputUntilRelease = true;
        _gameplayInput.Update(modalActive: true, anyGameplayActionHeld: false);
        _simulationClock.Pause();
        _developerPointer = null;
        _developerWaitForPointerRelease = true;
        _developerStatus = _developerDirty
            ? "Painel fechado; mudanças e previews continuam na sessão, ainda sem salvar."
            : "Painel fechado; previews permanecem e o mundo retoma sem compensar o tempo pausado.";
    }

    private static int DeveloperButtonCount(DeveloperPanelPage page) => page switch
    {
        DeveloperPanelPage.Overview => DeveloperOverviewButtons.Length,
        DeveloperPanelPage.Time => DeveloperTimeButtons.Length,
        DeveloperPanelPage.Weather => DeveloperWeatherButtons.Length,
        DeveloperPanelPage.Farm => DeveloperFarmButtons.Length,
        DeveloperPanelPage.Gold => DeveloperGoldButtons.Length,
        DeveloperPanelPage.Player => DeveloperPlayerButtons.Length,
        DeveloperPanelPage.Npcs or DeveloperPanelPage.Combat => 0,
        DeveloperPanelPage.World => DeveloperWorldButtons.Length,
        DeveloperPanelPage.Engine => DeveloperEngineButtons.Length,
        _ => 0,
    };

    private int DeveloperVisibleButtonCount()
    {
        Rectangle panel = DeveloperPanelBounds();
        return Math.Max(1, (panel.Bottom - 27 - DeveloperButtonsTop()) / 17);
    }

    private static string DeveloperButtonLabel(DeveloperPanelPage page, int index) => page switch
    {
        DeveloperPanelPage.Overview => DeveloperOverviewButtons[index],
        DeveloperPanelPage.Time => DeveloperTimeButtons[index],
        DeveloperPanelPage.Weather => DeveloperWeatherButtons[index],
        DeveloperPanelPage.Farm => DeveloperFarmButtons[index],
        DeveloperPanelPage.Gold => DeveloperGoldButtons[index],
        DeveloperPanelPage.Player => DeveloperPlayerButtons[index],
        DeveloperPanelPage.World => DeveloperWorldButtons[index],
        DeveloperPanelPage.Engine => DeveloperEngineButtons[index],
        _ => "",
    };

    private void HandleDeveloperClick(Point point, int buttonCount, int visibleButtons)
    {
        Rectangle panel = DeveloperPanelBounds();
        if (!panel.Contains(point)) return;
        Rectangle close = new(panel.Right - 17, panel.Y + 5, 12, 12);
        if (close.Contains(point)) { CloseDeveloperPanel(); return; }

        Rectangle nav = DeveloperNavBounds();
        if (nav.Contains(point))
        {
            int page = (point.Y - nav.Y) / 17;
            if ((uint)page < DeveloperPageLabels.Length)
                _developerPanel.SelectPage((DeveloperPanelPage)page);
            return;
        }

        int visibleIndex = (point.Y - DeveloperButtonsTop()) / 17;
        int target = _developerPanel.ScrollOffset + visibleIndex;
        Rectangle button = DeveloperButtonBounds(visibleIndex);
        if (buttonCount > 0 && visibleIndex >= 0 && visibleIndex < visibleButtons
            && target < buttonCount && button.Contains(point))
        {
            _developerPanel.SetFocusedControl(target, buttonCount, visibleButtons);
            if (IsDeveloperButtonEnabled(target)) ActivateDeveloperButton(target);
            else _developerStatus = DeveloperDisabledReason(target);
        }
    }

    internal static Wallet? TryCreateDeveloperGoldGrant(Wallet wallet, long amount, long worldTicks,
        out string error)
    {
        ArgumentNullException.ThrowIfNull(wallet);
        error = "";
        if (amount <= 0)
        {
            error = "Cheat recusado: valor do ouro precisa ser positivo.";
            return null;
        }
        if (worldTicks < 0)
        {
            error = "Cheat recusado: instante do mundo inválido.";
            return null;
        }
        if (wallet.Revision == long.MaxValue)
        {
            error = "Cheat recusado: revisão da carteira esgotada.";
            return null;
        }
        if ((Int128)wallet.Gold + amount > wallet.MaximumGold)
        {
            error = $"Cheat recusado: teto de {FormatDeveloperGold(wallet.MaximumGold)}g seria ultrapassado.";
            return null;
        }
        var transaction = new WalletTransaction(
            $"developer-gold:{wallet.Revision + 1}",
            WalletTransactionType.AdministrativeAdjustment,
            "devtools-gold",
            amount,
            worldTicks,
            Channel: "developer-tools",
            Metadata: "cheat=add-gold");
        WalletTransactionOutcome outcome = wallet.TryRecord(transaction, out Wallet? updated, out _);
        if (outcome == WalletTransactionOutcome.Applied && updated is not null) return updated;
        error = outcome == WalletTransactionOutcome.Duplicate
            ? "Cheat recusado: chave idempotente já registrada; carteira preservada."
            : "Cheat recusado pela validação da carteira; estado preservado.";
        return null;
    }

    private static string FormatDeveloperGold(long amount) =>
        amount.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');

    private void ActivateDeveloperButton(int index)
    {
        DemoScene? scene = _scenes.Current as DemoScene;
        switch (_developerPanel.Page)
        {
            case DeveloperPanelPage.Overview:
                if (index == 0 && scene is not null) SaveScene(scene);
                else if (index is 1 or 2) WarpToArea(index == 1 ? "farm" : "farmhouse");
                break;
            case DeveloperPanelPage.Time:
                switch (index)
                {
                    case 0: StepDeveloperClockTenMinutes(); break;
                    case 1: ApplyTimeOverride(-10 * TimeSpan.TicksPerMinute); break;
                    case 2: ApplyTimeOverride(TimeSpan.TicksPerHour); break;
                    case 3: ApplyTimeOverride(-TimeSpan.TicksPerHour); break;
                    case 4: ApplyDateOverride(1); break;
                    case 5: ApplyDateOverride(-1); break;
                    case 6: StartDeveloperAdvance(1); break;
                    case 7: StartDeveloperAdvance(3); break;
                    case 8: RewindDeveloperDay(); break;
                    case 9: _developerPanel.CancelAdvance(); _developerStatus = "Avanço cancelado na fronteira entre dias."; break;
                    case 10: RestoreDeveloperCheckpoint(); break;
                }
                break;
            case DeveloperPanelPage.Weather:
                if (index == 0)
                {
                    _developerWeatherPreview = _developerWeatherPreview.HasValue
                        ? (WeatherKind)(((int)_developerWeatherPreview.Value + 1) % DeveloperWeatherLabels.Length)
                        : WeatherKind.Sunny;
                    _developerStatus = $"Preview visual selecionado: {ValleyWeather.Label(_developerWeatherPreview.Value)}; ainda não aplicado ao clima do mundo.";
                }
                else if (index == 1)
                {
                    ApplyDeveloperWeatherOverride(tomorrow: false);
                }
                else if (index == 2) ApplyDeveloperWeatherOverride(tomorrow: true);
                else if (index == 3)
                {
                    _developerWeatherPreview = null;
                    _developerStatus = "Preview climático removido; clima aplicado permanece no mundo.";
                }
                else if (index == 4) UndoDeveloperWeatherOverride();
                break;
            case DeveloperPanelPage.Farm:
                if (index == 0)
                {
                    _developerSeasonPreview = _developerSeasonPreview.HasValue
                        ? (_developerSeasonPreview.Value + 1) % GameCalendar.SeasonsPerYear : 0;
                    ApplyDeveloperVisualState(scene);
                    _developerStatus = $"Preview visual de {_configuration.Text.SeasonNames[_developerSeasonPreview.Value]}; calendário e cultivos intactos.";
                }
                else if (index == 1)
                {
                    _developerSeasonPreview = null;
                    ApplyDeveloperVisualState(scene);
                    _developerStatus = "Preview sazonal removido.";
                }
                else if (index == 2)
                {
                    int current = _developerClockPreviewOffset is long offset
                        ? Array.IndexOf(DeveloperPreviewTimeOffsets, offset) : -1;
                    _developerClockPreviewOffset = DeveloperPreviewTimeOffsets[(current + 1) % DeveloperPreviewTimeOffsets.Length];
                    long previewTicks = GameCalendar.DayStart(_simulationClock.WorldTicks) + _developerClockPreviewOffset.Value;
                    _developerStatus = $"Preview visual de hora: {GameCalendar.FormatTime(previewTicks)}; relógio e calendário não alterados.";
                }
                else if (index == 3)
                {
                    _developerClockPreviewOffset = null;
                    _developerStatus = "Preview de hora removido.";
                }
                else if (index == 4)
                {
                    int added = 0;
                    foreach (string itemId in new[] { "sprinklerBasic", "sprinklerQuality", "sprinklerIridium" })
                        added += _farming!.Inventory.Add(itemId, 1, _farming.Items);
                    _developerStatus = added == 3
                        ? "Sandbox: um aspersor de cada tipo concedido ao inventário."
                        : "Não foi possível conceder todos os aspersores; libere espaço no inventário.";
                }
                else if (index == 5)
                {
                    _greenhouse = _greenhouse.Unlock();
                    _developerDirty = true;
                    _developerStatus = "Sandbox: estufa desbloqueada somente neste save de teste.";
                }
                break;
            case DeveloperPanelPage.Gold:
                if ((uint)index >= (uint)DeveloperGoldAmounts.Length) break;
                long goldAmount = DeveloperGoldAmounts[index];
                Wallet? grantedWallet = TryCreateDeveloperGoldGrant(_wallet, goldAmount,
                    _simulationClock.WorldTicks, out string goldError);
                if (grantedWallet is null)
                {
                    _developerStatus = goldError;
                    break;
                }
                try { _developerCheckpoint ??= CaptureDeveloperSnapshot(); }
                catch (Exception exception) when (exception is ArgumentException or InvalidDataException
                    or InvalidOperationException or JsonException)
                { _developerStatus = $"Cheat de ouro bloqueado: checkpoint indisponível ({exception.Message})."; break; }
                long goldBefore = _wallet.Gold;
                _wallet = grantedWallet;
                RefreshEconomyHud();
                _developerDirty = true;
                _developerStatus = $"Cheat +{FormatDeveloperGold(goldAmount)}g: {FormatDeveloperGold(goldBefore)} → {FormatDeveloperGold(_wallet.Gold)}; salve o sandbox.";
                break;
            case DeveloperPanelPage.Player:
                if (index == 0)
                {
                    try { _developerCheckpoint ??= CaptureDeveloperSnapshot(); }
                    catch (Exception exception) when (exception is ArgumentException or InvalidDataException
                        or InvalidOperationException or JsonException)
                    { _developerStatus = $"Cura bloqueada: checkpoint indisponível ({exception.Message})."; break; }
                    int before = _playerCombat.Health.CurrentHealth;
                    _playerCombat.RestoreFull();
                    _developerDirty = before != _playerCombat.Health.CurrentHealth || _developerDirty;
                    _developerStatus = $"HP de teste: {before} → {_playerCombat.Health.CurrentHealth}; sandbox alterado, sem gravação automática.";
                }
                else
                {
                    _uiState.MoveHotbar(index == 1 ? -1 : 1);
                    _developerStatus = $"Hotbar selecionada: {_uiState.HotbarSelection.Index + 1}/{Inventory.SlotCount}.";
                }
                break;
            case DeveloperPanelPage.World:
                if (index is 0 or 1) WarpToArea(index == 0 ? "farm" : "farmhouse");
                else if (scene is not null)
                {
                    _developerCollisionOverlay = !_developerCollisionOverlay;
                    scene.SetCollisionOverlay(_developerCollisionOverlay);
                    _developerStatus = _developerCollisionOverlay
                        ? "Overlay de colisão ativo; somente apresentação."
                        : "Overlay de colisão desativado.";
                }
                break;
            case DeveloperPanelPage.Engine:
                if (index == 0 && scene is not null)
                {
                    _developerCollisionOverlay = !_developerCollisionOverlay;
                    scene.SetCollisionOverlay(_developerCollisionOverlay);
                    _developerStatus = _developerCollisionOverlay
                        ? "Overlay de colisão ativo; somente apresentação."
                        : "Overlay de colisão desativado.";
                }
                break;
        }
    }

    private void StartDeveloperAdvance(int days)
    {
        if (_scenes.Current is DemoScene scene && !scene.CanCaptureDeveloperSnapshot)
        {
            _developerStatus = "Avanço/rewind bloqueado: HP do boneco ou IA de combate não pode ser restaurada integralmente pelo save atual.";
            return;
        }
        if (_developerPanel.StartAdvance(days))
            _developerStatus = $"Processando {days} transição(ões) diária(s) canônica(s), uma por vez.";
        else _developerStatus = "Avanço diário indisponível ou já em execução.";
    }

    private void AdvanceDeveloperBatchOneDay()
    {
        if (!_developerPanel.IsOpen || _developerPanel.PendingDays <= 0) return;
        bool transitioned = TryStartDayTransition(voluntarySleep: true);
        if (!transitioned)
        {
            _developerPanel.CancelAdvance();
            _developerStatus = "Avanço interrompido; o estado atual foi mantido pela transação canônica.";
            return;
        }
        _developerPanel.CompleteDay();
        _developerStatus = _developerPanel.PendingDays == 0
            ? $"Transição diária concluída. {_developerSnapshots.Count} dia(s) disponível(is) para rewind."
            : $"Dia {_developerPanel.CompletedDays}/{_developerPanel.RequestedDays} concluído; próximo dia será processado no update seguinte.";
    }

    private void StepDeveloperClockTenMinutes()
    {
        DemoScene? scene = _scenes.Current as DemoScene;
        if (scene is null || DayTransitionPlanner.RequiresCollapse(_simulationClock.WorldTicks))
        {
            _developerStatus = "Step de relógio indisponível fora do dia jogável.";
            return;
        }
        try
        {
            _simulationClock.Resume();
            _simulationClock.Advance(TimeSpan.FromSeconds(7));
            SimulationDispatchResult dispatch = _simulationScheduler.ProcessDue(_simulationClock.WorldTicks);
            if (dispatch.HasMoreDueEvents)
                throw new InvalidOperationException("O scheduler excedeu o limite de eventos do step.");
            _npcRoster!.Advance(_simulationClock.WorldTicks, scene.AreaId);
            _ = DemoTemporalProgression.Reconcile(scene.AreaState, _simulationClock.WorldTicks);
            RefreshCalendarText(force: true);
            _developerDirty = true;
            _developerStatus = "+10 minutos processados pelo relógio, scheduler, agendas de NPC e reconciliação temporal; ações contínuas pausadas.";
            if (DayTransitionPlanner.RequiresCollapse(_simulationClock.WorldTicks))
            {
                if (!TryStartDayTransition(voluntarySleep: false))
                    _developerStatus = "Step atingiu 26:00, mas a transição canônica falhou; consulte o status do save sandbox.";
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or OverflowException)
        {
            _developerStatus = $"Step interrompido: {exception.Message}";
        }
        finally { _simulationClock.Pause(); }
    }

    private void ApplyTimeOverride(long deltaTicks)
    {
        long current = _simulationClock.WorldTicks;
        long intraday = GameCalendar.TicksIntoDay(current);
        long nextIntraday;
        try { nextIntraday = checked(intraday + deltaTicks); }
        catch (OverflowException) { _developerStatus = "Horário fora do limite representável."; return; }
        if (nextIntraday < 0 || nextIntraday >= GameCalendar.PlayableTicks)
        {
            _developerStatus = "Override recusado: o horário deve permanecer entre 06:00 e antes de 26:00 no dia atual.";
            return;
        }
        ApplyTemporalOverride(checked(GameCalendar.DayStart(current) + nextIntraday), "TIME OVERRIDE — NOT SIMULATED");
    }

    private void ApplyDateOverride(int dayDelta)
    {
        if (dayDelta is not (-1 or 1)) throw new ArgumentOutOfRangeException(nameof(dayDelta));
        long current = _simulationClock.WorldTicks;
        long target;
        try { target = checked(current + (long)dayDelta * GameCalendar.DayLengthTicks); }
        catch (OverflowException) { _developerStatus = "Data fora do limite representável."; return; }
        if (!GameCalendar.IsPlayable(target))
        {
            _developerStatus = "Override de data recusado: o horário alvo ficaria fora da janela 06:00–26:00.";
            return;
        }

        DemoSaveData currentState;
        try { currentState = CaptureGameState((DemoScene)_scenes.Current!); }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or JsonException)
        { _developerStatus = $"Override bloqueado: não foi possível validar o estado atual ({exception.Message})."; return; }

        DemoSaveData? candidate = TryCreateDateOverrideCandidate(currentState, target, out string error);
        if (candidate is null)
        {
            _developerStatus = error;
            return;
        }
        ApplyDomainOverride(candidate, "DATE/TIME OVERRIDE — NOT SIMULATED; clima determinístico ajustado para a data, sem efeitos retroativos.");
    }

    /// <summary>
    /// Prepara um candidato validável de override de data. O dia alvo não simula efeitos
    /// agrícolas retroativos: solo e árvores apenas acompanham o dia canônico para que a
    /// próxima transição diária avance a partir dele sem estado temporal contraditório.
    /// </summary>
    internal static DemoSaveData? TryCreateDateOverrideCandidate(DemoSaveData currentState,
        long targetTicks, out string error)
    {
        ArgumentNullException.ThrowIfNull(currentState);
        error = string.Empty;
        if (!GameCalendar.IsPlayable(targetTicks))
        {
            error = "Override de data recusado: o horário alvo ficaria fora da janela 06:00–26:00.";
            return null;
        }
        long targetDay = GameCalendar.DayIndex(targetTicks);
        if (currentState.Weather is null || currentState.Farming is null
            || currentState.Farming.LastProcessedDay > targetDay
            || currentState.FruitTrees?.LastAdvancedDay is long lastAdvancedDay && lastAdvancedDay > targetDay
            || currentState.Areas?.Any(area => area.LastProcessedWorldTicks > targetTicks) == true)
        {
            error = "Override recusado: farming ou progresso temporal já foi processado além da data alvo.";
            return null;
        }

        ValleyWeather nextWeather;
        try { nextWeather = WeatherForDate(currentState.Weather, targetDay); }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            error = $"Override recusado: clima determinístico indisponível ({exception.Message}).";
            return null;
        }
        if (nextWeather.IsRainy && HasDryTilledSoil(currentState.Farming))
        {
            error = "Override recusado: a previsão determinística seria chuvosa e invalidaria o solo salvo sem aplicar consequências.";
            return null;
        }
        return currentState with
        {
            WorldTime = currentState.WorldTime with { WorldTicks = targetTicks, RateRemainder = 0 },
            Farming = currentState.Farming with { LastProcessedDay = targetDay },
            FruitTrees = currentState.FruitTrees is null
                ? null
                : currentState.FruitTrees with { LastAdvancedDay = targetDay },
            Weather = nextWeather,
        };
    }

    private static ValleyWeather WeatherForDate(ValleyWeather current, long targetDay)
    {
        uint seed = current.Seed;
        for (int attempt = 0; attempt < 100_000; attempt++)
        {
            uint candidate = unchecked(seed + (uint)attempt);
            if (candidate == 0) continue;
            ValleyWeather weather = ValleyWeather.Create(candidate, targetDay);
            if (!weather.IsRainy) return weather;
        }
        // Datas fixas de chuva/tempestade não têm semente seca; usa o clima determinístico
        // canônico da própria data para que a rejeição de solo seco aconteça acima.
        return ValleyWeather.Create(seed, targetDay);
    }

    private static bool HasDryTilledSoil(FarmingStateSaveData farming) =>
        farming.Areas?.Any(area => area.Tiles.Any(tile => tile.IsTilled && !tile.IsWatered)) == true;

    private void ApplyTemporalOverride(long targetTicks, string label)
    {
        if (targetTicks < _simulationClock.WorldTicks)
        {
            DemoSaveData state;
            try { state = CaptureGameState((DemoScene)_scenes.Current!); }
            catch (Exception exception) when (exception is ArgumentException or InvalidDataException or JsonException)
            { _developerStatus = $"Override bloqueado: snapshot inválido ({exception.Message})."; return; }
            if (state.Areas!.Any(area => area.LastProcessedWorldTicks > targetTicks))
            {
                _developerStatus = "Override recusado: uma área já processou tempo além do alvo.";
                return;
            }
        }
        try
        {
            DemoSaveData state = CaptureGameState((DemoScene)_scenes.Current!);
            state = state with { WorldTime = state.WorldTime with { WorldTicks = targetTicks, RateRemainder = 0 } };
            ApplyDomainOverride(state, label);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or InvalidOperationException or JsonException)
        { _developerStatus = $"Override recusado; estado preservado: {exception.Message}"; }
    }

    private void ApplyDomainOverride(DemoSaveData candidate, string label)
    {
        DeveloperSnapshot checkpoint;
        try { checkpoint = _developerCheckpoint ?? CaptureDeveloperSnapshot(); }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or InvalidOperationException or JsonException)
        { _developerStatus = $"Override bloqueado: checkpoint incompleto ({exception.Message})."; return; }

        bool restored;
        try
        {
            restored = RestoreLoadedData(candidate, notifyInvalid: false, clearDeveloperHistory: false,
                hotbarIndex: _uiState.HotbarSelection.Index, useSavedAudio: true);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException
            or InvalidOperationException or JsonException)
        {
            _developerStatus = $"Override inválido; estado atual preservado: {exception.Message}";
            return;
        }
        if (!restored)
        {
            _developerStatus = "Override inválido; estado atual preservado.";
            return;
        }
        _developerCheckpoint = checkpoint;
        _developerWeatherCheckpoint = null;
        _developerSnapshots.Clear();
        _developerOverrideUnsimulated = true;
        _developerDirty = true;
        _developerStatus = label;
        _simulationClock.Pause();
    }

    private void RewindDeveloperDay()
    {
        DeveloperSnapshot? snapshot = _developerSnapshots.Latest;
        if (snapshot is null)
        {
            _developerStatus = "Rewind indisponível: não há snapshot de transição diária nesta sessão.";
            return;
        }
        if (!RestoreDeveloperSnapshot(snapshot, requireLatest: true)) return;
        _developerSnapshots.RemoveLatest(snapshot);
        _developerCheckpoint = null;
        _developerDirty = true;
        _developerStatus = $"Rewind validado por hash. {_developerSnapshots.Count} dia(s) continuam disponíveis; save em disco não foi revertido.";
    }

    private void RestoreDeveloperCheckpoint()
    {
        if (_developerCheckpoint is not DeveloperSnapshot checkpoint)
        {
            _developerStatus = "Checkpoint indisponível; um override reversível ainda não foi aplicado.";
            return;
        }
        if (!RestoreDeveloperSnapshot(checkpoint, requireLatest: false)) return;
        _developerCheckpoint = null;
        _developerDirty = true;
        _developerStatus = "Checkpoint de sessão restaurado e hash canônico validado; save não alterado.";
    }

    private bool RestoreDeveloperSnapshot(DeveloperSnapshot snapshot, bool requireLatest)
    {
        if (!snapshot.Validate(_developerSessionId, DeveloperProfileIdentity))
        {
            _developerStatus = "Restore bloqueado: snapshot corrompido, de outra sessão ou perfil.";
            return false;
        }
        DeveloperSnapshot rollback;
        try { rollback = CaptureDeveloperSnapshot(); }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or InvalidOperationException or JsonException)
        { _developerStatus = $"Restore bloqueado: estado atual não pode ser capturado ({exception.Message})."; return false; }

        bool oldCombatDemo = _combatDemo;
        try
        {
            _combatDemo = snapshot.CombatDemo;
            if (!RestoreLoadedData(snapshot.State, notifyInvalid: false, clearDeveloperHistory: false,
                hotbarIndex: snapshot.HotbarIndex, npcRuntimeStates: snapshot.NpcRuntimeStates,
                useSavedAudio: true))
                throw new InvalidDataException("O candidato não passou pela validação/restauração oficial.");
            ((DemoScene)_scenes.Current!).Camera.Zoom = snapshot.CameraZoom;
            _collapseBlocked = snapshot.CollapseBlocked;
            _simulationClock.RestoreState(snapshot.CapturedClock);
            _developerOverrideUnsimulated = snapshot.TemporalOverrideUnsimulated;
            ResetSimulationScheduler();
            RefreshCalendarText(force: true);
            DeveloperSnapshot restored = CaptureDeveloperSnapshot();
            if (!string.Equals(restored.Hash, snapshot.Hash, StringComparison.Ordinal))
                throw new InvalidDataException("O hash canônico após restore diverge do snapshot.");
            _simulationClock.Pause();
            _developerDirty = true;
            _developerWeatherCheckpoint = null;
            _developerStatus = "Snapshot restaurado e hash canônico validado.";
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or InvalidOperationException or JsonException)
        {
            _developerStatus = $"Restore rejeitado ({exception.Message}); recuperando estado anterior.";
            try
            {
                _combatDemo = rollback.CombatDemo;
                if (!RestoreLoadedData(rollback.State, notifyInvalid: false, clearDeveloperHistory: false,
                    hotbarIndex: rollback.HotbarIndex, npcRuntimeStates: rollback.NpcRuntimeStates,
                    useSavedAudio: true))
                    throw new InvalidDataException("Rollback não validou.");
                ((DemoScene)_scenes.Current!).Camera.Zoom = rollback.CameraZoom;
                _collapseBlocked = rollback.CollapseBlocked;
                _simulationClock.RestoreState(rollback.CapturedClock);
                _developerOverrideUnsimulated = rollback.TemporalOverrideUnsimulated;
                ResetSimulationScheduler();
                _simulationClock.Pause();
            }
            catch (Exception rollbackError) when (rollbackError is ArgumentException or InvalidDataException or InvalidOperationException or JsonException)
            {
                _developerStatus = $"FALHA CRÍTICA: restore e rollback rejeitados ({rollbackError.Message}).";
            }
            _combatDemo = oldCombatDemo;
            return false;
        }
    }

    /// <summary>
    /// Captura opcional do snapshot de transição. Uma falha é devolvida para que o chamador
    /// decida entre bloquear o sono voluntário ou seguir com o colapso obrigatório.
    /// </summary>
    internal static DeveloperTransitionSnapshotAttempt CaptureDeveloperTransitionSnapshot(
        bool enabled, Func<DeveloperSnapshot> capture)
    {
        if (!enabled) return default;
        ArgumentNullException.ThrowIfNull(capture);
        try
        {
            DeveloperSnapshot snapshot = capture();
            if (!snapshot.Validate(snapshot.SessionId, snapshot.ProfileIdentity))
                throw new InvalidDataException("Snapshot de desenvolvimento inválido.");
            return new(snapshot, null);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException
            or InvalidOperationException or JsonException)
        {
            return new(null, exception.Message);
        }
    }

    private DeveloperSnapshot CaptureDeveloperSnapshot()
    {
        if (_scenes.Current is not DemoScene scene)
            throw new InvalidOperationException("Não existe uma cena jogável para capturar.");
        if (scene.IsPlayerAttacking || scene.IsPlayerGuarding || scene.IsPlayerRecoiling)
            throw new InvalidOperationException("Ação transitória de combate ativa; o snapshot seria incompleto.");
        if (!scene.CanCaptureDeveloperSnapshot)
            throw new InvalidOperationException("HP do boneco de treino ou IA de inimigo ativa não está coberta pelo contrato de save.");
        if (_playerCombat.IsInvulnerable || _playerCombat.GuardCooldownRemaining > TimeSpan.Zero || _playerCombat.IsHitFlashing)
            throw new InvalidOperationException("Cooldown/transiente de combate ativo; aguarde estabilizar antes do snapshot.");
        SimulationClockState clock = _simulationClock.CaptureState();
        DemoSaveData state = CaptureGameState(scene, allowCollapseClock: true);
        return DeveloperSnapshot.Create(_developerSessionId, DeveloperProfileIdentity, state,
            _npcRoster!.CaptureRuntimeStates(), clock,
            _uiState.HotbarSelection.Index, scene.Camera.Zoom, _collapseBlocked,
            _combatDemo, _developerOverrideUnsimulated);
    }

    private void WarpToArea(string areaId)
    {
        int target = Array.FindIndex(_maps, map => string.Equals(map.Id, areaId, StringComparison.Ordinal));
        if (target < 0)
        {
            _developerStatus = $"Área indisponível: '{areaId}' não está registrada no AreaGraph.";
            return;
        }
        string spawn = _maps[target].Spawns.ContainsKey("start") ? "start"
            : _maps[target].Spawns.Keys.FirstOrDefault() ?? string.Empty;
        if (spawn.Length == 0)
        {
            _developerStatus = $"Área indisponível: '{areaId}' não declara um spawn seguro.";
            return;
        }
        try
        {
            DemoScene scene = CreateScene(spawn, sceneIndex: target);
            PrepareSceneActivation(scene);
            PublishScene(scene, target, alreadyPrepared: true);
            _developerDirty = true;
            _developerStatus = $"Warp de diagnóstico para {areaId}/{spawn}; spawn autorado e validado pelo mapa.";
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidDataException or InvalidOperationException)
        { _developerStatus = $"Warp recusado; cena atual preservada: {exception.Message}"; }
    }

    private void DrawDeveloperPanel(SpriteRenderer renderer)
    {
        Rectangle panel = DeveloperPanelBounds();
        Rectangle nav = DeveloperNavBounds();
        renderer.DrawRectangle(_uiState.LogicalBounds, Color.Black * .62f);
        MenuFrame(renderer, panel, Paper, false);
        MenuText(renderer, $"DEVELOPER TOOLS  ·  0.2.9  ·  {DeveloperBuildLabel}", panel.X + 8, panel.Y + 5);
        MenuText(renderer, "sandbox", panel.Right - TextWidth("sandbox") - 22, panel.Y + 5, MutedInk);
        MenuFrame(renderer, new Rectangle(panel.Right - 17, panel.Y + 4, 12, 12), new Color(186, 99, 71), true);
        CenterMenuText(renderer, "X", new Rectangle(panel.Right - 17, panel.Y + 4, 12, 12), LightPaper);
        renderer.DrawRectangle(new Rectangle(panel.X + 6, panel.Y + 20, panel.Width - 12, 1), GoldEdge);

        for (int index = 0; index < DeveloperPageLabels.Length; index++)
        {
            Rectangle tab = new(nav.X, nav.Y + index * 17, nav.Width, 15);
            bool selected = (int)_developerPanel.Page == index;
            MenuFrame(renderer, tab, selected ? LightPaper : TintPaper, selected);
            MenuText(renderer, DeveloperPageLabels[index], tab.X + 4, tab.Y + 2, Ink);
        }
        renderer.DrawRectangle(new Rectangle(nav.Right + 3, panel.Y + 25, 1, panel.Height - 31), GoldEdge);

        Rectangle body = DeveloperBodyBounds();
        MenuText(renderer, DeveloperPageTitle(_developerPanel.Page), body.X, panel.Y + 24, Ink);
        DrawDeveloperPage(renderer, body, panel);

        string status = _developerDirty ? "● DIRTY · não salvo" : "○ limpo";
        MenuText(renderer, status, panel.X + 8, panel.Bottom - 21, _developerDirty ? new Color(151, 66, 52) : MutedInk);
        string keyStatus = _developerStatus.Length > 60 ? _developerStatus[..60] : _developerStatus;
        MenuText(renderer, keyStatus, panel.X + 8, panel.Bottom - 10, MutedInk);
    }

    private void DrawDeveloperPage(SpriteRenderer renderer, Rectangle body, Rectangle panel)
    {
        DemoScene? scene = _scenes.Current as DemoScene;
        long ticks = _simulationClock.WorldTicks;
        GameDate date = GameDate.FromDayIndex(GameCalendar.DayIndex(ticks));
        GameDate nextDate = GameDate.FromDayIndex(GameCalendar.DayIndex(ticks) + 1);
        int line = Math.Max(10, _font!.LineSpacing - 2);
        int y = panel.Y + 41;
        switch (_developerPanel.Page)
        {
            case DeveloperPanelPage.Overview:
                DrawDeveloperLine(renderer, body, ref y, line, $"Área: {scene?.AreaId ?? "—"}   Perfil: {_selectedSlot?.Id ?? "direto"}");
                DrawDeveloperLine(renderer, body, ref y, line, $"{_configuration.Text.SeasonNames[date.SeasonIndex]} {date.Day}, Ano {date.Year}  {GameCalendar.FormatTime(ticks)}");
                DrawDeveloperLine(renderer, body, ref y, line, $"Clima: {ValleyWeather.Label(_weather.Today)} · amanhã {ValleyWeather.Label(_weather.Tomorrow)}");
                DrawDeveloperLine(renderer, body, ref y, line, scene is null ? "Jogador: —" : $"Jogador: {scene.PlayerPosition.X:0},{scene.PlayerPosition.Y:0}  HP {scene.PlayerHealth.CurrentHealth}/{scene.PlayerHealth.MaximumHealth}");
                DrawDeveloperLine(renderer, body, ref y, line, $"10 min / 7 s  ·  snapshots rewind {_developerSnapshots.Count}/7");
                DrawDeveloperButtons(renderer, body, panel);
                break;
            case DeveloperPanelPage.Time:
                DrawDeveloperLine(renderer, body, ref y, line, $"Ano {date.Year} · {_configuration.Text.SeasonNames[date.SeasonIndex]} · dia {date.Day}/28");
                DrawDeveloperLine(renderer, body, ref y, line, $"Hora {GameCalendar.FormatTime(ticks)}  ·  ticks {ticks.ToString(CultureInfo.InvariantCulture)}");
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"Próxima virada 26:00 → dia {nextDate.Day}, {_configuration.Text.SeasonNames[nextDate.SeasonIndex]} {nextDate.Year}");
                DrawDeveloperLine(renderer, body, ref y, line, "Ritmo 10 min / 7 s · dia da semana não implementado");
                DrawDeveloperLine(renderer, body, ref y, line, _developerOverrideUnsimulated ? "DATE/TIME OVERRIDE — NOT SIMULATED" : "Step +10 min processa relógio e scheduler");
                DrawDeveloperButtons(renderer, body, panel);
                break;
            case DeveloperPanelPage.Weather:
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"Hoje: {ValleyWeather.Label(_weather.Today)}{(_weather.TodayOverridden ? " · override" : "")}");
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"Amanhã: {ValleyWeather.Label(_weather.Tomorrow)}{(_weather.TomorrowOverridden ? " · override" : "")} · {DeveloperSeasonLabels[date.SeasonIndex]}");
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"Preview/seleção: {(_developerWeatherPreview is WeatherKind value ? ValleyWeather.Label(value) : "nenhum")}");
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"Estado: {(_weather.TodayOverridden && !_weather.TodayEffectsApplied ? "WEATHER OVERRIDE — NOT SIMULATED" : _weather.TomorrowOverridden ? "previsão aguarda virada canônica" : "sem override de domínio")}");
                DrawDeveloperLine(renderer, body, ref y, line, "Chuva aplicada só na virada canônica.");
                DrawDeveloperLine(renderer, body, ref y, line, "Salvar sandbox grava; fechar mantém a sessão.");
                DrawDeveloperButtons(renderer, body, panel);
                break;
            case DeveloperPanelPage.Farm:
                DrawDeveloperLine(renderer, body, ref y, line, $"Farming: {_farming!.State.Count} tiles alterados · último dia {_farming.LastProcessedDay}");
                DrawDeveloperLine(renderer, body, ref y, line, $"Recursos: {_worldResources!.States.Count} · baús: {_chestStore!.Count}");
                DrawDeveloperLine(renderer, body, ref y, line, $"Inventário: {_farming.Inventory.Slots.Count(slot => !slot.IsEmpty)}/{_farming.Inventory.Slots.Count} slots usados");
                string npc = _npcRoster!.Actors.Count == 0 ? "nenhum" :
                    $"{_npcRoster.Actors[0].Id}/{_npcRoster.Actors[0].CurrentAreaId} @ {_npcRoster.Actors[0].Position.X:0},{_npcRoster.Actors[0].Position.Y:0}";
                DrawDeveloperLine(renderer, body, ref y, line, $"NPCs: {_npcRoster.Actors.Count} · primeiro {npc}");
                string crop = "sem tile selecionado";
                if (scene?.AreaId == "farm" && scene.SelectedTarget is TileTarget selected)
                {
                    FarmTileState tile = _farming.State.GetTile(scene.AreaId,
                        selected.TilePosition.X, selected.TilePosition.Y);
                    string cropState = tile.Crop is CropState planted
                        ? $"{planted.CropId} fase {planted.Phase}, {planted.DaysInPhase}d"
                        : "sem cultivo";
                    crop = $"({selected.TilePosition.X},{selected.TilePosition.Y}) {(tile.IsTilled ? "arado" : "não arado")}, {(tile.IsWatered ? "úmido" : "seco")}, {cropState}";
                }
                DrawDeveloperLine(renderer, body, ref y, line, $"Tile: {crop}");
                string resource = "nenhum recurso bloqueante no tile";
                if (scene?.AreaId == "farm" && scene.SelectedTarget is TileTarget resourceTarget
                    && _worldResources!.TryGetAt(scene.AreaId, resourceTarget.TilePosition.X,
                        resourceTarget.TilePosition.Y, out ResourceState? selectedResource)
                    && selectedResource is not null)
                {
                    resource = $"{selectedResource.Instance.Id} · {selectedResource.Stage} · "
                        + $"HP {selectedResource.RemainingHits} · colisão {selectedResource.Blocks}";
                }
                DrawDeveloperLine(renderer, body, ref y, line, $"Recurso selecionado: {resource}");
                string combat = scene?.FirstEnemy is GreenGel enemy
                    ? $"HP inimigo {enemy.Health.CurrentHealth}/{enemy.Health.MaximumHealth} · hits {scene.SwordHits}"
                    : scene?.HasCombatArea == true ? "encontro diagnóstico ativo" : "sem encontro diagnóstico";
                DrawDeveloperLine(renderer, body, ref y, line, $"Combate: {combat}");
                DrawDeveloperLine(renderer, body, ref y, line, $"Preview: estação {(_developerSeasonPreview is int season ? DeveloperSeasonLabels[season] : "off")}, hora {(_developerClockPreviewOffset is long offset ? GameCalendar.FormatTime(GameCalendar.DayStart(ticks) + offset) : "off")}");
                DrawDeveloperButtons(renderer, body, panel);
                break;
            case DeveloperPanelPage.Gold:
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"Ouro: {FormatDeveloperGold(_wallet.Gold)}g · revisão {_wallet.Revision}");
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"Teto: {FormatDeveloperGold(_wallet.MaximumGold)}g · ganhos vitalícios {FormatDeveloperGold(_wallet.LifetimeEarnings)}g");
                WalletEntrySaveData? lastGoldEntry = _wallet.Entries.Count > 0 ? _wallet.Entries[^1] : null;
                string lastGold = lastGoldEntry is null ? "sem lançamentos"
                    : $"{lastGoldEntry.Type?.ToString() ?? "legado"} {lastGoldEntry.Delta:+#;-#;0}g";
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"Histórico: {_wallet.Entries.Count}/{Wallet.MaxLedgerEntries} · último {lastGold}");
                DrawDeveloperLine(renderer, body, ref y, line, "Cheats usam AdministrativeAdjustment no ledger real da Wallet");
                DrawDeveloperLine(renderer, body, ref y, line, "Salvar sandbox grava; fechar mantém a sessão.");
                DrawDeveloperButtons(renderer, body, panel);
                break;
            case DeveloperPanelPage.Player:
                string selectedItem = _farming!.Inventory.Slots[_uiState.HotbarSelection.Index].ItemId ?? "vazio";
                DrawDeveloperLine(renderer, body, ref y, line,
                    scene is null ? "Sessão do jogador indisponível" : $"Área {scene.AreaId} · posição {scene.PlayerPosition.X:0.0}, {scene.PlayerPosition.Y:0.0}");
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"HP {_playerCombat.Health.CurrentHealth}/{_playerCombat.Health.MaximumHealth} · hotbar {_uiState.HotbarSelection.Index + 1}/{Inventory.SlotCount}");
                DrawDeveloperLine(renderer, body, ref y, line, $"Item selecionado: {selectedItem}");
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"Inventário: {_farming.Inventory.Slots.Count(slot => !slot.IsEmpty)} posições ocupadas; ferramentas e pilhas reais");
                DrawDeveloperLine(renderer, body, ref y, line, "Cura de teste e hotbar usam estado real do sandbox");
                DrawDeveloperButtons(renderer, body, panel);
                break;
            case DeveloperPanelPage.Npcs:
                if (_npcRoster!.Actors.Count == 0)
                    DrawDeveloperLine(renderer, body, ref y, line, "Nenhum NPC registrado nas áreas carregadas.");
                foreach (DemoNpc actor in _npcRoster.Actors)
                {
                    string schedule = actor.Schedule?.CurrentEntry is NpcScheduleEntry current
                        ? $"{current.TimeLabel} → {current.AreaId} ({current.Tile.X},{current.Tile.Y})"
                        : "sem compromisso ativo";
                    DrawDeveloperLine(renderer, body, ref y, line,
                        $"{actor.Id} · {actor.CurrentAreaId} @ {actor.Position.X:0},{actor.Position.Y:0}");
                    DrawDeveloperLine(renderer, body, ref y, line,
                        $"Agenda: {schedule} · BFS {actor.NavigationStatus?.ToString() ?? "pendente"} · planos {actor.NavigationPlans}");
                }
                DrawDeveloperLine(renderer, body, ref y, line, "Diálogo: CheckAction contextual no mundo; sem edição de relação.");
                DrawDeveloperButtons(renderer, body, panel);
                break;
            case DeveloperPanelPage.World:
                DrawDeveloperLine(renderer, body, ref y, line, $"Área: {scene?.AreaId ?? "—"}  · índice {_sceneIndex}");
                DrawDeveloperLine(renderer, body, ref y, line, $"Mapa: {_maps[_sceneIndex].Map.Width}×{_maps[_sceneIndex].Map.Height} tiles");
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"Spawns: {string.Join(", ", _maps[_sceneIndex].Spawns.Keys)}");
                DrawDeveloperLine(renderer, body, ref y, line, scene is null ? "Posição: —" : $"Posição: {scene.PlayerPosition.X:0.0}, {scene.PlayerPosition.Y:0.0}");
                DrawDeveloperLine(renderer, body, ref y, line, $"Áreas registradas: {string.Join(", ", _maps.Select(map => map.Id))}");
                DrawDeveloperLine(renderer, body, ref y, line, $"Overlay de colisão: {(_developerCollisionOverlay ? "ativo" : "desligado")}; depth/nav: não implementados");
                DrawDeveloperButtons(renderer, body, panel);
                break;
            case DeveloperPanelPage.Combat:
                DrawDeveloperLine(renderer, body, ref y, line,
                    $"Treino diagnóstico: {(_combatDemo ? "ativo" : "inativo; use --combat-demo em sandbox isolado")}");
                DrawDeveloperLine(renderer, body, ref y, line,
                    scene?.FirstEnemy is GreenGel combatEnemy
                        ? $"Gel {combatEnemy.State} · HP {combatEnemy.Health.CurrentHealth}/{combatEnemy.Health.MaximumHealth} · hits {scene.SwordHits}"
                        : "Sem inimigo ativo nesta sessão.");
                DrawDeveloperLine(renderer, body, ref y, line,
                    scene?.TrainingDummyHealth is int dummyHealth
                        ? $"Boneco de treino: HP {dummyHealth}/{scene.TrainingDummyMaximumHealth}"
                        : "Boneco de treino: não implementado nesta área.");
                DrawDeveloperLine(renderer, body, ref y, line, "Dano, guarda, recoil e drops usam o combate real da sessão.");
                DrawDeveloperLine(renderer, body, ref y, line, "Transições/rewind ficam bloqueados durante combate transitório.");
                DrawDeveloperButtons(renderer, body, panel);
                break;
            case DeveloperPanelPage.Engine:
                DiagnosticsTotals totals = _diagnostics.CaptureTotals();
                double updateMs = totals.UpdateCount == 0 ? 0 : totals.UpdateTicks / (double)TimeSpan.TicksPerMillisecond / totals.UpdateCount;
                double drawMs = totals.DrawCount == 0 ? 0 : totals.DrawTicks / (double)TimeSpan.TicksPerMillisecond / totals.DrawCount;
                DrawDeveloperLine(renderer, body, ref y, line, $"Updates {totals.UpdateCount} · draws {totals.DrawCount}");
                DrawDeveloperLine(renderer, body, ref y, line, $"Média Update {updateMs:0.00} ms · Draw {drawMs:0.00} ms");
                DrawDeveloperLine(renderer, body, ref y, line, $"Aloc. acumuladas U/D: {totals.UpdateAllocatedBytes}/{totals.DrawAllocatedBytes} B");
                DrawDeveloperLine(renderer, body, ref y, line, $"Entidades {scene?.EntityCount ?? 0} · luzes {_renderer!.VisibleLights}");
                DrawDeveloperLine(renderer, body, ref y, line, $"Partículas {scene?.ActiveParticles ?? 0}/{scene?.PeakParticles ?? 0} · descartadas {scene?.DroppedParticles ?? 0}");
                DrawDeveloperLine(renderer, body, ref y, line, $"Recursos luz { _renderer.OwnedLightingResources } · áudio {_audio?.OwnedChannels ?? 0}");
                DrawDeveloperLine(renderer, body, ref y, line, "P95 e GC por frame: não medidos");
                DrawDeveloperLine(renderer, body, ref y, line, $"Colisão: {(_developerCollisionOverlay ? "overlay ativo" : "overlay desligado")}");
                DrawDeveloperButtons(renderer, body, panel);
                break;
        }
    }

    private void DrawDeveloperLine(SpriteRenderer renderer, Rectangle body, ref int y, int line, string text)
    {
        if (y + line <= DeveloperButtonsTop() - 2) MenuText(renderer, text, body.X, y, Ink);
        y += line;
    }

    private void DrawDeveloperButtons(SpriteRenderer renderer, Rectangle body, Rectangle panel)
    {
        int count = DeveloperButtonCount(_developerPanel.Page);
        int visible = DeveloperVisibleButtonCount();
        _developerPanel.SetFocusedControl(_developerPanel.FocusedControl, count, visible);
        int first = _developerPanel.ScrollOffset;
        int rows = Math.Min(visible, count - first);
        int top = DeveloperButtonsTop();
        for (int row = 0; row < rows; row++)
        {
            int index = first + row;
            Rectangle bounds = DeveloperButtonBounds(row);
            bool enabled = IsDeveloperButtonEnabled(index);
            MenuFrame(renderer, bounds, enabled ? TintPaper : DarkPaper,
                index == _developerPanel.FocusedControl || (_developerPointer is Point point && bounds.Contains(point)));
            string label = DeveloperButtonLabel(_developerPanel.Page, index);
            if (!enabled) label += " · indisponível";
            MenuText(renderer, label, bounds.X + 4, bounds.Y + 2, enabled ? Ink : MutedInk);
        }
        if (count > visible)
            MenuText(renderer, $"{first + 1}–{Math.Min(first + visible, count)}/{count}", body.Right - 42,
                panel.Bottom - 21, MutedInk);
    }

    private bool IsDeveloperButtonEnabled(int index) => _developerPanel.Page switch
    {
        DeveloperPanelPage.Overview when index == 0 => !_transitionInProgress,
        DeveloperPanelPage.Weather when index is 1 or 2 => _developerWeatherPreview.HasValue,
        DeveloperPanelPage.Weather when index == 4 => CanUndoDeveloperWeatherOverride,
        DeveloperPanelPage.Time when index is 6 or 7 => _scenes.Current is DemoScene scene && scene.CanCaptureDeveloperSnapshot,
        DeveloperPanelPage.Time when index is 8 => _developerSnapshots.Count > 0
            && _scenes.Current is DemoScene current && current.CanCaptureDeveloperSnapshot,
        DeveloperPanelPage.Time when index == 9 => _developerPanel.PendingDays > 0,
        DeveloperPanelPage.Time when index == 10 => _developerCheckpoint is not null
            && _scenes.Current is DemoScene checkpointScene && checkpointScene.CanCaptureDeveloperSnapshot,
        DeveloperPanelPage.Player when index == 0 => _playerCombat.Health.CurrentHealth < _playerCombat.Health.MaximumHealth
            && _scenes.Current is DemoScene playerScene && playerScene.CanCaptureDeveloperSnapshot,
        DeveloperPanelPage.World when index is 0 or 1 => _maps.Any(map => map.Id == (index == 0 ? "farm" : "farmhouse")),
        DeveloperPanelPage.World when index == 2 => _scenes.Current is DemoScene,
        DeveloperPanelPage.Engine when index == 0 => _scenes.Current is DemoScene,
        DeveloperPanelPage.Overview when index is 1 or 2 => _maps.Any(map => map.Id == (index == 1 ? "farm" : "farmhouse")),
        _ => true,
    };

    private string DeveloperDisabledReason(int index)
    {
        if (_developerPanel.Page == DeveloperPanelPage.Weather && index is 1 or 2)
            return "Selecione um clima no primeiro botão antes de aplicar.";
        if (_developerPanel.Page == DeveloperPanelPage.Weather && index == 4)
            return "Não há override climático reversível nesta sessão/perfil.";
        if ((_developerPanel.Page == DeveloperPanelPage.Time && index is 6 or 7 or 8 or 10)
            || (_developerPanel.Page == DeveloperPanelPage.Player && index == 0))
            return "Ação indisponível: restauração completa de combate não pode ser provada neste estado.";
        return "Ação indisponível no estado atual.";
    }

    private string DeveloperPageTitle(DeveloperPanelPage page) => page switch
    {
        DeveloperPanelPage.Overview => "Estado da sessão",
        DeveloperPanelPage.Time => "Tempo & calendário",
        DeveloperPanelPage.Weather => "Clima & preview",
        DeveloperPanelPage.Farm => "Fazenda & sistemas",
        DeveloperPanelPage.Gold => "Ouro & cheats",
        DeveloperPanelPage.Player => "Jogador & ferramentas",
        DeveloperPanelPage.Npcs => "NPCs & agendas",
        DeveloperPanelPage.World => "Mundo & áreas",
        DeveloperPanelPage.Combat => "Combate diagnóstico",
        DeveloperPanelPage.Engine => "Engine diagnostics",
        _ => "Developer Tools",
    };

    private Rectangle DeveloperPanelBounds()
    {
        Point size = _uiState.LogicalSize;
        int width = Math.Min(438, size.X - 12);
        int height = Math.Min(248, size.Y - 12);
        return new Rectangle((size.X - width) / 2, (size.Y - height) / 2, width, height);
    }

    private Rectangle DeveloperNavBounds()
    {
        Rectangle panel = DeveloperPanelBounds();
        return new Rectangle(panel.X + 7, panel.Y + 29, Math.Min(66, panel.Width / 3), panel.Height - 54);
    }

    private Rectangle DeveloperBodyBounds()
    {
        Rectangle panel = DeveloperPanelBounds();
        Rectangle nav = DeveloperNavBounds();
        return new Rectangle(nav.Right + 9, panel.Y + 26, panel.Right - nav.Right - 16, panel.Height - 32);
    }

    private int DeveloperButtonsTop()
    {
        Rectangle panel = DeveloperPanelBounds();
        return panel.Y + (panel.Height < 200 ? 100 : 124);
    }
    private Rectangle DeveloperButtonBounds(int row)
    {
        Rectangle body = DeveloperBodyBounds();
        return new Rectangle(body.X, DeveloperButtonsTop() + row * 17, body.Width, 15);
    }
}
