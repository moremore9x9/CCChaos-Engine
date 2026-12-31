using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Xna.Framework.Graphics;

namespace CCChaos.Game;

internal enum TitleKey
{
    New, Load, Exit, Back, Cancel, Confirm, Name, Farm, Favorite, Appearance, Standard, FarmTypes, Advanced, Animal, Intro, Unsupported, InvalidFields, InvalidCharacter, Start, Empty, Legacy, BadSlot, GameFailed, CatalogFailed, Occupied, Delete, DeletePrompt, DeleteFailed, Deleted, Language, LanguageFailed, Credits, CreditsGame, CreditsArt, CreditsFont, CreditsTech, CreditsRef, Version, ExitPrompt, Return, ReturnPrompt, Loading, Spring, Summer, Fall, Winter, Date, Rivers, Forest, Hills, Wild, Corners, Beach, Meadow, Community, Mines, Economy, Seed, Other, Disabled, UnsupportedSlot, SlotReadError,
    MenuInventory, MenuSkills, MenuSocial, MenuMap, MenuCrafting, MenuAnimals,
    MenuPowers, MenuCollections, MenuOptions, MenuExit, MenuUnavailable, MenuOrganize,
    MenuTrash, MenuLocked, MenuEquipment, MenuFunds, MenuFarmer, MenuFarm,
    MenuCourtyard, MenuRoom, MenuGreenhouse, MenuEcologyGrove, MenuEcologyMeadow, MenuEcologyNursery, MenuEcologyShaded, MenuEcologyBramble, MenuEcologyBeach, MenuEcologyAmberGlade, MenuArena, MenuHere, MenuFarming, MenuForaging,
    MenuFishing, MenuMining, MenuCombat, MenuMastery, MenuFriendship, MenuRecipe,
    MenuAnimalCare, MenuSpecial, MenuBooks, MenuShipping, MenuFish, MenuArtifacts,
    MenuMinerals, MenuCooking, MenuAchievements, MenuLetters, MenuNotes, MenuSound,
    MenuMusic, MenuEffects, MenuMute, MenuDisplay, MenuScale, MenuZoom,
    MenuHints, MenuFlashes, MenuSnow, MenuAutoRun, MenuLockToolbar, MenuControls, MenuBindings, MenuSize,
    MenuFit, MenuInteger, MenuOn, MenuOff, MenuDesktop, MenuDiscard,
    MenuProtected, MenuExitNote, MenuPreferencesFailed, MenuReturnError, MenuCategoryTool, MenuCategorySeed, MenuCategoryProduce,
    MenuCategoryWeapon, MenuToolDescription, MenuSeedDescription, MenuProduceDescription, MenuWeaponDescription, MenuQuantity,
    MenuDamage, MenuClose, MenuDragHelp, MenuLanguage, MenuSchedule, MenuDisabled,
    MenuNpcCourtyard, MenuNpcTraveler, MenuNpcItinerant, MenuNpcRoom, MenuHat, MenuShirt, MenuPants, MenuBoots,
    MenuRing, MenuHoe, MenuWateringCan, MenuAxe, MenuPickaxe, MenuCropASeed,
    MenuCropBSeed, MenuCropAProduce, MenuCropBProduce, MenuWood, MenuStone, MenuStarterSword,
    MenuSlime,
    EconomyHudFormat, MenuFundsFormat, QualitySilver, QualityGold, QualityIridium, QualitySuffixFormat, ShippingTitle, ShippingLastLabel, ShippingLastHint, ShippingOldHint, ShippingEmptyHint, ShippingInventoryLabelWide, ShippingInventoryLabelNarrow, ShippingTooltipQuantityFormat, ShippingTooltipValueFormat, ShippingLastSummaryFormat, ShippingNeedSpace, ShippingOldRecovery, ShippingNotSellable, ShippingShipFailed, ShippingSummaryTitle, ShippingSummaryDayFormat, ShippingPrevious, ShippingNext, ShippingClose, ShippingSummaryUnitFormat, ShippingSummaryShipmentFormat, ShippingSummaryBalanceFormat, ShippingSummaryDirectSalesFormat, ShippingPageFormat, ShippingSummaryConfirm, ShippingSummaryBack,
    ShippingSummaryGrandTotalFormat, ShippingSummaryCategoryTotalFormat, ShippingSummaryGoldFormat, ShippingSummaryUnitPriceFormat,
    ShippingSummaryShipmentDateFormat,
    ShippingCategoryCrops, ShippingCategorySeeds, ShippingCategoryFertilizers, ShippingCategorySprinklers,
    ShippingCategorySaplings, ShippingCategoryMaterials, ShippingCategoryOther, CommerceBuy, CommerceSell, CommerceClose, CommerceStatusOpen, CommerceStatusLocked, CommerceStatusClosedDay, CommerceStatusClosedSeason, CommerceStatusClosedYear, CommerceStatusClosedSchedule, CommerceStatusNoOffer, CommerceHelp, CommerceSellHelp, CommercePageFormat, CommerceInfinite, CommerceOutOfStock, CommerceStockFormat, CommerceAvailableFormat, CommerceLimitFormat, CommerceNoLimit, CommerceUnitPriceFormat, CommerceDetailPriceFormat, CommerceFeedbackBoughtFormat, CommerceFeedbackSoldFormat, CommerceFeedbackBackpackFormat, CommerceErrorInsufficientGold, CommerceErrorOutOfStock, CommerceErrorInsufficientSpace, CommerceErrorNotAccepted, CommerceErrorNotOffered, CommerceErrorLimitExceeded, CommerceErrorAlreadyOwned, CommerceErrorPrerequisiteMissing, CommerceErrorGoldLimitExceeded, CommerceErrorInsufficientItems, CommerceErrorInvalidItem, CommerceErrorInvalidQuantity, CommerceErrorInvalidQuality, CommerceErrorUnknownCommerce, CommerceErrorClosedDay, CommerceErrorClosedSeason, CommerceErrorClosedYear, CommerceErrorClosedSchedule, CommerceErrorLocked, CommerceErrorDuplicate, CommerceErrorInvalidState, CommerceErrorStaleState,
    MenuCategoryFish, MenuCategoryTrash, MenuCategoryAlgae, MenuCategoryTreasure,
    MenuCategoryBait, MenuCategoryFishingTackle, MenuCategoryFishingRod, MenuCategoryCrabPot, MenuCategoryForage, MenuCategoryBackpack,
    MenuFishDescription, MenuTrashDescription, MenuAlgaeDescription, MenuTreasureDescription,
    MenuBaitDescription, MenuFishingTackleDescription, MenuFishingRodDescription, MenuCrabPotDescription, MenuForageDescription, MenuBackpackDescription,
    FishingTitle, FishingWaiting, FishingBite, FishingCastHint, FishingCastMax,
    FishingHoldHint, FishingProgressFormat, FishingTargetFormat,
    FishingEscaped, FishingCaughtFormat, FishingPerfect, FishingTreasureFound, FishingCastFailed,
    FishingNoRod, FishingNoSpace, FishingCastCancelled, FishingCrabPotPlaced, FishingCrabPotEmpty,
    FishingCrabPotCollectedFormat, FishingCrabPotInvalid, FishingCollectionEmpty,
    FishingCollectionSummaryFormat, FishingCollectionRowFormat,
    FishingQuickRetrieve, FishingPendingStored, FishingPendingDeliveredFormat,
    FishingCaughtDetailFormat, FishingFirstCatch, FishingNewRecord,
    FishingEquippedRodFormat, FishingBaitAttachedFormat, FishingTackleAttachedFormat,
    FishingEquipmentIncompatible, FishingEquipmentDetached, FishingCrabPotWaiting,
    FishingCrabPotReady, FishingCrabPotBaited, FishingCrabPotNoBait, FishingCrabPotRemoved,
    FishingCrabPotRemoveFailed, FishingCrabPotNotEmpty, FishingCollectionMetaFormat,
    FishingMethodRod, FishingMethodCrabPot, FishingCastTargetFormat, FishingEquipmentHelp,
    FishingRangeFormat, FishingCrabPotStateFormat, FishingDepthFormat, FishingBaitMissing,
    QualityNormal,
    CommerceErrorInvalidSlot,
    CommerceHeldIncompatible,
    CommerceHeldPlaceFailed,
    CommerceHeldReturnBlocked,
    CommerceSellPriceFormat
}

internal sealed class TitleText
{
    private readonly Dictionary<string, Dictionary<TitleKey, string>> _resources;
    public string Language { get; private set; } = "pt-BR";
    public TitleText(string file)
    {
        using FileStream stream = File.OpenRead(file);
        _resources = Read(stream);
    }

    internal static Dictionary<string, Dictionary<TitleKey, string>> Read(Stream stream)
    {
        var options = new JsonSerializerOptions { AllowDuplicateProperties = false };
        var resources = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream, options)
            ?? throw new InvalidDataException("Catálogo de título ausente.");
        var validated = new Dictionary<string, Dictionary<TitleKey, string>>(StringComparer.Ordinal);
        foreach ((string language, Dictionary<string, string> entries) in resources)
        {
            if (entries is null) throw new InvalidDataException("Idioma do título inválido.");
            var mapped = new Dictionary<TitleKey, string>();
            foreach ((string key, string value) in entries)
            {
                if (!Enum.TryParse(key, out TitleKey id) || id.ToString() != key || string.IsNullOrWhiteSpace(value))
                    throw new InvalidDataException("Chave de título inválida.");
                mapped.Add(id, value);
            }
            if (mapped.Count != Enum.GetValues<TitleKey>().Length)
                throw new InvalidDataException("Tradução de título incompleta.");
            if (CompositeFormat.Parse(mapped[TitleKey.Date]).MinimumArgumentCount != 3)
                throw new InvalidDataException("Formato de data inválido.");
            validated.Add(language, mapped);
        }
        if (validated.Count != 2 || !validated.ContainsKey("pt-BR") || !validated.ContainsKey("en"))
            throw new InvalidDataException("Idiomas do título inválidos.");
        return validated;
    }

    public void SetLanguage(string? language) => Language = language is not null && _resources.ContainsKey(language)
        ? language : "pt-BR";
    public string this[TitleKey key] => _resources[Language][key];

    public void ValidateGlyphs(SpriteFont font)
    {
        foreach (var entries in _resources.Values)
        foreach (string value in entries.Values)
        foreach (char character in value)
            if (!font.Characters.Contains(character))
                throw new InvalidDataException("O catálogo do título contém glifo ausente.");
    }

    public string Date(Calendar.GameDate date)
    {
        var season = (TitleKey)((int)TitleKey.Spring + date.SeasonIndex);
        return string.Format(CultureInfo.InvariantCulture, this[TitleKey.Date], this[season], date.Day, date.Year);
    }
}
