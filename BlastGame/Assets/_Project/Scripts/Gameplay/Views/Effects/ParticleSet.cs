using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlastGame.Gameplay
{
    public enum ParticleSpawnMode
    {
        /// <summary>Random pieces from the list, a fixed number per cell (interchangeable chunks).</summary>
        RandomBurst,

        /// <summary>Every sprite exactly once, at its real size (the distinct pieces of one object).</summary>
        EachPieceOnce
    }

    /// <summary>The fragments one kind of item breaks into, and how to show them.</summary>
    [Serializable]
    public class ParticleSet
    {
        public static readonly ParticleSet None = new ParticleSet();

        [SerializeField] private Sprite[] sprites = new Sprite[0];

        [Tooltip("Multiplies each sprite's own size. The art is drawn at different resolutions, so each set has its own scale.")]
        [SerializeField] private float scale = 0.3f;

        [SerializeField] private ParticleSpawnMode mode = ParticleSpawnMode.RandomBurst;

        public ParticleSet()
        {
        }

        public ParticleSet(float scale, ParticleSpawnMode mode)
        {
            this.scale = scale;
            this.mode = mode;
        }

        public IReadOnlyList<Sprite> Sprites => sprites;
        public float Scale => scale;
        public ParticleSpawnMode Mode => mode;
        public bool IsEmpty => sprites == null || sprites.Length == 0;
    }
}