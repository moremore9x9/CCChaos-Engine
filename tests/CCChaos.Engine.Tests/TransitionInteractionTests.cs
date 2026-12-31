using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class TransitionInteractionTests
{
    private static readonly DayTransitionTestWorld World = new();

    [Fact]
    public void EntranceDoorsRequireInteractionAndInteriorExitsAreContactOnly()
    {
        MapAssets.Definition farm = World.Maps[0];
        MapAssets.Definition farmhouse = World.Maps[1];
        MapAssets.Definition greenhouse = World.Maps[2];
        MapAssets.Definition ecology = World.Maps[3];
        MapAssets.Transition farmDoor = Assert.Single(farm.Transitions,
            transition => transition.TargetMap == "farmhouse");
        MapAssets.Transition houseExit = Assert.Single(farmhouse.Transitions);

        Assert.True(farmDoor.RequiresInteraction);
        Assert.Equal(new Vector2(82 * 16, 12 * 16), farmDoor.Region.Position);
        Assert.Equal(new Vector2(32, 16), farmDoor.Region.Size);
        Assert.False(houseExit.RequiresInteraction);
        Assert.Equal("toFarm", houseExit.Region.Name);
        Assert.Equal("farm", houseExit.TargetMap);
        Assert.Equal("houseDoor", houseExit.TargetSpawn);
        Assert.Equal(new Vector2(3 * 16, 9 * 16), houseExit.Region.Position);
        Assert.Equal(new Vector2(32, 16), houseExit.Region.Size);

        MapAssets.Transition greenhouseDoor = Assert.Single(farm.Transitions,
            transition => transition.TargetMap == "greenhouse");
        Assert.True(greenhouseDoor.RequiresInteraction);
        Assert.Equal(new Vector2(39 * 16, 11 * 16), greenhouseDoor.Region.Position);
        Assert.Equal(new Vector2(16, 16), greenhouseDoor.Region.Size);
        MapAssets.Transition greenhouseExit = Assert.Single(greenhouse.Transitions);
        Assert.False(greenhouseExit.RequiresInteraction);
        Assert.Equal("toFarm", greenhouseExit.Region.Name);
        Assert.Equal("farm", greenhouseExit.TargetMap);
        Assert.Equal("greenhouseDoor", greenhouseExit.TargetSpawn);
        Assert.Equal(new Vector2(9 * 16, 14 * 16), greenhouseExit.Region.Position);
        Assert.Equal(new Vector2(32, 16), greenhouseExit.Region.Size);

        // O portal de retorno do Prado para a fazenda continua sendo uma entrada interativa.
        MapAssets.Transition ecologyReturn = Assert.Single(ecology.Transitions,
            transition => transition.Region.Name == "toFarm");
        Assert.True(ecologyReturn.RequiresInteraction);
        Assert.Equal("fromEcologyMeadow", ecologyReturn.TargetSpawn);
        Assert.Equal("farm", ecologyReturn.TargetMap);
    }

    [Fact]
    public void HouseEntranceUsesCheckActionWhileInteriorExitTriggersOnContact()
    {
        MapAssets.Definition farm = World.Maps[0];
        MapAssets.Definition farmhouse = World.Maps[1];
        var playerSize = new Vector2(16, 16);

        // Um tile abaixo do vão (linha 13) não aciona nada por contato nem por CheckAction sem alvo no vão.
        var belowDoor = new Vector2(82 * 16, 13 * 16);
        Assert.Null(TransitionInteraction.Find(farm, belowDoor, playerSize));
        Assert.Null(TransitionInteraction.Find(farm, belowDoor, playerSize, new Point(82, 13)));
        Assert.NotNull(TransitionInteraction.Find(farm, belowDoor, playerSize, new Point(82, 12)));
        Assert.Null(TransitionInteraction.Find(farm, new Vector2(82 * 16, 14 * 16), playerSize, new Point(82, 13)));

        // Sobre o vão (linha 12) o CheckAction encontra a porta; linhas vizinhas não.
        var doorway = new Vector2(82 * 16, 12 * 16);
        MapAssets.Transition farmDoor = Assert.Single(farm.Transitions,
            transition => transition.TargetMap == "farmhouse");
        Assert.NotNull(TransitionInteraction.Find(farm, doorway, playerSize));
        Assert.Null(TransitionInteraction.Find(farm, doorway + new Vector2(32, 0), playerSize));
        Assert.False(TransitionInteraction.TriggersOnContact(farmDoor, doorway, playerSize));

        // A saída interna não depende de CheckAction: fica no vão da linha 9 e dispara por contato.
        MapAssets.Transition houseExit = Assert.Single(farmhouse.Transitions);
        var exitPosition = new Vector2(3 * 16, 9 * 16);
        Assert.True(TransitionInteraction.TriggersOnContact(houseExit, exitPosition, playerSize));
        Assert.True(TransitionInteraction.TriggersOnContact(houseExit,
            new Vector2(4 * 16, 9 * 16), playerSize));
        Assert.False(TransitionInteraction.TriggersOnContact(houseExit,
            new Vector2(3 * 16, 8 * 16), playerSize));
        Assert.Null(TransitionInteraction.Find(farmhouse, exitPosition, playerSize));
        Assert.Null(TransitionInteraction.Find(farmhouse, exitPosition, playerSize, new Point(3, 9)));
        Assert.Null(TransitionInteraction.Find(farmhouse, exitPosition, playerSize, new Point(4, 9)));
        Assert.Null(TransitionInteraction.Find(farmhouse, new Vector2(3 * 16, 8 * 16), playerSize,
            new Point(3, 9)));

        // A linha 9 é o vão livre de duas colunas (paredes sólidas ao lado) e o spawn não nasce sobre o gatilho.
        Assert.False(farmhouse.Map.IsSolid(3, 9));
        Assert.False(farmhouse.Map.IsSolid(4, 9));
        Assert.False(farmhouse.Map.IsSolid(3, 8));
        Assert.True(farmhouse.Map.IsSolid(2, 9));
        Assert.True(farmhouse.Map.IsSolid(5, 9));
        Assert.False(houseExit.Region.Intersects(farmhouse.GetSpawn("start"), playerSize));
        Assert.False(farmDoor.Region.Intersects(farm.GetSpawn("houseDoor"), playerSize));
    }

    [Fact]
    public void GreenhouseEntranceUsesCheckActionWhileInteriorExitTriggersOnContact()
    {
        MapAssets.Definition farm = World.Maps[0];
        MapAssets.Definition greenhouse = World.Maps[2];
        var playerSize = new Vector2(16, 16);

        var farmDoor = new Vector2(39 * 16, 11 * 16);
        var approach = new Vector2(39 * 16, 12 * 16);
        Assert.Null(TransitionInteraction.Find(farm, approach, playerSize));
        Assert.Null(TransitionInteraction.Find(farm, approach, playerSize, new Point(39, 12)));
        MapAssets.Transition? entered = TransitionInteraction.Find(farm, farmDoor, playerSize);
        Assert.NotNull(entered);
        Assert.Equal("toGreenhouse", entered!.Value.Region.Name);
        MapAssets.Transition? targeted = TransitionInteraction.Find(farm, approach, playerSize, new Point(39, 11));
        Assert.NotNull(targeted);
        Assert.Equal("toGreenhouse", targeted!.Value.Region.Name);
        MapAssets.Transition greenhouseDoor = Assert.Single(farm.Transitions,
            transition => transition.TargetMap == "greenhouse");
        Assert.False(TransitionInteraction.TriggersOnContact(greenhouseDoor, farmDoor, playerSize));

        // A saída da estufa fica na linha 14 (colunas 9–10) e dispara por contato, não por CheckAction.
        MapAssets.Transition exit = Assert.Single(greenhouse.Transitions);
        var exitPosition = new Vector2(9 * 16, 14 * 16);
        Assert.True(TransitionInteraction.TriggersOnContact(exit, exitPosition, playerSize));
        Assert.True(TransitionInteraction.TriggersOnContact(exit,
            new Vector2(10 * 16, 14 * 16), playerSize));
        Assert.False(TransitionInteraction.TriggersOnContact(exit,
            new Vector2(9 * 16, 13 * 16), playerSize));
        Assert.Null(TransitionInteraction.Find(greenhouse, exitPosition, playerSize));
        Assert.Null(TransitionInteraction.Find(greenhouse, exitPosition, playerSize, new Point(9, 14)));
        Assert.Null(TransitionInteraction.Find(greenhouse, exitPosition, playerSize, new Point(10, 14)));
        Assert.Null(TransitionInteraction.Find(greenhouse, new Vector2(9 * 16, 13 * 16), playerSize,
            new Point(9, 14)));

        Assert.False(greenhouse.Map.IsSolid(9, 14));
        Assert.False(greenhouse.Map.IsSolid(10, 14));
        Assert.False(exit.Region.Intersects(greenhouse.GetSpawn("start"), playerSize));
        Assert.False(greenhouseDoor.Region.Intersects(farm.GetSpawn("greenhouseDoor"), playerSize));
    }

    [Fact]
    public void FarmSouthEcologyExitIsContactOnlyAndDoesNotRespondToCheckAction()
    {
        MapAssets.Definition farm = World.Maps[0];
        MapAssets.Definition meadow = World.Maps[3];
        var playerSize = new Vector2(16, 16);

        MapAssets.Transition farmExit = Assert.Single(farm.Transitions,
            transition => transition.TargetMap == "ecologyMeadow");
        Assert.False(farmExit.RequiresInteraction);
        Assert.Equal(new Vector2(60 * 16, 74 * 16), farmExit.Region.Position);
        Assert.Equal(new Vector2(32, 16), farmExit.Region.Size);

        // Contato na borda sul dispara por pisada; CheckAction não captura o gatilho.
        var farmExitPosition = new Vector2(60 * 16, 74 * 16);
        Assert.True(TransitionInteraction.TriggersOnContact(farmExit, farmExitPosition, playerSize));
        Assert.Null(TransitionInteraction.Find(farm, farmExitPosition, playerSize));
        Assert.Null(TransitionInteraction.Find(farm, farmExitPosition, playerSize,
            new Point(60, 74)));
        Assert.Null(TransitionInteraction.Find(farm, new Vector2(61 * 16, 74 * 16), playerSize,
            new Point(61, 74)));
        // O jogador chega do Prado uma linha acima e não sobrepõe o gatilho.
        var arrival = new Vector2(60 * 16, 72 * 16);
        Assert.Equal(arrival, farm.GetSpawn("fromEcologyMeadow"));
        Assert.False(farmExit.Region.Intersects(arrival, playerSize));

        // O retorno pelo Prado e pelos satélites continua sendo portal interativo, sem contato.
        MapAssets.Transition meadowReturn = Assert.Single(meadow.Transitions,
            transition => transition.Region.Name == "toFarm");
        Assert.True(meadowReturn.RequiresInteraction);
        Assert.False(TransitionInteraction.TriggersOnContact(meadowReturn,
            meadowReturn.Region.Position, playerSize));
        MapAssets.Definition grove = World.Maps[4];
        MapAssets.Transition groveReturn = Assert.Single(grove.Transitions);
        Assert.True(groveReturn.RequiresInteraction);
        Assert.False(TransitionInteraction.TriggersOnContact(groveReturn,
            groveReturn.Region.Position, playerSize));
        Assert.Null(TransitionInteraction.Find(farm, new Vector2(86 * 16, 19 * 16), playerSize));
    }
}
