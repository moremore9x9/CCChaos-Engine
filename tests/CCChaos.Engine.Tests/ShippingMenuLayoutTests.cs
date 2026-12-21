using CCChaos.Game;
using CCChaos.Game.Farming;
using Microsoft.Xna.Framework;
using Xunit;

namespace CCChaos.Engine.Tests;

/// <summary>Geometria responsiva do modal de envio: inventário de 12 slots e último envio.</summary>
public sealed class ShippingMenuLayoutTests
{
    [Theory]
    [InlineData(480, 270)]
    [InlineData(320, 200)]
    [InlineData(800, 600)]
    public void PanelControlsAndInventorySlotsStayInsideTheLogicalSize(int width, int height)
    {
        var layout = new ShippingMenuLayout(new Point(width, height));
        Rectangle panel = layout.Panel;

        Assert.True(panel.Left >= 0 && panel.Top >= 0 && panel.Right <= width && panel.Bottom <= height);
        Assert.True(Inside(panel, layout.Close));
        Assert.True(Inside(panel, layout.LastItemSlot));
        Assert.True(layout.LastItemLabel.X > layout.LastItemSlot.Right);
        Assert.True(layout.LastItemHint.Y > layout.LastItemSlot.Top);
        Assert.True(layout.InventoryLabel.Y < layout.InventorySlot(0).Top);

        Rectangle previous = default;
        for (int index = 0; index < Inventory.SlotCount; index++)
        {
            Rectangle slot = layout.InventorySlot(index);
            Assert.True(Inside(panel, slot), $"slot {index} fora do painel em {width}x{height}");
            Assert.True(slot.Width >= 8 && slot.Height >= 8);
            if (index > 0) Assert.True(previous.Right < slot.Left, $"slot {index} sobrepõe o anterior");
            previous = slot;
        }
    }

    [Theory]
    [InlineData(480, 270)]
    [InlineData(320, 200)]
    public void SlotHitTestingMapsEachCenterAndRejectsOutsidePoints(int width, int height)
    {
        var layout = new ShippingMenuLayout(new Point(width, height));

        for (int index = 0; index < Inventory.SlotCount; index++)
        {
            Rectangle slot = layout.InventorySlot(index);
            var center = new Point(slot.Center.X, slot.Center.Y);
            Assert.Equal(index, layout.InventorySlotAt(center));
        }

        Assert.Equal(-1, layout.InventorySlotAt(new Point(-1, -1)));
        Assert.Equal(-1, layout.InventorySlotAt(new Point(width, height)));
        Assert.Equal(-1, layout.InventorySlotAt(layout.InventorySlot(0).Center + new Point(0, -layout.InventorySlot(0).Height)));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.InventorySlot(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => layout.InventorySlot(Inventory.SlotCount));
    }

    private static bool Inside(Rectangle parent, Rectangle child) =>
        child.Left >= parent.Left && child.Top >= parent.Top
        && child.Right <= parent.Right && child.Bottom <= parent.Bottom;
}
