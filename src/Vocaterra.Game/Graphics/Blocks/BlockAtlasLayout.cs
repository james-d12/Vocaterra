using Vocaterra.Game.Core.Items;
using Vocaterra.Game.Core.Voxel;

namespace Vocaterra.Game.Graphics.Blocks;

/// <summary>The cells of the block atlas: one 16 x 16 picture each, in this order, row by row (eight to a row).</summary>
public enum BlockCell
{
    /// <summary>The top of a grass block.</summary>
    GrassTop = 0,

    /// <summary>The side of a grass block (green fringe over dirt).</summary>
    GrassSide,

    /// <summary>Dirt.</summary>
    Dirt,

    /// <summary>Stone.</summary>
    Stone,

    /// <summary>Sand.</summary>
    Sand,

    /// <summary>The bark of a trunk.</summary>
    TrunkSide,

    /// <summary>The cut end of a trunk (rings).</summary>
    TrunkEnd,

    /// <summary>Leaves.</summary>
    Leaves,

    /// <summary>A plain bush.</summary>
    Bush,

    /// <summary>A bush with red berries.</summary>
    BerryBush,

    /// <summary>Water (translucent).</summary>
    Water,

    /// <summary>The top of a trodden path.</summary>
    PathTop,

    /// <summary>Planks.</summary>
    Planks,

    /// <summary>A door leaf.</summary>
    DoorLeaf,

    /// <summary>The top of the workbench.</summary>
    TableTop,

    /// <summary>The side of the workbench.</summary>
    TableSide,

    /// <summary>The stick of a torch.</summary>
    TorchStick,

    /// <summary>The flame of a torch.</summary>
    TorchFlame,

    /// <summary>The awning of the stall (red and white stripes).</summary>
    StallTop,

    /// <summary>The counter of the stall.</summary>
    StallSide,

    /// <summary>The top of a roof (terracotta tiles).</summary>
    RoofTop,

    /// <summary>The side of a roof.</summary>
    RoofSide,

    /// <summary>A fence.</summary>
    Fence,

    /// <summary>A house wall (plaster in a timber frame).</summary>
    Wall,

    /// <summary>A stone of the fire ring.</summary>
    FireRing,

    /// <summary>The board of the signpost.</summary>
    SignBoard,

    /// <summary>The deck of the bridge.</summary>
    BridgeTop,

    /// <summary>The side of the bridge.</summary>
    BridgeSide,

    /// <summary>Plain white: the figures, the beacon and other things that take their colour from the vertex.</summary>
    White,

    /// <summary>The icon of a piece of wood (the item).</summary>
    IconWood,

    /// <summary>The icon of a berry (the item).</summary>
    IconBerry,

    /// <summary>The icon of an empty glass bottle (the item, S6).</summary>
    IconBottle,

    /// <summary>The icon of a bottle of water (the item, S6).</summary>
    IconWaterBottle,


    /// <summary>The icon of a loaf of bread (the item, S6).</summary>
    IconBread,

    /// <summary>Snow: the top of the high peaks.</summary>
    Snow,

    /// <summary>The side of a snow block (white cap over stone, S14).</summary>
    SnowSide,

    /// <summary>Mossy stone: low rock in the forest (S14).</summary>
    MossyStone,

    /// <summary>Cobblestone (S14).</summary>
    Cobble,

    /// <summary>The bark of a spruce (S14).</summary>
    SpruceBark,

    /// <summary>The cut end of a spruce (S14).</summary>
    SpruceEnd,

    /// <summary>The bark of a birch (S14).</summary>
    BirchBark,

    /// <summary>The cut end of a birch (S14).</summary>
    BirchEnd,

    /// <summary>Spruce needles, with cut-out holes (S14).</summary>
    SpruceLeaves,

    /// <summary>Birch leaves, with cut-out holes (S14).</summary>
    BirchLeaves,

    /// <summary>Tall grass, a crossed-quad plant (S14).</summary>
    TallGrass,

    /// <summary>A fern, a crossed-quad plant (S14).</summary>
    Fern,

    /// <summary>Reeds with cattails, a crossed-quad plant (S14).</summary>
    Reeds,

    /// <summary>A yellow flower, a crossed-quad plant (S14).</summary>
    YellowFlower,

    /// <summary>A white flower, a crossed-quad plant (S14).</summary>
    WhiteFlower,

    /// <summary>Falling water: the face of the waterfall (S14).</summary>
    Waterfall,

    /// <summary>Shallow water, lighter than <see cref="Water"/> (S14).</summary>
    WaterShallow,

    /// <summary>The side of a timber post or beam (S15).</summary>
    TimberSide,

    /// <summary>The end of a timber post or beam.</summary>
    TimberEnd,

    /// <summary>The glass of a lantern: bright, drawn without shading.</summary>
    Lantern,

    /// <summary>The side of a crate.</summary>
    CrateSide,

    /// <summary>The top of a crate.</summary>
    CrateTop,

    /// <summary>A red stripe of the stall's awning.</summary>
    AwningRed,

    /// <summary>A white stripe of the stall's awning.</summary>
    AwningWhite,

    /// <summary>The canvas of the tent.</summary>
    Canvas,

    /// <summary>The side of a chest, with its iron bands and latch.</summary>
    ChestSide,

    /// <summary>The lid of a chest.</summary>
    ChestTop,

    /// <summary>Tilled soil in furrows.</summary>
    FarmlandTop,

    /// <summary>Wheat, a crossed-quad plant.</summary>
    Wheat,

    /// <summary>Loaves of bread on a cloth, the pile on the counter.</summary>
    Loaves,

    /// <summary>A pile of red apples.</summary>
    Apples,

    /// <summary>A group of blue glass bottles.</summary>
    Bottles,

    /// <summary>The top of a bed's head half, seen from above with the head at the top of the picture: a wooden frame at the head end, the cream of the pillow, the sheet turned down and the red blanket (Y03, Y08).</summary>
    Bed,

    /// <summary>The top of a bedroll's head half: a striped mat of cloth with the darker patch the rolled pillow lies on (Y03, Y08).</summary>
    Bedroll,

    /// <summary>The shop's board, first half: an arrow and TIE.</summary>
    SignTiendaA,

    /// <summary>The shop's board, second half: NDA.</summary>
    SignTiendaB,

    /// <summary>The river's board: an arrow and RÍO.</summary>
    SignRio,

    /// <summary>The mountain's board, first half: an arrow and MON.</summary>
    SignMontanaA,

    /// <summary>The mountain's board, second half: TAÑA.</summary>
    SignMontanaB,

    /// <summary>The front of the guide's head (S15).</summary>
    FaceGuide,

    /// <summary>The front of the shopkeeper's head.</summary>
    FaceShopkeeper,

    /// <summary>The front of the mayor's head.</summary>
    FaceMayor,

    /// <summary>The front of the player's head.</summary>
    FacePlayer,

    /// <summary>Woven cloth, nearly white: the clothes of the figures take their colour from the vertex.</summary>
    Cloth,

    /// <summary>Skin: the hands, arms, necks and the sides of the heads.</summary>
    Skin,

    /// <summary>Hair: streaked, nearly white, tinted by the vertex.</summary>
    Hair,

    /// <summary>The back of a backpack: a leather flap and a buckle.</summary>
    Backpack,

    /// <summary>The icon of a torch (the item).</summary>
    IconTorch,

    /// <summary>A signpost board with no word: the sides of a board that are not meant to be read (S15).</summary>
    SignBlank,

    /// <summary>The icon of the former book item (S20); no item names it since the book item was removed, kept so no other cell moves.</summary>
    IconBook,

    /// <summary>The front of the fisher's head (village-plan V05): a grey beard.</summary>
    FaceFisher,

    /// <summary>The front of the baker's head: a woman with auburn hair down the sides.</summary>
    FaceBaker,

    /// <summary>The front of the smith's head: black hair and a moustache.</summary>
    FaceSmith,

    /// <summary>The front of the farmer's head: sandy hair and freckles.</summary>
    FaceFarmer,

    /// <summary>The icon of a coin (the item, V05): a gold piece with a raised rim.</summary>
    IconCoin,

    /// <summary>The icon of an apple (the item): a red apple with a stalk and a leaf.</summary>
    IconApple,

    /// <summary>The icon of the axe (the item): a steel head on a wooden haft.</summary>
    IconAxe,

    /// <summary>The icon of a roast apple (the item, N07): the apple, browned and cooked, with a golden highlight.</summary>
    IconRoastApple,

    /// <summary>The top of a bed's foot half (Y08): the red blanket going on from the head half, with a fold across it and the frame at the foot end.</summary>
    BedFoot,

    /// <summary>The side of a bed's mattress (Y08): the blanket hanging over the edge, with a darker hem. Placed before the interface-only cells like the other world pictures.</summary>
    BedSide,

    /// <summary>The top and sides of a bedroll's foot half (Y08): the same striped mat as <see cref="Bedroll"/>, without the pillow's patch.</summary>
    BedrollFoot,

    /// <summary>Slate: dark blue-grey rock in horizontal bands (B10).</summary>
    Slate,

    /// <summary>Granite: pink-grey rock speckled with dark and light grains (B10).</summary>
    Granite,

    /// <summary>Limestone: pale cream rock with fine grain and faint seams (B10).</summary>
    Limestone,

    /// <summary>Gravel: loose grey pebbles (B10; the path's pebbles are brown).</summary>
    Gravel,

    /// <summary>Lava: bright orange with darker veins (B10); its glow comes from the light index.</summary>
    Lava,

    /// <summary>Bedrock: near-black, rough rock (B10).</summary>
    Bedrock,

    /// <summary>Iron ore: stone with tan flecks (B10).</summary>
    IronOre,

    /// <summary>Tin ore: stone with pale grey flecks (B10).</summary>
    TinOre,

    /// <summary>Copper ore: stone with orange and green flecks (B10).</summary>
    CopperOre,

    /// <summary>Basalt: dark charcoal rock in narrow columns (B11b).</summary>
    Basalt,

    /// <summary>The icon of the bowl (a station fixture, W07): a round earthenware bowl with a pale rim.</summary>
    IconBowl,

    /// <summary>The icon of the spoon (a station fixture, W07): a wooden spoon lying along the diagonal.</summary>
    IconSpoon,

    /// <summary>The icon of the oven (a station fixture, W07): a cobble vault with a fire in its arched mouth and a chimney.</summary>
    IconOven,

    /// <summary>The plain tile any icon key without art of its own is drawn as (W07): a grey rounded square.</summary>
    IconPlain,

    /// <summary>The icon of flour (the item, W10): a cloth sack tied at the neck. Placed after the interface-only cells so the world's mip levels do not move.</summary>
    IconFlour,

    /// <summary>The front of the innkeeper's head (Y06): silver hair pinned up, rosy cheeks. Placed last, so no other cell moves.</summary>
    FaceInnkeeper,

    /// <summary>The icon of the stake (the item, Y10): a pale wooden stake with a pointed foot and a red cloth flag. Placed last, so no other cell moves.</summary>
    IconStake,

    /// <summary>The icon of the camp kit (the item, Y11): a small green tent with a dark door and a rolled bedroll in front. Placed last, so no other cell moves.</summary>
    IconCampKit,

    /// <summary>The icon of a folded bolt of pale blue cloth (the item, I08a). Placed last, so no other cell moves.</summary>
    IconCloth,

    /// <summary>The icon of a brown hide (the item, I08a). Placed last, so no other cell moves.</summary>
    IconLeather,

    /// <summary>The icon of a grey iron ingot (the item, I08a). Placed last, so no other cell moves.</summary>
    IconIron,

    /// <summary>The icon of a straw hat with a red band (the item, I08a). Placed last, so no other cell moves.</summary>
    IconHat,

    /// <summary>The icon of an orange woolly cap with a pom-pom (the item, I08a). Placed last, so no other cell moves.</summary>
    IconCap,

    /// <summary>The icon of a cream shirt (the item, I08a). Placed last, so no other cell moves.</summary>
    IconShirt,

    /// <summary>The icon of an olive jacket (the item, I08a). Placed last, so no other cell moves.</summary>
    IconJacket,

    /// <summary>The icon of a wine-red coat (the item, I08a). Placed last, so no other cell moves.</summary>
    IconCoat,

    /// <summary>The icon of blue trousers (the item, I08a). Placed last, so no other cell moves.</summary>
    IconTrousers,

    /// <summary>The icon of a brown shoe (the item, I08a). Placed last, so no other cell moves.</summary>
    IconShoes,

    /// <summary>The icon of a steel helmet (the item, I08b). Placed last, so no other cell moves.</summary>
    IconHelmet,

    /// <summary>The icon of a steel cuirass (the item, I08b). Placed last, so no other cell moves.</summary>
    IconCuirass,

    /// <summary>The icon of a pair of steel greaves (the item, I08b). Placed last, so no other cell moves.</summary>
    IconGreaves,

    /// <summary>The icon of a steel-capped boot (the item, I08b). Placed last, so no other cell moves.</summary>
    IconBoots,

    /// <summary>The icon of a gold ring with a red gem (the item, I08b). Placed last, so no other cell moves.</summary>
    IconRing,

    /// <summary>The icon of a turquoise bracelet (the item, I08b). Placed last, so no other cell moves.</summary>
    IconBracelet,

    /// <summary>The icon of a brown belt with a gold buckle (the item, I08b). Placed last, so no other cell moves.</summary>
    IconBelt,

    /// <summary>The icon of a silver chain with a blue pendant (the item, I08b). Placed last, so no other cell moves.</summary>
    IconNecklace,

    /// <summary>The icon of a gold medallion on a cord (the item, I08b). Placed last, so no other cell moves.</summary>
    IconAmulet,

    /// <summary>The icon of a wine-red shield (the item, I08b). Placed last, so no other cell moves.</summary>
    IconShield,

    /// <summary>The icon of an iron lantern (the item, I08b). Placed last, so no other cell moves.</summary>
    IconLantern,

    /// <summary>The icon of a green backpack (the item, I08b). Placed last, so no other cell moves.</summary>
    IconBackpack,

    /// <summary>The icon of a tan sack (the item, I08b). Placed last, so no other cell moves.</summary>
    IconSack,

    /// <summary>The icon of an oak log on its side (the item, K05); no item names it since K15 (the log item is gone), kept so no other cell moves.</summary>
    IconOakLog,

    /// <summary>The icon of oak stairs (the item, K05). Placed last, so no other cell moves.</summary>
    IconOakStairs,

    /// <summary>The icon of an oak slab (the item, K05). Placed last, so no other cell moves.</summary>
    IconOakSlab,

    /// <summary>The icon of an oak fence (the item, K05). Placed last, so no other cell moves.</summary>
    IconOakFence,

    /// <summary>The icon of an oak fence gate (the item, K05). Placed last, so no other cell moves.</summary>
    IconOakFenceGate,

    /// <summary>The icon of an oak door (the item, K05). Placed last, so no other cell moves.</summary>
    IconOakDoor,

    /// <summary>The icon of an oak trapdoor (the item, K05). Placed last, so no other cell moves.</summary>
    IconOakTrapdoor,

    /// <summary>The lower half of an oak door (K04): planks in a frame, a panel and the handle. A world cell: placed last so no cell moves, and not interface-only (<see cref="IsUiOnly"/>).</summary>
    OakDoorLower,

    /// <summary>The upper half of an oak door (K04): planks in a frame, a small window and a panel.</summary>
    OakDoorUpper,

    /// <summary>An oak trapdoor (K04): planks in a frame with a ring handle.</summary>
    OakTrapdoor,

    /// <summary>The icon of a table (the item, K09). Placed last, so no other cell moves; interface-only like the other icons (<see cref="IsUiOnly"/>).</summary>
    IconTable,

    /// <summary>The icon of the planks item (K15): three boards stacked. Placed last; interface-only like the other icons (<see cref="IsUiOnly"/>).</summary>
    IconPlanks,

    /// <summary>Journal picture for diary.</summary>
    IconDiary,

    /// <summary>Journal picture for plot.</summary>
    IconPlot,

    /// <summary>Journal picture for camp.</summary>
    IconCamp,

    /// <summary>Journal picture for dough.</summary>
    IconDough,

    /// <summary>Journal picture for open hand.</summary>
    IconOpenHand,

    /// <summary>Journal picture for head.</summary>
    IconHead,

    /// <summary>Journal picture for body.</summary>
    IconBody,

    /// <summary>Journal picture for leg.</summary>
    IconLeg,

    /// <summary>Journal picture for foot.</summary>
    IconFoot,

    /// <summary>Journal picture for back.</summary>
    IconBack,

    /// <summary>Journal picture for armour.</summary>
    IconArmour,

    /// <summary>Journal picture for warmth.</summary>
    IconWarmth,

    /// <summary>Journal picture for bag.</summary>
    IconBag,

    /// <summary>Journal picture for clothes.</summary>
    IconClothes,

    /// <summary>Journal picture for mirror.</summary>
    IconMirror,

    /// <summary>Journal picture for note.</summary>
    IconNote,

    /// <summary>Journal picture for bakery.</summary>
    IconBakery,

    /// <summary>Journal picture for parcel.</summary>
    IconParcel,

    /// <summary>Journal picture for a word from conversation without its own art.</summary>
    IconSpeechBubble,
}

/// <summary>
/// Where each block face's picture lives in the block atlas, and its texture rectangle. The atlas is <see cref="Columns"/> x <see cref="Rows"/>
/// cells of <see cref="CellSize"/> pixels: the colour cells in the top <see cref="ColourRows"/> rows, and below them a grey copy of each cell in
/// the same place (<see cref="GreyPixelRectangle"/>; the greyscale A/B of D-game-6). <see cref="BlockArt"/> draws it, the renderer uploads it.
/// </summary>
public static class BlockAtlasLayout
{
    /// <summary>The size of one cell in pixels.</summary>
    public const int CellSize = 16;

    /// <summary>The cells in a row of the atlas.</summary>
    public const int Columns = 8;

    /// <summary>The rows of colour cells, at the top of the atlas.</summary>
    public const int ColourRows = 21; // 168 slots including journal pictures.

    /// <summary>The rows of the atlas: the colour cells, then their grey copies.</summary>
    public const int Rows = 2 * ColourRows;

    /// <summary>The atlas width in pixels.</summary>
    public const int Width = Columns * CellSize;

    /// <summary>The atlas height in pixels.</summary>
    public const int Height = Rows * CellSize;

    /// <summary>The number of cells in use.</summary>
    public static int CellCount => Enum.GetValues<BlockCell>().Length;

    /// <summary>
    /// The inset, in texels, that keeps the texture rectangle off the cell border, so that point sampling never picks a neighbour's texel
    /// along an edge.
    /// </summary>
    public const float Inset = 0.02f;

    /// <summary>The picture a face of a block shows. Air has none (the white cell is returned).</summary>
    public static BlockCell CellFor(BlockId block, BlockFace face)
    {
        var up = face == BlockFace.Up;
        var down = face == BlockFace.Down;
        return block switch
        {
            BlockId.Grass => up ? BlockCell.GrassTop : down ? BlockCell.Dirt : BlockCell.GrassSide,
            BlockId.Dirt => BlockCell.Dirt,
            BlockId.Stone => BlockCell.Stone,
            BlockId.MossyStone => BlockCell.MossyStone,
            BlockId.Cobble => BlockCell.Cobble,
            BlockId.Sand => BlockCell.Sand,
            BlockId.Trunk => up || down ? BlockCell.TrunkEnd : BlockCell.TrunkSide,
            BlockId.SpruceTrunk => up || down ? BlockCell.SpruceEnd : BlockCell.SpruceBark,
            BlockId.BirchTrunk => up || down ? BlockCell.BirchEnd : BlockCell.BirchBark,
            BlockId.Leaves => BlockCell.Leaves,
            BlockId.SpruceLeaves => BlockCell.SpruceLeaves,
            BlockId.BirchLeaves => BlockCell.BirchLeaves,
            BlockId.TallGrass => BlockCell.TallGrass,
            BlockId.Fern => BlockCell.Fern,
            BlockId.Reeds => BlockCell.Reeds,
            BlockId.YellowFlower => BlockCell.YellowFlower,
            BlockId.WhiteFlower => BlockCell.WhiteFlower,
            BlockId.Bush => BlockCell.Bush,
            BlockId.BerryBush => BlockCell.BerryBush,
            BlockId.Water => BlockCell.Water,
            BlockId.Path => up ? BlockCell.PathTop : BlockCell.Dirt,
            BlockId.Planks => BlockCell.Planks,
            BlockId.Door => BlockCell.DoorLeaf,
            BlockId.Table => up ? BlockCell.TableTop : down ? BlockCell.Planks : BlockCell.TableSide,
            BlockId.Torch or BlockId.PostTorch => up ? BlockCell.TorchFlame : BlockCell.TorchStick,
            BlockId.Stall => up ? BlockCell.StallTop : BlockCell.StallSide,
            BlockId.Roof => up ? BlockCell.RoofTop : BlockCell.RoofSide,
            BlockId.Fence => BlockCell.Fence,
            BlockId.Wall => BlockCell.Wall,
            BlockId.FireRing => BlockCell.FireRing,
            BlockId.Sign => BlockCell.SignBoard,
            BlockId.Bridge => up ? BlockCell.BridgeTop : BlockCell.BridgeSide,
            BlockId.Snow => up ? BlockCell.Snow : down ? BlockCell.Stone : BlockCell.SnowSide,
            BlockId.Timber => up || down ? BlockCell.TimberEnd : BlockCell.TimberSide,
            BlockId.Lantern => BlockCell.Lantern,
            BlockId.Crate => up || down ? BlockCell.CrateTop : BlockCell.CrateSide,
            BlockId.Counter => up ? BlockCell.Planks : BlockCell.CrateSide,
            BlockId.OakLog => up || down ? BlockCell.TrunkEnd : BlockCell.TrunkSide, // the upright log; the mesher turns it to its axis (K04, ChunkMesher.LogCell)
            BlockId.OakDoor => BlockCell.OakDoorLower, // the mesher picks the upper half by the state (K04)
            BlockId.OakTrapdoor => BlockCell.OakTrapdoor,
            BlockId.OakStairs or BlockId.OakSlab or BlockId.OakFence or BlockId.OakFenceGate => BlockCell.Planks,
            BlockId.Slate => BlockCell.Slate,
            BlockId.Granite => BlockCell.Granite,
            BlockId.Limestone => BlockCell.Limestone,
            BlockId.Gravel => BlockCell.Gravel,
            BlockId.Lava => BlockCell.Lava,
            BlockId.Bedrock => BlockCell.Bedrock,
            BlockId.IronOre => BlockCell.IronOre,
            BlockId.TinOre => BlockCell.TinOre,
            BlockId.CopperOre => BlockCell.CopperOre,
            BlockId.Basalt => BlockCell.Basalt,
            BlockId.AwningRed => BlockCell.AwningRed,
            BlockId.AwningWhite => BlockCell.AwningWhite,
            BlockId.Canvas => BlockCell.Canvas,
            BlockId.Chest => up || down ? BlockCell.ChestTop : BlockCell.ChestSide,
            BlockId.Farmland => up ? BlockCell.FarmlandTop : BlockCell.Dirt,
            BlockId.Wheat => BlockCell.Wheat,
            BlockId.Loaves => BlockCell.Loaves,
            BlockId.Apples => BlockCell.Apples,
            BlockId.Bottles => BlockCell.Bottles,
            BlockId.Bed => up ? BlockCell.Bed : BlockCell.BedSide,
            BlockId.BedFoot => up ? BlockCell.BedFoot : BlockCell.BedSide,
            BlockId.Bedroll => up ? BlockCell.Bedroll : BlockCell.BedrollFoot,
            BlockId.BedrollFoot => BlockCell.BedrollFoot,
            BlockId.SignTiendaA => Reads(face, BlockCell.SignTiendaA),
            BlockId.SignTiendaB => Reads(face, BlockCell.SignTiendaB),
            BlockId.SignRio => Reads(face, BlockCell.SignRio),
            BlockId.SignMontanaA => Reads(face, BlockCell.SignMontanaA),
            BlockId.SignMontanaB => Reads(face, BlockCell.SignMontanaB),
            _ => BlockCell.White,
        };
    }

    /// <summary>
    /// The picture of a signboard's face: the word on the south and west faces, which read left to right for someone standing on that side (the boards of the layout
    /// extend to the reader's right, and the textures run along the face that way), and a blank plank on the other four, where the word would read backwards.
    /// </summary>
    public static BlockCell Reads(BlockFace face, BlockCell word) => face is BlockFace.South or BlockFace.West ? word : BlockCell.SignBlank;

    /// <summary>
    /// Whether the cell at a column and a row of the colour block is one that is only ever drawn on the interface (W07: the station's icons from <see cref="BlockCell.IconBowl"/> on, with
    /// the plain tile). It is left out of the mip levels (<see cref="BlockArt.MipLevel"/>): the world never samples it, and the top levels average the whole atlas, so painting it would
    /// move the far horizon of every picture the game draws.
    /// </summary>
    /// <param name="column">The cell's column.</param>
    /// <param name="row">The cell's row within the colour block (a grey copy's row minus <see cref="ColourRows"/>).</param>
    public static bool IsUiOnly(int column, int row)
    {
        var index = (row * Columns) + column;
        return index >= (int)BlockCell.IconBowl && index is < (int)BlockCell.OakDoorLower or > (int)BlockCell.OakTrapdoor; // K04: the oak door and trapdoor cells come last but are world cells (K09: the table icon comes after them and is interface-only)
    }

    // The art by icon key (I01): the keys of items, station fixtures and journal pictures. An item's `icon` names one; a key with no art draws the fallback tile.
    private static readonly Dictionary<string, BlockCell> IconCells = new(StringComparer.Ordinal)
    {
        ["wood"] = BlockCell.IconWood,
        ["berry"] = BlockCell.IconBerry,
        ["torch"] = BlockCell.IconTorch, // S15: a stick with its flame, not the flame's square
        ["bottle"] = BlockCell.IconBottle,
        ["water-bottle"] = BlockCell.IconWaterBottle,
        ["bread"] = BlockCell.IconBread,
        ["coin"] = BlockCell.IconCoin,
        ["apple"] = BlockCell.IconApple,
        ["axe"] = BlockCell.IconAxe,
        ["roast-apple"] = BlockCell.IconRoastApple,
        ["flour"] = BlockCell.IconFlour,
        ["stake"] = BlockCell.IconStake,
        ["camp-kit"] = BlockCell.IconCampKit,
        ["cloth"] = BlockCell.IconCloth,
        ["leather"] = BlockCell.IconLeather,
        ["iron"] = BlockCell.IconIron,
        ["hat"] = BlockCell.IconHat,
        ["cap"] = BlockCell.IconCap,
        ["shirt"] = BlockCell.IconShirt,
        ["jacket"] = BlockCell.IconJacket,
        ["coat"] = BlockCell.IconCoat,
        ["trousers"] = BlockCell.IconTrousers,
        ["shoes"] = BlockCell.IconShoes,
        ["helmet"] = BlockCell.IconHelmet,
        ["cuirass"] = BlockCell.IconCuirass,
        ["greaves"] = BlockCell.IconGreaves,
        ["boots"] = BlockCell.IconBoots,
        ["ring"] = BlockCell.IconRing,
        ["bracelet"] = BlockCell.IconBracelet,
        ["belt"] = BlockCell.IconBelt,
        ["necklace"] = BlockCell.IconNecklace,
        ["amulet"] = BlockCell.IconAmulet,
        ["shield"] = BlockCell.IconShield,
        ["lantern"] = BlockCell.IconLantern,
        ["backpack"] = BlockCell.IconBackpack,
        ["sack"] = BlockCell.IconSack,
        ["planks"] = BlockCell.IconPlanks,
        ["oak-stairs"] = BlockCell.IconOakStairs,
        ["oak-slab"] = BlockCell.IconOakSlab,
        ["oak-fence"] = BlockCell.IconOakFence,
        ["oak-fence-gate"] = BlockCell.IconOakFenceGate,
        ["oak-door"] = BlockCell.IconOakDoor,
        ["oak-trapdoor"] = BlockCell.IconOakTrapdoor,
        ["table"] = BlockCell.IconTable,
        ["tall-grass"] = BlockCell.TallGrass, // G01: the plant items draw their block's own texture
        ["fern"] = BlockCell.Fern,
        ["reeds"] = BlockCell.Reeds,
        ["yellow-flower"] = BlockCell.YellowFlower,
        ["white-flower"] = BlockCell.WhiteFlower,
        ["bowl"] = BlockCell.IconBowl,
        ["spoon"] = BlockCell.IconSpoon,
        ["oven"] = BlockCell.IconOven,
        ["book"] = BlockCell.IconBook,
        ["diary"] = BlockCell.IconDiary,
        ["plot"] = BlockCell.IconPlot,
        ["camp"] = BlockCell.IconCamp,
        ["dough"] = BlockCell.IconDough,
        ["open-hand"] = BlockCell.IconOpenHand,
        ["head"] = BlockCell.IconHead,
        ["body"] = BlockCell.IconBody,
        ["leg"] = BlockCell.IconLeg,
        ["foot"] = BlockCell.IconFoot,
        ["back"] = BlockCell.IconBack,
        ["armour"] = BlockCell.IconArmour,
        ["warmth"] = BlockCell.IconWarmth,
        ["bag"] = BlockCell.IconBag,
        ["clothes"] = BlockCell.IconClothes,
        ["mirror"] = BlockCell.IconMirror,
        ["note"] = BlockCell.IconNote,
        ["bakery"] = BlockCell.IconBakery,
        ["parcel"] = BlockCell.IconParcel,
    };

    /// <summary>The atlas keys available to items, station fixtures and journal entries.</summary>
    public static IReadOnlySet<string> IconKeys { get; } = IconCells.Keys.ToHashSet(StringComparer.Ordinal);

    /// <summary>The cell that draws an item as an icon (the hotbar and the held item): the one its <see cref="ItemDefinition.Icon"/> key names, or the fallback tile (<see cref="BlockCell.IconPlain"/>) when the atlas has no art for the key.</summary>
    /// <param name="item">The item's definition.</param>
    public static BlockCell IconFor(ItemDefinition item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return IconForKey(item.Icon);
    }

    /// <summary>
    /// The cell that draws an icon by its key (W07: a station fixture's <c>icon</c> in <c>stations.json</c>, an item's <c>icon</c> in <c>items.json</c>, or a made thing's noun). A key with no art of its own draws the plain tile, so a
    /// fixture or an item added to the content never shows as a hole.
    /// </summary>
    /// <param name="key">The icon key (<c>bowl</c>, <c>spoon</c>, <c>oven</c>, an item's key, or any other).</param>
    public static BlockCell IconForKey(string key) => IconCells.TryGetValue(key, out var cell) ? cell : BlockCell.IconPlain;

    /// <summary>The cell's rectangle in pixels of the atlas texture (x, y, width, height).</summary>
    public static (int X, int Y, int Width, int Height) PixelRectangle(BlockCell cell)
    {
        var index = (int)cell;
        return ((index % Columns) * CellSize, (index / Columns) * CellSize, CellSize, CellSize);
    }

    /// <summary>
    /// The cell's rectangle in pixels of its grey copy: the same column, one block of <see cref="ColourRows"/> rows further down.
    /// </summary>
    public static (int X, int Y, int Width, int Height) GreyPixelRectangle(BlockCell cell)
    {
        var (x, y, w, h) = PixelRectangle(cell);
        return (x, y + (ColourRows * CellSize), w, h);
    }

    /// <summary>
    /// The texture rectangle of a cell, inset by <see cref="Inset"/> texels: (u0, v0, u1, v1), v growing downward. With <paramref name="grey"/>
    /// it is the rectangle of the cell's grey copy.
    /// </summary>
    public static (float U0, float V0, float U1, float V1) Uv(BlockCell cell, bool grey = false)
    {
        var (x, y, w, h) = grey ? GreyPixelRectangle(cell) : PixelRectangle(cell);
        return ((x + Inset) / Width, (y + Inset) / Height, (x + w - Inset) / Width, (y + h - Inset) / Height);
    }
}
