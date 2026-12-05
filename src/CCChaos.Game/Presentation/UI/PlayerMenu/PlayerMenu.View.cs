using System.Globalization;
using CCChaos.Engine.Rendering;
using CCChaos.Game.Calendar;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;

namespace CCChaos.Game;

internal sealed partial class DemoGame
{
    private static readonly Color Ink = new(71, 41, 33);
    private static readonly Color MutedInk = new(113, 76, 60);
    private static readonly Color Timber = new(116, 62, 44);
    private static readonly Color GoldEdge = new(228, 166, 97);
    private static readonly Color Paper = new(248, 221, 165);
    private static readonly Color TintPaper = new(237, 198, 138);
    private static readonly Color DarkPaper = new(189, 142, 103);
    private static readonly Color LightPaper = new(255, 237, 181);
    private static readonly Color[] MapSeasonTints = [Color.White, new(247, 245, 206), new(255, 203, 148), new(201, 222, 255)];
    private static readonly string[] MenuNumbers = Array.ConvertAll(
        Enumerable.Range(0, ItemCatalog.MaximumStack + 1).ToArray(), i => i.ToString(CultureInfo.InvariantCulture));

    private TitleKey PageLabel => (TitleKey)((int)TitleKey.MenuInventory + (int)_playerMenu.Page);

    private void DrawPlayerMenu(SpriteRenderer renderer)
    {
        PlayerMenuLayout layout = _playerMenu.Layout;
        if (layout.Size != _uiState.LogicalSize) return;
        Rectangle panel = layout.Panel;
        renderer.DrawRectangle(_uiState.LogicalBounds, Color.Black * .23f);
        for (int i = 0; i < PlayerMenuLayout.PageCount; i++)
        {
            if (i == (int)_playerMenu.Page) continue;
            Rectangle tab = layout.Tab(i);
            MenuFrame(renderer, tab, IsHovered(tab) ? GoldEdge : TintPaper, IsHovered(tab));
            MenuIcon(renderer, i, new(tab.Center.X - 7, tab.Y + 3, 14, 14));
        }
        MenuFrame(renderer, panel, Paper, false);
        Rectangle active = layout.Tab((int)_playerMenu.Page);
        MenuFrame(renderer, active, Paper, true);
        renderer.DrawRectangle(new Rectangle(active.X + 3, active.Bottom - 5, active.Width - 6, 5), Paper);
        MenuIcon(renderer, (int)_playerMenu.Page, new(active.Center.X - 8, active.Y + 2, 16, 16));
        MenuFrame(renderer, layout.Close, IsHovered(layout.Close) ? new Color(235, 136, 102) : new Color(186, 99, 71), true);
        CenterMenuText(renderer, "X", layout.Close, LightPaper);
        MenuText(renderer, _interfaceText[PageLabel], panel.X + 10, panel.Y + 7);
        renderer.DrawRectangle(new Rectangle(panel.X + 9, panel.Y + 20, panel.Width - 18, 1), GoldEdge);

        switch (_playerMenu.Page)
        {
            case PlayerMenuPage.Inventory: DrawInventoryPage(renderer); break;
            case PlayerMenuPage.Skills: DrawSkillsPage(renderer, layout.Body); break;
            case PlayerMenuPage.Social: DrawSocialPage(renderer); break;
            case PlayerMenuPage.Map: DrawMapPage(renderer, layout.Body); break;
            case PlayerMenuPage.Crafting: DrawCraftingPage(renderer, layout.Body); break;
            case PlayerMenuPage.Animals: DrawAnimalsPage(renderer, layout.Body); break;
            case PlayerMenuPage.Powers: DrawPowersPage(renderer, layout.Body); break;
            case PlayerMenuPage.Collections: DrawCollectionsPage(renderer); break;
            case PlayerMenuPage.Options: DrawOptionsPage(renderer); break;
            case PlayerMenuPage.Exit: DrawExitPage(renderer); break;
        }

        if (_playerMenu.Prompt != PlayerMenuPrompt.None)
        {
            DrawMenuPrompt(renderer);
            return;
        }
        if (_playerMenu.Pointer is not Point pointer)
        {
            if (_playerMenu.Page == PlayerMenuPage.Inventory && _playerMenu.Focus >= 0)
            {
                Point anchor = layout.Slot(_playerMenu.Focus).Center;
                DrawInventoryHover(renderer, anchor, SlotTarget + _playerMenu.Focus);
            }
            return;
        }
        int target = MenuTarget(pointer);
        if ((uint)target < PlayerMenuLayout.PageCount)
            MenuTooltip(renderer, pointer, _interfaceText[(TitleKey)((int)TitleKey.MenuInventory + target)]);
        else if (target == CloseMenuTarget)
            MenuTooltip(renderer, pointer, _interfaceText[TitleKey.MenuClose]);
        else if (_playerMenu.Page == PlayerMenuPage.Inventory)
            DrawInventoryHover(renderer, pointer, target);
    }

    private void DrawInventoryPage(SpriteRenderer renderer)
    {
        PlayerMenuLayout layout = _playerMenu.Layout;
        for (int i = 0; i < PlayerMenuLayout.VisualSlots; i++)
        {
            Rectangle slot = layout.Slot(i);
            bool enabled = i < Inventory.SlotCount;
            bool selected = enabled && i == _uiState.HotbarSelection.Index;
            MenuFrame(renderer, slot, enabled ? IsHovered(slot) || selected ? LightPaper : TintPaper : DarkPaper,
                selected || i == _playerMenu.Focus);
            if (enabled)
            {
                InventorySlot entry = _playerMenu.Items.Read(_farming!.Inventory, i);
                if (!entry.IsEmpty) DrawMenuItem(renderer, entry, slot);
            }
            else MenuIcon(renderer, 12, new(slot.Center.X - 6, slot.Center.Y - 6, 12, 12), Ink * .43f);
        }
        MenuFrame(renderer, layout.Organize, IsHovered(layout.Organize) ? LightPaper : TintPaper, false);
        MenuIcon(renderer, 11, new(layout.Organize.X + 4, layout.Organize.Y + 2, 15, 15));
        MenuFrame(renderer, layout.Trash, IsHovered(layout.Trash) ? LightPaper : TintPaper, false);
        MenuIcon(renderer, 10, new(layout.Trash.X + 4, layout.Trash.Y + 3, 15, 15));

        Rectangle detail = layout.InventoryDetails;
        int bottomHeight = Math.Min(detail.Height - 1, 63);
        var portrait = new Rectangle(detail.X + 36, detail.Y, 41, Math.Min(43, bottomHeight));
        MenuFrame(renderer, portrait, new Color(142, 167, 117), false);
        DrawPortrait(renderer, new(portrait.Center.X - 15, portrait.Center.Y - 16, 30, 32), ProfileTint());
        for (int i = 0; i < 6; i++)
        {
            int x = detail.X + i % 3 * 11 + (i >= 3 ? 79 : 0);
            var equipment = new Rectangle(x, detail.Y + 8, 11, 16);
            MenuFrame(renderer, equipment, DarkPaper, false);
            MenuIcon(renderer, i == 5 ? 17 : 13 + i, new(equipment.X + 1, equipment.Y + 3, 9, 9), Ink * .65f);
        }
        int infoX = detail.X + 116;
        MenuText(renderer, _playerProfile?.Farm ?? _interfaceText[TitleKey.MenuFarm], infoX, detail.Y);
        MenuText(renderer, _playerMenuDate, infoX, detail.Y + 13);
        MenuText(renderer, _interfaceText[TitleKey.MenuFunds], infoX, detail.Y + 26, MutedInk);
        if (detail.Height >= 50)
        {
            MenuText(renderer, _playerProfile?.Name ?? _interfaceText[TitleKey.MenuFarmer], detail.X + 26, detail.Y + 44);
            if (!_playerMenu.ProtectedItem)
                MenuText(renderer, _interfaceText[TitleKey.MenuDragHelp], infoX, detail.Y + 44, MutedInk);
        }
        if (_playerMenu.ProtectedItem)
            MenuText(renderer, _interfaceText[TitleKey.MenuProtected], detail.X, layout.Panel.Bottom - 14, MutedInk);
    }

    private void DrawInventoryHover(SpriteRenderer renderer, Point pointer, int target)
    {
        if (!_playerMenu.Items.Held.IsEmpty)
        {
            Point clamped = new(Math.Clamp(pointer.X + 5, 0, _uiState.LogicalSize.X - 23),
                Math.Clamp(pointer.Y + 4, 0, _uiState.LogicalSize.Y - 23));
            Rectangle cursor = new(clamped.X, clamped.Y, 22, 22);
            MenuFrame(renderer, cursor, LightPaper, true);
            DrawMenuItem(renderer, _playerMenu.Items.Held, cursor);
            return;
        }
        int index = _playerMenu.Layout.SlotAt(pointer);
        if (index >= Inventory.SlotCount) MenuTooltip(renderer, pointer, _interfaceText[TitleKey.MenuLocked]);
        else if (target == OrganizeTarget) MenuTooltip(renderer, pointer, _interfaceText[TitleKey.MenuOrganize]);
        else if (target == TrashTarget) MenuTooltip(renderer, pointer, _interfaceText[TitleKey.MenuTrash]);
        else if (index >= 0)
        {
            InventorySlot slot = _playerMenu.Items.Read(_farming!.Inventory, index);
            if (slot.IsEmpty) return;
            ItemDefinition item = _farming.Items.Get(slot.ItemId!);
            TitleKey category = (TitleKey)((int)TitleKey.MenuCategoryTool + (int)item.Category);
            TitleKey description = (TitleKey)((int)TitleKey.MenuToolDescription + (int)item.Category);
            MenuTooltip(renderer, pointer, ItemName(item), _interfaceText[category], _interfaceText[description],
                item.Weapon is null ? _interfaceText[TitleKey.MenuQuantity] : _interfaceText[TitleKey.MenuDamage],
                MenuNumbers[item.Weapon?.Damage ?? slot.Quantity]);
        }
        else
        {
            Rectangle detail = _playerMenu.Layout.InventoryDetails;
            for (int i = 0; i < 6; i++)
            {
                int x = detail.X + i % 3 * 11 + (i >= 3 ? 79 : 0);
                if (new Rectangle(x, detail.Y + 8, 11, 16).Contains(pointer))
                    MenuTooltip(renderer, pointer, _interfaceText[(TitleKey)((int)TitleKey.MenuHat + Math.Min(i, 4))],
                        _interfaceText[TitleKey.MenuEquipment]);
            }
        }
    }

    private void DrawSkillsPage(SpriteRenderer renderer, Rectangle body)
    {
        MenuFrame(renderer, new(body.X, body.Y + 2, 40, 46), new Color(142, 167, 117), false);
        DrawPortrait(renderer, new(body.X + 5, body.Y + 9, 30, 32), ProfileTint());
        ReadOnlySpan<int> icons = [0, 13, 3, 4, 6];
        for (int i = 0; i < 5; i++)
        {
            int y = body.Y + i * 14;
            MenuIcon(renderer, icons[i], new(body.X + 48, y, 12, 12));
            MenuText(renderer, _interfaceText[(TitleKey)((int)TitleKey.MenuFarming + i)], body.X + 65, y);
            int right = body.Right - 105;
            for (int n = 0; n < 10; n++)
                renderer.DrawRectangle(new Rectangle(right + n * 9, y + 3, 7, 7), n is 4 or 9 ? MutedInk : DarkPaper);
        }
        MenuText(renderer, _interfaceText[TitleKey.MenuMastery], body.X, body.Y + 70);
        MenuText(renderer, _interfaceText[TitleKey.MenuUnavailable], body.X, body.Y + 83, MutedInk);
    }

    private void DrawSocialPage(SpriteRenderer renderer)
    {
        PlayerMenuLayout layout = _playerMenu.Layout;
        var actors = _npcRoster!.Actors;
        int first = _playerMenu.Scroll.First;
        for (int i = 0; i < layout.VisibleRows && first + i < actors.Count; i++)
        {
            Rectangle row = layout.ListRow(i);
            var npc = actors[first + i];
            MenuFrame(renderer, row, first + i == _playerMenu.Focus || IsHovered(row) ? LightPaper : TintPaper, false);
            DrawPortrait(renderer, new(row.X + 3, row.Y + 1, 14, 14), npc.Character.Tint);
            string name = npc.Id switch
            {
                "courtyard.greeter" => _interfaceText[TitleKey.MenuNpcCourtyard],
                "room.greeter" => _interfaceText[TitleKey.MenuNpcRoom],
                _ => npc.Id,
            };
            MenuText(renderer, name, row.X + 22, row.Y + 2);
            for (int c = 0; c < 5; c++) MenuIcon(renderer, 2, new(row.Right - 48 + c * 9, row.Y + 4, 9, 9), Ink * .29f);
        }
        int detailY = Math.Min(layout.Body.Y + actors.Count * PlayerMenuLayout.RowHeight + 5, layout.Body.Bottom - 27);
        MenuText(renderer, _interfaceText[TitleKey.MenuFriendship], layout.Body.X + 2, detailY, MutedInk);
        if ((uint)_playerMenu.Focus < actors.Count)
        {
            int area = PlayerMenuMap.IndexOf(actors[_playerMenu.Focus].CurrentAreaId);
            if (area >= 0)
            {
                MenuText(renderer, _interfaceText[TitleKey.MenuSchedule], layout.Body.X + 2, detailY + 13);
                MenuText(renderer, _interfaceText[PlayerMenuMap.Landmarks[area].Label], layout.Body.X + 84, detailY + 13);
            }
        }
        if (actors.Count > layout.VisibleRows) DrawMenuScroll(renderer);
    }

    private void DrawMapPage(SpriteRenderer renderer, Rectangle body)
    {
        Rectangle map = PlayerMenuMap.MapBounds(body);
        int season = GameDate.FromDayIndex(GameCalendar.DayIndex(_simulationClock.WorldTicks)).SeasonIndex;
        renderer.DrawSprite(_playerMenuAtlas, map, MapSeasonTints[season], new Rectangle(0, 40, 192, 120));
        foreach (MapAssets area in _maps)
        {
            int from = PlayerMenuMap.IndexOf(area.Id);
            if (from < 0) continue;
            for (int i = 0; i < area.Transitions.Count; i++)
            {
                MapAssets.Transition link = area.Transitions[i];
                int to = PlayerMenuMap.IndexOf(link.TargetMap);
                if (to < 0 || from == to) continue;
                Point a = PlayerMenuMap.Project(PlayerMenuMap.Landmarks[from], map);
                Point b = PlayerMenuMap.Project(PlayerMenuMap.Landmarks[to], map);
                DrawMapTrail(renderer, a, b);
            }
        }
        int current = _scenes.Current is DemoScene scene ? PlayerMenuMap.IndexOf(scene.AreaId) : -1;
        int focus = _playerMenu.Pointer is Point cursor ? PlayerMenuMap.HitTest(cursor, map) : -1;
        if (focus < 0) focus = _playerMenu.Focus >= 0 ? _playerMenu.Focus : current;
        for (int i = 0; i < PlayerMenuMap.Landmarks.Length; i++)
        {
            PlayerMenuMap.Place place = PlayerMenuMap.Landmarks[i];
            Point p = PlayerMenuMap.Project(place, map);
            Rectangle symbol = new(p.X - 10, p.Y - 9, 20, 18);
            MenuFrame(renderer, symbol, focus == i ? LightPaper : TintPaper, current == i);
            MenuIcon(renderer, place.Icon, new(symbol.X + 3, symbol.Y + 1, 14, 14));
            if (current == i) DrawPortrait(renderer, new(symbol.Right - 2, symbol.Y - 11, 17, 17), ProfileTint());
        }
        if (focus >= 0)
            MenuText(renderer, _interfaceText[PlayerMenuMap.Landmarks[focus].Label], body.X, map.Bottom + 3);
        MenuText(renderer, _interfaceText[TitleKey.MenuHere], body.Right - 76, map.Bottom + 3, MutedInk);
    }

    private static void DrawMapTrail(SpriteRenderer renderer, Point a, Point b)
    {
        int distance = Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        for (int step = 0; step < distance; step += 4)
        {
            int x = a.X + (b.X - a.X) * step / distance;
            int y = a.Y + (b.Y - a.Y) * step / distance;
            renderer.DrawRectangle(new Rectangle(x, y, 3, 2), LightPaper);
        }
    }

    private void DrawCraftingPage(SpriteRenderer renderer, Rectangle body)
    {
        for (int i = 0; i < 16; i++)
        {
            Rectangle tile = new(body.X + i % 8 * 25, body.Y + i / 8 * 23, 22, 21);
            MenuFrame(renderer, tile, DarkPaper, false);
        }
        MenuIcon(renderer, 4, new(body.Right - 38, body.Y + 7, 30, 30), MutedInk);
        MenuText(renderer, _interfaceText[TitleKey.MenuRecipe], body.X, body.Y + 55, MutedInk);
    }

    private void DrawAnimalsPage(SpriteRenderer renderer, Rectangle body)
    {
        MenuIcon(renderer, 5, new(body.X + 7, body.Y + 8, 36, 36), MutedInk);
        MenuText(renderer, _interfaceText[TitleKey.MenuAnimalCare], body.X + 52, body.Y + 10);
        MenuText(renderer, _interfaceText[TitleKey.MenuUnavailable], body.X + 52, body.Y + 26, MutedInk);
        for (int i = 0; i < 2; i++)
            MenuFrame(renderer, new(body.X + 7, body.Y + 52 + i * 17, body.Width - 14, 14), TintPaper, false);
    }

    private void DrawPowersPage(SpriteRenderer renderer, Rectangle body)
    {
        ReadOnlySpan<TitleKey> groups = [TitleKey.MenuSpecial, TitleKey.MenuBooks, TitleKey.MenuMastery];
        int width = body.Width / groups.Length;
        for (int i = 0; i < groups.Length; i++)
        {
            Rectangle group = new(body.X + i * width, body.Y + 5, width - 3, 53);
            MenuFrame(renderer, group, TintPaper, false);
            CenterMenuText(renderer, _interfaceText[groups[i]], new(group.X, group.Y + 3, group.Width, 14), Ink);
            MenuIcon(renderer, 6 + i, new(group.Center.X - 10, group.Y + 21, 20, 20), MutedInk);
        }
        MenuText(renderer, _interfaceText[TitleKey.MenuUnavailable], body.X, body.Y + 67, MutedInk);
    }

    private void DrawCollectionsPage(SpriteRenderer renderer)
    {
        PlayerMenuLayout layout = _playerMenu.Layout;
        int first = _playerMenu.Scroll.First;
        for (int i = 0; i < layout.VisibleRows && first + i < 8; i++)
        {
            Rectangle row = layout.ListRow(i);
            row.Width = 103;
            int category = first + i;
            MenuFrame(renderer, row, category == _playerMenu.Category || category == _playerMenu.Focus ? LightPaper : TintPaper, false);
            MenuText(renderer, _interfaceText[(TitleKey)((int)TitleKey.MenuShipping + category)], row.X + 4, row.Y + 2);
        }
        Rectangle body = layout.Body;
        MenuIcon(renderer, 7, new(body.X + 111, body.Y + 8, 26, 26), MutedInk);
        MenuText(renderer, _interfaceText[(TitleKey)((int)TitleKey.MenuShipping + _playerMenu.Category)], body.X + 142, body.Y + 13);
        MenuText(renderer, _interfaceText[TitleKey.MenuDisabled], body.X + 112, body.Y + 41, MutedInk);
        if (layout.VisibleRows < 8) DrawMenuScroll(renderer);
    }

    private void DrawOptionsPage(SpriteRenderer renderer)
    {
        PlayerMenuLayout layout = _playerMenu.Layout;
        int first = _playerMenu.Scroll.First;
        for (int i = 0; i < layout.VisibleRows && i + first < Options.Length; i++)
        {
            int index = first + i;
            Rectangle row = layout.ListRow(i);
            string? value = _optionValues[index];
            MenuFrame(renderer, row, index == _playerMenu.Focus || IsHovered(row) ? LightPaper : TintPaper, false);
            MenuText(renderer, _interfaceText[Options[index]], row.X + 5, row.Y + 2);
            if (value is not null)
            {
                Rectangle minus = new(row.Right - 94, row.Y + 1, 19, row.Height - 2);
                Rectangle plus = new(row.Right - 19, row.Y + 1, 18, row.Height - 2);
                MenuFrame(renderer, minus, IsHovered(minus) ? LightPaper : GoldEdge, false);
                MenuFrame(renderer, plus, IsHovered(plus) ? LightPaper : GoldEdge, false);
                CenterMenuText(renderer, "-", minus, Ink);
                CenterMenuText(renderer, "+", plus, Ink);
                CenterMenuText(renderer, value, new(minus.Right, row.Y, 55, row.Height), Ink);
            }
        }
        DrawMenuScroll(renderer);
        if (_optionTextCache is not null) MenuTooltip(renderer, layout.Body.Location, _optionTextCache);
    }

    private void DrawExitPage(SpriteRenderer renderer)
    {
        PlayerMenuLayout layout = _playerMenu.Layout;
        for (int i = 0; i < 2; i++)
        {
            Rectangle button = layout.ExitButton(i);
            bool enabled = i != 0 || _profiles is not null;
            MenuFrame(renderer, button, !enabled ? DarkPaper : IsHovered(button) || _playerMenu.Focus == i ? LightPaper : TintPaper, false);
            CenterMenuText(renderer, _interfaceText[i == 0 ? TitleKey.Return : TitleKey.MenuDesktop], button, Ink);
        }
        MenuText(renderer, _interfaceText[_playerMenu.Error ? TitleKey.MenuReturnError : TitleKey.MenuExitNote],
            layout.Body.X + 8, layout.Body.Y + 74, MutedInk);
    }

    private void DrawMenuScroll(SpriteRenderer renderer)
    {
        PlayerMenuLayout layout = _playerMenu.Layout;
        MenuFrame(renderer, layout.ScrollUp, IsHovered(layout.ScrollUp) ? LightPaper : TintPaper, false);
        MenuFrame(renderer, layout.ScrollDown, IsHovered(layout.ScrollDown) ? LightPaper : TintPaper, false);
        CenterMenuText(renderer, "^", layout.ScrollUp, Ink);
        CenterMenuText(renderer, "v", layout.ScrollDown, Ink);
        int travel = layout.ScrollDown.Top - layout.ScrollUp.Bottom - 10;
        int maximum = Math.Max(1, MenuRowCount() - layout.VisibleRows);
        Rectangle track = new(layout.ScrollUp.Center.X - 2, layout.ScrollUp.Bottom + 2, 4, travel + 6);
        renderer.DrawRectangle(track, DarkPaper);
        renderer.DrawRectangle(new Rectangle(track.X - 2, track.Y + travel * _playerMenu.Scroll.First / maximum, 8, 6), Timber);
    }

    private void DrawMenuPrompt(SpriteRenderer renderer)
    {
        PlayerMenuLayout layout = _playerMenu.Layout;
        renderer.DrawRectangle(_uiState.LogicalBounds, Color.Black * .43f);
        MenuFrame(renderer, layout.Prompt, Paper, false);
        TitleKey question = _playerMenu.Prompt == PlayerMenuPrompt.Discard ? TitleKey.MenuDiscard : TitleKey.MenuExitNote;
        CenterMenuText(renderer, _interfaceText[question],
            new(layout.Prompt.X, layout.Prompt.Y + 5, layout.Prompt.Width, 18), Ink);
        for (int i = 0; i < 2; i++)
        {
            Rectangle button = layout.Confirm(i);
            MenuFrame(renderer, button, IsHovered(button) || _playerMenu.Focus == i ? LightPaper : TintPaper, false);
            CenterMenuText(renderer, _interfaceText[i == 0 ? TitleKey.Confirm : TitleKey.Cancel], button, Ink);
        }
    }

    private string ItemName(ItemDefinition item)
    {
        TitleKey? key = item.Id switch
        {
            FarmingItemIds.Hoe => TitleKey.MenuHoe, FarmingItemIds.WateringCan => TitleKey.MenuWateringCan,
            FarmingItemIds.Axe => TitleKey.MenuAxe, FarmingItemIds.Pickaxe => TitleKey.MenuPickaxe,
            FarmingItemIds.CropASeed => TitleKey.MenuCropASeed, FarmingItemIds.CropBSeed => TitleKey.MenuCropBSeed,
            FarmingItemIds.CropAProduce => TitleKey.MenuCropAProduce, FarmingItemIds.CropBProduce => TitleKey.MenuCropBProduce,
            FarmingItemIds.Wood => TitleKey.MenuWood, FarmingItemIds.Stone => TitleKey.MenuStone,
            FarmingItemIds.StarterSword => TitleKey.MenuStarterSword, FarmingItemIds.Slime => TitleKey.MenuSlime,
            _ => null,
        };
        return key.HasValue ? _interfaceText[key.Value] : item.DisplayName;
    }

    private void DrawMenuItem(SpriteRenderer renderer, InventorySlot entry, Rectangle slot)
    {
        FarmAtlasCell cell = FarmingAtlas.GetCell(_farming!.Items.Get(entry.ItemId!).AtlasFrame);
        int extent = Math.Min(19, Math.Min(slot.Width - 3, slot.Height - 3));
        renderer.DrawSprite(_farmingAssets!.Texture, new Rectangle(slot.Center.X - extent / 2, slot.Y + 1, extent, extent),
            Color.White, new Rectangle(cell.X, cell.Y, cell.Width, cell.Height));
        if (entry.Quantity <= 1) return;
        string count = MenuNumbers[entry.Quantity];
        int width = (int)MathF.Ceiling(_font!.MeasureString(count).X);
        renderer.DrawRectangle(new Rectangle(slot.Right - width - 2, slot.Bottom - 9, width + 1, 8), Ink);
        MenuText(renderer, count, slot.Right - width - 2, slot.Bottom - 10, LightPaper);
    }

    private Color ProfileTint() => PlayerProfile.Tint(_playerProfile?.Appearance ?? 0);

    private void DrawPortrait(SpriteRenderer renderer, Rectangle bounds, Color tint)
    {
        PlayerAssets player = _playerAssets!;
        renderer.DrawSprite(player.Texture, bounds, tint, player.Sheet.GetFrameRectangle(player["idleDown"].GetFrame(0)));
    }

    private bool IsHovered(Rectangle rect) => _playerMenu.Pointer is Point pointer && rect.Contains(pointer);

    private void MenuIcon(SpriteRenderer renderer, int icon, Rectangle destination, Color? tint = null) =>
        renderer.DrawSprite(_playerMenuAtlas, destination, tint ?? Color.White, new Rectangle(icon % 12 * 16, icon / 12 * 16, 16, 16));

    private void MenuText(SpriteRenderer renderer, string value, int x, int y, Color? color = null) =>
        renderer.DrawText(_font!, value, new Vector2(x, y), color ?? Ink);

    private void CenterMenuText(SpriteRenderer renderer, string value, Rectangle bounds, Color color)
    {
        Vector2 size = _font!.MeasureString(value);
        MenuText(renderer, value, bounds.Center.X - (int)size.X / 2, bounds.Center.Y - (int)size.Y / 2, color);
    }

    private static void MenuFrame(SpriteRenderer renderer, Rectangle rect, Color fill, bool selected)
    {
        renderer.DrawRectangle(rect, selected ? Ink : Timber);
        renderer.DrawRectangle(new Rectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2), selected ? GoldEdge : DarkPaper);
        renderer.DrawRectangle(new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4), fill);
        if (rect.Width > 120 && rect.Height > 25)
        {
            renderer.DrawRectangle(new Rectangle(rect.X + 4, rect.Y + 4, rect.Width - 8, 1), LightPaper);
            renderer.DrawRectangle(new Rectangle(rect.X + 4, rect.Bottom - 5, rect.Width - 8, 1), GoldEdge);
        }
    }

    private void MenuTooltip(SpriteRenderer renderer, Point anchor, string title, string? second = null,
        string? third = null, string? finalLabel = null, string? finalValue = null)
    {
        int line = _font!.LineSpacing;
        int width = TextWidth(title);
        if (second is not null) width = Math.Max(width, TextWidth(second));
        if (third is not null) width = Math.Max(width, TextWidth(third));
        if (finalLabel is not null) width = Math.Max(width, TextWidth(finalLabel) + 6 + TextWidth(finalValue!));
        int count = 1 + (second is not null ? 1 : 0) + (third is not null ? 1 : 0) + (finalLabel is not null ? 1 : 0);
        Rectangle box = DemoTooltipPlacement.Calculate(anchor, new Point(width + 12, line * count + 9),
            _uiState.LogicalBounds, new Point(9, 9));
        MenuFrame(renderer, box, LightPaper, true);
        MenuText(renderer, title, box.X + 6, box.Y + 4);
        if (second is not null) MenuText(renderer, second, box.X + 6, box.Y + 4 + line, MutedInk);
        if (third is not null) MenuText(renderer, third, box.X + 6, box.Y + 4 + line * 2);
        if (finalLabel is not null)
        {
            MenuText(renderer, finalLabel, box.X + 6, box.Y + 4 + line * 3);
            MenuText(renderer, finalValue!, box.Right - TextWidth(finalValue!) - 6, box.Y + 4 + line * 3);
        }
    }

    private int TextWidth(string value) => (int)MathF.Ceiling(_font!.MeasureString(value).X);
}
