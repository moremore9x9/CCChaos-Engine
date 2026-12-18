using CCChaos.Game;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

public sealed class TransitionInteractionTests
{
    private static readonly DayTransitionTestWorld World = new();

    [Fact]
    public void HouseAndGreenhouseDoorsDeclareInteractionAndShrinkTheTriggersToDoors()
    {
        MapAssets.Definition farm = World.Maps[0];
        MapAssets.Definition farmhouse = World.Maps[1];
        MapAssets.Transition farmDoor = Assert.Single(farm.Transitions,
            transition => transition.TargetMap == "farmhouse");
        MapAssets.Transition houseDoor = Assert.Single(farmhouse.Transitions);

        Assert.True(farmDoor.RequiresInteraction);
        Assert.Equal(new Vector2(82 * 16, 12 * 16), farmDoor.Region.Position);
        Assert.Equal(new Vector2(32, 16), farmDoor.Region.Size);
        Assert.True(houseDoor.RequiresInteraction);
        Assert.Equal(new Vector2(32, 16), houseDoor.Region.Size);

        MapAssets.Transition greenhouseDoor = Assert.Single(farm.Transitions,
            transition => transition.TargetMap == "greenhouse");
        Assert.True(greenhouseDoor.RequiresInteraction);
        Assert.Equal(new Vector2(76 * 16, 11 * 16), greenhouseDoor.Region.Position);
        Assert.Equal(new Vector2(16, 16), greenhouseDoor.Region.Size);
        MapAssets.Transition greenhouseExit = Assert.Single(World.Maps[2].Transitions);
        Assert.True(greenhouseExit.RequiresInteraction);
        Assert.Equal(new Vector2(9 * 16, 14 * 16), greenhouseExit.Region.Position);
        Assert.Equal(new Vector2(32, 16), greenhouseExit.Region.Size);
    }

    [Fact]
    public void PlayerInFrontOfDoorEntersOnlyWhenStandingOnDoorwayOrTargetingIt()
    {
        MapAssets.Definition farm = World.Maps[0];
        var playerSize = new Vector2(16, 16);

        // Um tile abaixo do vão (linha 13) não aciona nada por contato nem por CheckAction sem alvo no vão.
        var belowDoor = new Vector2(82 * 16, 13 * 16);
        Assert.Null(TransitionInteraction.Find(farm, belowDoor, playerSize));
        Assert.Null(TransitionInteraction.Find(farm, belowDoor, playerSize, new Point(82, 13)));
        Assert.NotNull(TransitionInteraction.Find(farm, belowDoor, playerSize, new Point(82, 12)));
        Assert.Null(TransitionInteraction.Find(farm, new Vector2(82 * 16, 14 * 16), playerSize, new Point(82, 13)));

        // Sobre o vão (linha 12) o CheckAction encontra a porta; linhas vizinhas não.
        var doorway = new Vector2(82 * 16, 12 * 16);
        Assert.NotNull(TransitionInteraction.Find(farm, doorway, playerSize));
        Assert.Null(TransitionInteraction.Find(farm, doorway + new Vector2(32, 0), playerSize));

        // A porta da casa também exige interação; a saída já fica no vão da linha 20.
        MapAssets.Definition farmhouse = World.Maps[1];
        var houseExit = new Vector2(15 * 16, 20 * 16);
        MapAssets.Transition? exit = TransitionInteraction.Find(farmhouse, houseExit, playerSize);
        Assert.NotNull(exit);
        Assert.Equal("toFarm", exit!.Value.Region.Name);
        Assert.Null(TransitionInteraction.Find(farmhouse, new Vector2(15 * 16, 19 * 16), playerSize));
        Assert.NotNull(TransitionInteraction.Find(farmhouse, new Vector2(15 * 16, 19 * 16), playerSize, new Point(15, 20)));
    }

    [Fact]
    public void GreenhouseDoorsAreInteractiveAtTheirDoorwaysAndDoNotTriggerByAdjacency()
    {
        MapAssets.Definition farm = World.Maps[0];
        MapAssets.Definition greenhouse = World.Maps[2];
        var playerSize = new Vector2(16, 16);

        var farmDoor = new Vector2(76 * 16, 11 * 16);
        var approach = new Vector2(76 * 16, 12 * 16);
        Assert.Null(TransitionInteraction.Find(farm, approach, playerSize));
        Assert.Null(TransitionInteraction.Find(farm, approach, playerSize, new Point(76, 12)));
        MapAssets.Transition? entered = TransitionInteraction.Find(farm, farmDoor, playerSize);
        Assert.NotNull(entered);
        Assert.Equal("toGreenhouse", entered!.Value.Region.Name);
        MapAssets.Transition? targeted = TransitionInteraction.Find(farm, approach, playerSize, new Point(76, 11));
        Assert.NotNull(targeted);
        Assert.Equal("toGreenhouse", targeted!.Value.Region.Name);

        var greenhouseExit = new Vector2(9 * 16, 14 * 16);
        MapAssets.Transition? exit = TransitionInteraction.Find(greenhouse, greenhouseExit, playerSize);
        Assert.NotNull(exit);
        Assert.Equal("toFarm", exit!.Value.Region.Name);
        Assert.Null(TransitionInteraction.Find(greenhouse, new Vector2(9 * 16, 13 * 16), playerSize));
    }
}
