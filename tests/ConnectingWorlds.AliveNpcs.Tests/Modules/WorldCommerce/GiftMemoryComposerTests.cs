using Xunit;
using ConnectingWorlds.AliveNpcs.Modules.WorldCommerce;

namespace ConnectingWorlds.AliveNpcs.Tests.Modules.WorldCommerce;

public sealed class GiftMemoryComposerTests
{
    [Fact]
    public void Build_ReplacesAllStableVariables()
    {
        VirtualGiftOrder order = Order("Hope you like it.");

        string text = GiftMemoryComposer.Build(order);

        Assert.Equal(
            "Farmer gave 海莉 Camera, style Classic, price 1200g on Spring 11. Note: Hope you like it.",
            text);
    }

    [Fact]
    public void Build_RemovesControlCharactersAndTrimsNote()
    {
        VirtualGiftOrder order = Order("  Nice\u0001 gift.\u0002  ");

        string text = GiftMemoryComposer.Build(order);

        Assert.Contains("Note: Nice gift.", text);
        Assert.DoesNotContain(text, ch => char.IsControl(ch));
    }

    [Fact]
    public void Build_OmitsNoteClauseWhenNoteIsEmpty()
    {
        VirtualGiftOrder order = Order("");

        string text = GiftMemoryComposer.Build(order);

        Assert.Equal(
            "Farmer gave 海莉 Camera, style Classic, price 1200g on Spring 11.",
            text);
        Assert.DoesNotContain("note", text, System.StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_FallsBackWhenTemplateIsMissing()
    {
        VirtualGiftOrder order = Order("");
        order.MemoryTemplateSnapshot = "";

        string text = GiftMemoryComposer.Build(order);

        Assert.Equal(
            "Farmer gave 海莉 Camera, style Classic, price 1200g on Spring 11.", 
            text);
    }

    [Fact]
    public void Build_FallbackIncludesPlayerNoteWhenPresent()
    {
        VirtualGiftOrder order = Order("Hope you like it.");
        order.MemoryTemplateSnapshot = "";

        string text = GiftMemoryComposer.Build(order);

        Assert.Contains("price 1200g on Spring 11", text);
        Assert.Contains("Note: Hope you like it.", text);
    }

    [Fact]
    public void Build_UsesLocalizedFallbackWhenTemplateAndPlayerNameAreMissing()
    {
        VirtualGiftOrder order = Order("Espero que goste.");
        order.MemoryTemplateSnapshot = "";
        order.PlayerNameSnapshot = "";
        var fallback = new GiftMemoryFallbackText(
            "{player} deu {product} para {npc}, estilo {style}, por {price}g em {date}.",
            "{player} deu {product} para {npc}, estilo {style}, por {price}g em {date}. Nota: {note}",
            "Fazendeiro");

        string text = GiftMemoryComposer.Build(order, fallback);

        Assert.StartsWith("Fazendeiro deu Camera para 海莉", text);
        Assert.Contains("Nota: Espero que goste.", text);
        Assert.DoesNotContain("Player gave", text);
    }

    [Fact]
    public void Build_OmitsLocalizedPortugueseGiftNoteWhenNoteIsEmpty()
    {
        VirtualGiftOrder order = Order("");
        order.MemoryTemplateSnapshot =
            "{player} deu a {npc} {product}, {style}. Custou {price}g e chegou em {date}. Bilhete do presente: {note}";

        string text = GiftMemoryComposer.Build(order);

        Assert.Equal(
            "Farmer deu a 海莉 Camera, Classic. Custou 1200g e chegou em Spring 11.",
            text);
        Assert.DoesNotContain("Bilhete", text, System.StringComparison.OrdinalIgnoreCase);
    }
    private static VirtualGiftOrder Order(string note)
    {
        var order = new VirtualGiftOrder
        {
            OrderId = "order-1",
            RecipientNpcName = "Haley",
            RecipientDisplayNameSnapshot = "海莉",
            ProductNameSnapshot = "Camera",
            StyleSnapshot = "Classic",
            PricePaid = 1200,
            PlayerNameSnapshot = "Farmer",
            PlayerNote = note,
            DeliveryDateText = "Spring 11",
            MemoryTemplateSnapshot = "{player} gave {npc} {product}, style {style}, price {price}g on {date}. Note: {note}",
            RetentionDays = 14
        };
        order.Normalize();
        return order;
    }
}