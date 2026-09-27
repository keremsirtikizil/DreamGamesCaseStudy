using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Draws a Board and animates the changes of each turn.</summary>
    [RequireComponent(typeof(BreakEffectPlayer))]
    public class BoardView : MonoBehaviour
    {
        // Explosions travel at this speed: seconds per cell.
        private const float ExplosionDelayPerCell = 0.05f;

        // Flying rocket halves are drawn above the break fragments (2500), so debris never covers a rocket.
        private const int RocketHalfSortingOrder = 2800;

        // A big explosion can pop ~90 items, each scattering a few fragments with 4 tweens each.
        private const int TweenCapacity = 2000;
        private const int SequenceCapacity = 250;

        [Tooltip("The view used for any item that no special view below can show.")]
        [SerializeField] private ItemView itemViewPrefab;

        [Tooltip("Views for items that need more than a sprite (e.g. the chalice box). The first one whose CanShow accepts an item is used.")]
        [SerializeField] private List<ItemView> specialViewPrefabs = new List<ItemView>();

        [SerializeField] private ItemSpriteCatalog spriteCatalog;
        [SerializeField] private SpriteRenderer frame;

        [Tooltip("Hides items outside the board, e.g. new cubes before they drop in.")]
        [SerializeField] private SpriteMask mask;

        [Tooltip("Size of one cell in world units (a cube sprite is 1.42 wide).")]
        [SerializeField] private Vector2 cellSize = new Vector2(1.42f, 1.42f);

        [Tooltip("Space between the outer cells and the frame edge.")]
        [SerializeField] private float framePadding = 0.3f;

        [Tooltip("The board is scaled down to fit inside this area (world units).")]
        [SerializeField] private Vector2 maxSize = new Vector2(10.4f, 11f);

        private readonly Dictionary<Item, ItemView> _views = new Dictionary<Item, ItemView>();
        private BreakEffectPlayer _breakEffects;
        private Board _board;
        private SpecialItemRules _specialItemRules;

        private void Awake()
        {
            // The break effect player lives on the same GameObject (guaranteed by RequireComponent).
            _breakEffects = GetComponent<BreakEffectPlayer>();

            // Reserve room up front so DOTween doesn't have to grow mid-game.
            DOTween.SetTweensCapacity(TweenCapacity, SequenceCapacity);
        }

        public void Build(Board board, SpecialItemRules specialItemRules)
        {
            _board = board;
            _specialItemRules = specialItemRules;

            Vector2 boardSize = new Vector2(board.Width * cellSize.x, board.Height * cellSize.y);
            Vector2 frameSize = boardSize + new Vector2(framePadding * 2f, framePadding * 2f);
            frame.size = frameSize;
            FitMaskTo(frameSize);
            FitInside(frameSize);

            for (int y = 0; y < board.Height; y++)
            {
                for (int x = 0; x < board.Width; x++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    Item item = board.GetItem(cell);

                    // Empty cell, or one of the extra cells of a 2x2 item (only draw it once, at its origin).
                    if (item == null || item.Position != cell)
                        continue;

                    CreateView(item, GetLocalPosition(item.Position, item.Size));
                }
            }

            RefreshHints();
        }

        /// <summary>Converts a world position (e.g. where the player tapped) to a board cell.</summary>
        public bool TryGetCell(Vector3 worldPosition, out Vector2Int cell)
        {
            cell = default;

            if (_board == null)
                return false;

            Vector3 local = transform.InverseTransformPoint(worldPosition);
            int x = Mathf.FloorToInt(local.x / cellSize.x + _board.Width * 0.5f);
            int y = Mathf.FloorToInt(local.y / cellSize.y + _board.Height * 0.5f);
            cell = new Vector2Int(x, y);

            return _board.IsInside(cell);
        }

        /// <summary>Animates everything that happened in one turn, then calls onComplete.</summary>
        public void PlayTurn(TurnResult result, Action onComplete)
        {
            Sequence sequence = DOTween.Sequence();
            Vector3 tappedPosition = GetLocalPosition(result.TappedCell, Vector2Int.one);
            float lastPopTime = 0f;

            // 1. Items that were hit and survived react when the explosion reaches them.
            //    If their look changed (a vase cracks, a chalice box door opens), a few fragments fly off.
            for (int i = 0; i < result.Hit.Count; i++)
            {
                Item item = result.Hit[i];

                if (_views.TryGetValue(item, out ItemView view))
                {
                    Sprite sprite = spriteCatalog.GetSprite(item);
                    ParticleSet particles = spriteCatalog.GetHitParticles(item);
                    Vector3 position = GetLocalPosition(item.Position, item.Size);

                    sequence.InsertCallback(GetPopDelay(item.Position, result), () =>
                    {
                        if (view.OnHit(sprite))
                            _breakEffects.Play(particles, position, item.Size);
                    });
                }
            }

            // 2. Combo: the special items slide into the tapped cell, then explode together.
            SlideInto(sequence, result.ComboMembers, tappedPosition);

            // 3. Removed items pop and break into fragments at the moment the explosion reaches them.
            for (int i = 0; i < result.Removed.Count; i++)
            {
                Item item = result.Removed[i];

                if (_views.TryGetValue(item, out ItemView view))
                {
                    float delay = GetPopDelay(item.Position, result);
                    ParticleSet particles = spriteCatalog.GetBreakParticles(item);
                    Vector3 position = GetLocalPosition(item.Position, item.Size);

                    sequence.Insert(delay, view.PlayRemove());
                    sequence.InsertCallback(delay, () => _breakEffects.Play(particles, position, item.Size));
                    lastPopTime = Mathf.Max(lastPopTime, delay);
                    _views.Remove(item);
                }
            }

            // 4. Every rocket that flew sends its two halves apart. Rockets from the same explosion launch together.
            for (int i = 0; i < result.RocketLaunches.Count; i++)
            {
                RocketLaunch launch = result.RocketLaunches[i];
                LaunchRocketHalves(sequence, launch.Line, GetLaunchTime(launch, result));
            }

            float fallStartTime = lastPopTime + ItemView.RemoveDuration;

            // 5. A big cube group slides into the tapped cell, then the new special item pops out there.
            if (result.CreatedSpecial != null)
            {
                SlideInto(sequence, result.Merged, tappedPosition);

                ItemView specialView = CreateView(result.CreatedSpecial, tappedPosition);
                sequence.Insert(ItemView.MergeDuration, specialView.PlayAppear());
                fallStartTime = Mathf.Max(fallStartTime, ItemView.MergeDuration + ItemView.AppearDuration);
            }

            // 6. Items fall into the gaps and new cubes drop in from above.
            for (int i = 0; i < result.Falls.Count; i++)
            {
                ItemMove move = result.Falls[i];
                ItemView view = _views[move.Item];
                sequence.Insert(fallStartTime, view.PlayFall(GetLocalPosition(move.To, move.Item.Size), move.Distance));
            }

            for (int i = 0; i < result.Spawns.Count; i++)
            {
                ItemMove move = result.Spawns[i];
                ItemView view = CreateView(move.Item, GetLocalPosition(move.From, move.Item.Size));
                sequence.Insert(fallStartTime, view.PlayFall(GetLocalPosition(move.To, move.Item.Size), move.Distance));
            }

            sequence.OnComplete(() =>
            {
                RefreshHints();
                onComplete?.Invoke();
            });
        }

        /// <summary>Slides items into 'target' (merges and combos), after which their views are deleted.</summary>
        private void SlideInto<T>(Sequence sequence, IReadOnlyList<T> items, Vector3 target) where T : Item
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (_views.TryGetValue(items[i], out ItemView view))
                {
                    sequence.Insert(0f, view.PlayMergeInto(target));
                    _views.Remove(items[i]);
                }
            }
        }

        /// <summary>
        /// When something at 'cell' should pop. A normal blast pops everything at once.
        /// After an explosion, a cell on a rocket's path pops when that rocket reaches it (the earliest one, if several cross it);
        /// any other cell (e.g. in a TNT area) pops as the explosion spreads outward from the tapped cell.
        /// </summary>
        private float GetPopDelay(Vector2Int cell, TurnResult result)
        {
            if (!result.HasExplosion)
                return 0f;

            float earliestRocket = float.MaxValue;

            for (int i = 0; i < result.RocketLaunches.Count; i++)
            {
                RocketLaunch launch = result.RocketLaunches[i];

                if (!IsOnLine(cell, launch.Line))
                    continue;

                float arrival = GetLaunchTime(launch, result) + DistanceAlongLine(cell, launch.Line) * ExplosionDelayPerCell;
                earliestRocket = Mathf.Min(earliestRocket, arrival);
            }

            if (earliestRocket < float.MaxValue)
                return earliestRocket;

            return GetExplosionStartTime(result) + ManhattanDistance(cell, result.TappedCell) * ExplosionDelayPerCell;
        }

        /// <summary>When a rocket takes off: when the explosion that fired it reaches its origin.</summary>
        private float GetLaunchTime(RocketLaunch launch, TurnResult result)
        {
            return GetExplosionStartTime(result) + ManhattanDistance(launch.Origin, result.TappedCell) * ExplosionDelayPerCell;
        }

        /// <summary>A combo only starts once its special items have slid together.</summary>
        private static float GetExplosionStartTime(TurnResult result)
        {
            return result.IsCombo ? ItemView.MergeDuration : 0f;
        }

        private static bool IsOnLine(Vector2Int cell, RocketLine line)
        {
            return line.Direction == RocketDirection.Horizontal ? cell.y == line.Start.y : cell.x == line.Start.x;
        }

        private static int DistanceAlongLine(Vector2Int cell, RocketLine line)
        {
            return line.Direction == RocketDirection.Horizontal
                ? Mathf.Abs(cell.x - line.Start.x)
                : Mathf.Abs(cell.y - line.Start.y);
        }

        private static int ManhattanDistance(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        /// <summary>A rocket's two halves fly apart from its start cell, one cell per ExplosionDelayPerCell.</summary>
        private void LaunchRocketHalves(Sequence sequence, RocketLine line, float startTime)
        {
            bool horizontal = line.Direction == RocketDirection.Horizontal;
            Vector3 forward = horizontal ? Vector3.right : Vector3.up;
            int cellsToTravel = horizontal ? _board.Width : _board.Height;
            float distance = cellsToTravel * (horizontal ? cellSize.x : cellSize.y);
            float duration = cellsToTravel * ExplosionDelayPerCell;
            Vector3 start = GetLocalPosition(line.Start, Vector2Int.one);

            LaunchRocketHalf(sequence, spriteCatalog.GetRocketHalf(line.Direction, true), start, start + forward * distance, startTime, duration);
            LaunchRocketHalf(sequence, spriteCatalog.GetRocketHalf(line.Direction, false), start, start - forward * distance, startTime, duration);
        }

        private void LaunchRocketHalf(Sequence sequence, Sprite sprite, Vector3 from, Vector3 to, float startTime, float duration)
        {
            SpriteRenderer half = CreateRocketHalfSprite(sprite, from);
            half.enabled = false; // hidden until its rocket goes off

            sequence.InsertCallback(startTime, () => half.enabled = true);
            sequence.Insert(startTime, half.transform.DOLocalMove(to, duration)
                .SetEase(Ease.Linear)
                .OnComplete(() => Destroy(half.gameObject)));
        }

        /// <summary>A temporary rocket-half sprite, one cell wide, drawn above items and debris and clipped by the board mask.</summary>
        private SpriteRenderer CreateRocketHalfSprite(Sprite sprite, Vector3 localPosition)
        {
            GameObject half = new GameObject(sprite.name);
            half.transform.SetParent(transform, false);
            half.transform.localPosition = localPosition;

            float scale = cellSize.x / sprite.bounds.size.x;
            half.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer spriteRenderer = half.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = RocketHalfSortingOrder;
            spriteRenderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            return spriteRenderer;
        }

        /// <summary>Shows a hint on every cube whose group is big enough to create a special item.</summary>
        private void RefreshHints()
        {
            List<List<Cube>> groups = GroupFinder.FindAllCubeGroups(_board);

            for (int g = 0; g < groups.Count; g++)
            {
                List<Cube> group = groups[g];
                SpecialItemRecipe recipe = _specialItemRules.GetRecipe(group.Count);

                for (int i = 0; i < group.Count; i++)
                {
                    Cube cube = group[i];

                    if (!_views.TryGetValue(cube, out ItemView view))
                        continue;

                    // No recipe for this group size: show the plain cube.
                    Sprite sprite = recipe != null ? recipe.GetHintSprite(cube.Color) : spriteCatalog.GetSprite(cube);
                    view.SetSprite(sprite);
                }
            }
        }

        /// <summary>Centre of an item's area, relative to the board's centre.</summary>
        private Vector3 GetLocalPosition(Vector2Int origin, Vector2Int size)
        {
            float x = (origin.x + size.x * 0.5f) * cellSize.x - _board.Width * cellSize.x * 0.5f;
            float y = (origin.y + size.y * 0.5f) * cellSize.y - _board.Height * cellSize.y * 0.5f;
            return new Vector3(x, y, 0f);
        }

        private ItemView CreateView(Item item, Vector3 localPosition)
        {
            ItemView view = Instantiate(GetViewPrefab(item), transform);
            view.transform.localPosition = localPosition;
            view.Show(item, spriteCatalog.GetSprite(item), item.Size.x * cellSize.x);
            _views.Add(item, view);
            return view;
        }

        /// <summary>The first special view that says it can show this item, otherwise the plain item view.</summary>
        private ItemView GetViewPrefab(Item item)
        {
            for (int i = 0; i < specialViewPrefabs.Count; i++)
            {
                ItemView prefab = specialViewPrefabs[i];

                if (prefab != null && prefab.CanShow(item))
                    return prefab;
            }

            return itemViewPrefab;
        }

        /// <summary>Stretches the mask sprite to cover exactly the frame.</summary>
        private void FitMaskTo(Vector2 size)
        {
            Vector3 spriteSize = mask.sprite.bounds.size;
            mask.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
        }

        /// <summary>Scales the whole board down (never up) so it fits inside maxSize.</summary>
        private void FitInside(Vector2 size)
        {
            float scale = Mathf.Min(1f, Mathf.Min(maxSize.x / size.x, maxSize.y / size.y));
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}