using System;

namespace BlastGame.Gameplay
{
    /// <summary>Creates board items from the codes used in the level files, and during play.</summary>
    public class ItemFactory
    {
        private static readonly CubeColor[] AllColors =
        {
            CubeColor.Red,
            CubeColor.Green,
            CubeColor.Blue,
            CubeColor.Yellow
        };

        private readonly Random _random;

        public ItemFactory(Random random)
        {
            _random = random;
        }

        /// <summary>
        /// Creates the item for a level code. Returns null for the cbBR, cbTL and cbTR parts,
        /// because the single ChaliceBox created for cbBL already covers those cells.
        /// </summary>
        public Item Create(string code)
        {
            switch (code)
            {
                case "r": return new Cube(CubeColor.Red);
                case "g": return new Cube(CubeColor.Green);
                case "b": return new Cube(CubeColor.Blue);
                case "y": return new Cube(CubeColor.Yellow);
                case "rand": return CreateRandomCube();

                case "hro": return new Rocket(RocketDirection.Horizontal);
                case "vro": return new Rocket(RocketDirection.Vertical);
                case "t": return new Tnt();

                case "s": return new Stone();
                case "v": return new Vase();

                case "cbBL": return new ChaliceBox();
                case "cbBR":
                case "cbTL":
                case "cbTR":
                    return null;

                default:
                    throw new ArgumentException($"Unknown item code '{code}'");
            }
        }

        /// <summary>A cube of a random color. Also used to refill the board from the top.</summary>
        public Cube CreateRandomCube()
        {
            CubeColor color = AllColors[_random.Next(AllColors.Length)];
            return new Cube(color);
        }

        
        /// <summary>Creates the special item a recipe describes, using this factory's random source.
        /// Preferred this since the factory stays the only place where an item is created + everything uses same random source to preserve
        /// randomness of the distribution across the game
        /// </summary>
        public SpecialItem CreateSpecialItem(SpecialItemRecipe recipe)
        {
            return recipe.Create(_random);
        }
    }
}