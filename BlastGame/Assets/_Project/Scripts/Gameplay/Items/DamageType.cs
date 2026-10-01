namespace BlastGame.Gameplay
{
    /// <summary>What hit an item.</summary>
    public enum DamageType
    {
        /// <summary>Cubes blasted right next to the item.</summary>
        Blast,

        /// <summary>A special item's explosion (a rocket or a TNT, alone or in a combo) reached the item.</summary>
        Explosion
    }
}