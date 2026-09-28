using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace BlastGame.Gameplay
{
    /// <summary>Draws a Board and animates the changes of each turn.</summary>
    [RequireComponent(typeof(BreakEffectPlayer))]
    [RequireComponent(typeof(RocketEffectPlayer))]
    [RequireComponent(typeof(BlastEffectPlayer))]
    public class BoardView : MonoBehaviour
    {
        // A rocket flies one cell in this many seconds.
        private const float RocketSecondsPerCell = 0.05f;

        // A blast square (TNT) spreads one ring further out in this many seconds: twice as fast as a rocket,
        // so the outer ring breaks right after the inner one.
        private const float BlastSecondsPerRing = 0.025f;

        // Items above start falling a moment after the last pop, so the break is seen first.
        private const float FallDelayAfterLastPop = 0.15f;

        private const float HalfCell = 0.5f;

        // A big turn can pop ~90 items (a puff and a few fragments each, 4 tweens per fragment)
        // while up to a dozen rocket halves leave flames and stars behind.
        private const int TweenCapacity = 4000;
        private const int SequenceCapacity = 400;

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
        private RocketEffectPlayer _rocketEffects;
        private BlastEffectPlayer _blastEffects;
        private Board _board;
        private SpecialItemRules _specialItemRules;

        private void Awake()
        {
            // The effect players live on the same GameObject (guaranteed by RequireComponent).
            _breakEffects = GetComponent<BreakEffectPlayer>();
            _rocketEffects = GetComponent<RocketEffectPlayer>();
            _blastEffects = GetComponent<BlastEffectPlayer>();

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
            Sequence sequence = DOTween.Sequence().SetLink(gameObject);
            Vector3 tappedPosition = GetLocalPosition(result.TappedCell, Vector2Int.one);

            // When every cell is reached. A combo only goes off once its special items have slid together.
            float firstExplosionTime = result.IsCombo ? ItemView.MergeDuration : 0f;
            ExplosionTimeline timeline = new ExplosionTimeline(result.Explosions, firstExplosionTime,
                RocketSecondsPerCell, BlastSecondsPerRing);

            ScheduleHits(sequence, result, timeline);
            SlideInto(sequence, result.ComboMembers, tappedPosition);
            float lastPopTime = ScheduleRemovals(sequence, result, timeline);
            ScheduleExplosions(sequence, result, timeline);

            float fallStartTime = lastPopTime + FallDelayAfterLastPop;

            // The merge goes before the falls: the new special item's view must exist, because it can fall this turn too.
            if (result.CreatedSpecial != null)
                fallStartTime = Mathf.Max(fallStartTime, ScheduleMerge(sequence, result, tappedPosition));

            ScheduleFalls(sequence, result, fallStartTime);

            sequence.OnComplete(() =>
            {
                RefreshHints();
                onComplete?.Invoke();
            });
        }

        /// <summary>
        /// Items that were hit and survived react the moment the explosion reaches them.
        /// If their look changed (a vase cracks, a chalice box door opens), they puff and shed a few fragments.
        /// </summary>
        private void ScheduleHits(Sequence sequence, TurnResult result, ExplosionTimeline timeline)
        {
            for (int i = 0; i < result.Hit.Count; i++)
            {
                Item item = result.Hit[i];

                if (!_views.TryGetValue(item, out ItemView view))
                    continue;

                // Where it was when it got hit: it may fall to another cell later this turn.
                Vector2Int cell = GetCellBeforeFalls(item, result);
                Sprite sprite = spriteCatalog.GetSprite(item);
                ParticleSet particles = spriteCatalog.GetHitParticles(item);
                Vector3 position = GetLocalPosition(cell, item.Size);

                sequence.InsertCallback(timeline.GetReachTime(cell, item.Size), () =>
                {
                    if (view.OnHit(sprite))
                        _breakEffects.Play(particles, position, item.Size, cellSize.x);
                });
            }
        }

        /// <summary>
        /// Removed items vanish the moment the explosion reaches them, and their break takes their place in the same instant.
        /// Returns the time of the last pop.
        /// </summary>
        private float ScheduleRemovals(Sequence sequence, TurnResult result, ExplosionTimeline timeline)
        {
            float lastPopTime = 0f;

            for (int i = 0; i < result.Removed.Count; i++)
            {
                Item item = result.Removed[i];

                if (!_views.TryGetValue(item, out ItemView view))
                    continue;

                float popTime = timeline.GetReachTime(item.Position, item.Size);
                ParticleSet particles = spriteCatalog.GetBreakParticles(item);
                Vector3 position = GetLocalPosition(item.Position, item.Size);

                sequence.InsertCallback(popTime, () =>
                {
                    view.Remove();
                    _breakEffects.Play(particles, position, item.Size, cellSize.x);
                });

                lastPopTime = Mathf.Max(lastPopTime, popTime);
                _views.Remove(item);
            }

            return lastPopTime;
        }

        /// <summary>Every explosion, the moment it goes off, fires its rockets and flashes its blast squares.</summary>
        private void ScheduleExplosions(Sequence sequence, TurnResult result, ExplosionTimeline timeline)
        {
            for (int i = 0; i < result.Explosions.Count; i++)
            {
                Explosion explosion = result.Explosions[i].Explosion;
                float startTime = timeline.GetStartTime(explosion);

                for (int j = 0; j < explosion.RocketLines.Count; j++)
                    LaunchRocket(sequence, explosion.RocketLines[j], startTime);

                for (int j = 0; j < explosion.BlastSquares.Count; j++)
                    FlashBlastSquare(sequence, explosion.BlastSquares[j], startTime);
            }
        }

        /// <summary>A big cube group slides into the tapped cell, then the new special item pops out there. Returns when it has fully appeared.</summary>
        private float ScheduleMerge(Sequence sequence, TurnResult result, Vector3 tappedPosition)
        {
            SlideInto(sequence, result.Merged, tappedPosition);

            ItemView specialView = CreateView(result.CreatedSpecial, tappedPosition);
            sequence.Insert(ItemView.MergeDuration, specialView.PlayAppear());
            return ItemView.MergeDuration + ItemView.AppearDuration;
        }

        /// <summary>Items fall into the gaps and new cubes drop in from above, all starting at 'startTime'.</summary>
        private void ScheduleFalls(Sequence sequence, TurnResult result, float startTime)
        {
            for (int i = 0; i < result.Falls.Count; i++)
            {
                ItemMove move = result.Falls[i];
                ItemView view = _views[move.Item];
                sequence.Insert(startTime, view.PlayFall(GetLocalPosition(move.To, move.Item.Size), move.Distance));
            }

            for (int i = 0; i < result.Spawns.Count; i++)
            {
                ItemMove move = result.Spawns[i];
                ItemView view = CreateView(move.Item, GetLocalPosition(move.From, move.Item.Size));
                sequence.Insert(startTime, view.PlayFall(GetLocalPosition(move.To, move.Item.Size), move.Distance));
            }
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

        /// <summary>The cell an item was in before this turn's falls (a hit item may fall afterwards).</summary>
        private static Vector2Int GetCellBeforeFalls(Item item, TurnResult result)
        {
            for (int i = 0; i < result.Falls.Count; i++)
            {
                if (result.Falls[i].Item == item)
                    return result.Falls[i].From;
            }

            return item.Position;
        }

        /// <summary>
        /// A rocket splits into two halves that fly apart from its start cell at one cell per RocketSecondsPerCell,
        /// each until it has completely left the board.
        /// </summary>
        private void LaunchRocket(Sequence sequence, RocketLine line, float startTime)
        {
            bool horizontal = line.Direction == RocketDirection.Horizontal;
            int boardLength = horizontal ? _board.Width : _board.Height;
            int startIndex = horizontal ? line.Start.x : line.Start.y;
            Vector3 cellStep = horizontal ? new Vector3(cellSize.x, 0f, 0f) : new Vector3(0f, cellSize.y, 0f);

            // A half has fully left the board once its centre is half a rocket length past the board's edge.
            float overshoot = RocketEffectPlayer.HalfSizeInCells * 0.5f;
            float cellsForward = boardLength - startIndex - HalfCell + overshoot;
            float cellsBackward = startIndex + HalfCell + overshoot;

            Vector3 start = GetLocalPosition(line.Start, Vector2Int.one);
            LaunchRocketHalf(sequence, spriteCatalog.GetRocketHalf(line.Direction, true), start, cellStep, cellsForward, startTime);
            LaunchRocketHalf(sequence, spriteCatalog.GetRocketHalf(line.Direction, false), start, -cellStep, cellsBackward, startTime);
        }

        private void LaunchRocketHalf(Sequence sequence, Sprite sprite, Vector3 from, Vector3 cellStep, float cells, float startTime)
        {
            Vector3 to = from + cellStep * cells;
            float duration = cells * RocketSecondsPerCell;

            sequence.InsertCallback(startTime, () => _rocketEffects.Launch(sprite, from, to, duration, cellSize.x));
        }

        /// <summary>A blast square (TNT) lights up with a flash and a shockwave the size of its area.</summary>
        private void FlashBlastSquare(Sequence sequence, BlastSquare square, float startTime)
        {
            Vector3 center = GetLocalPosition(square.Center, Vector2Int.one);
            float areaWidth = square.SideLength * cellSize.x;

            sequence.InsertCallback(startTime, () => _blastEffects.Play(center, areaWidth));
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