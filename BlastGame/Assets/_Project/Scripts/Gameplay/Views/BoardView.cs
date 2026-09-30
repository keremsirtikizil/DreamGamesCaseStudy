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

        // Items start to fall this long after the gaps below them open, so falls follow the pops closely.
        private const float FallDelayAfterEmptied = 0.05f;

        // Items above a rocket's lane start to fall this long after that rocket has completely left the board
        // (0 = the moment it's gone). Its exact exit time is worked out from its flight, so no per-case tuning is needed.
        private const float FallDelayAfterRocketLeaves = 0f;

        private const float HalfCell = 0.5f;

        // Item art is a little taller than its cell and sticks out below it by up to this share of a cell
        // (a cube is 1.62 tall in a 1.42 cell: 0.1 above and below).
        private const float ArtOverhang = 0.1f;

        // A big turn can pop ~90 items (a ring, stars and a few fragments each, 3-4 tweens per piece)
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

        [Header("Camera shake")]
        [Tooltip("The camera shake on the Main Camera. Optional: leave it empty for no shaking.")]
        [SerializeField] private CameraShake cameraShake;

        [Tooltip("Played when a TNT blast goes off (a lone TNT, or one set off in a chain).")]
        [SerializeField] private ShakeSettings blastShake = new ShakeSettings(0.15f, 0.3f, 20);

        [Tooltip("Played when a combo with a TNT goes off (TNT + Rocket, TNT + TNT). Stronger than a blast. " +
                 "Rocket + Rocket doesn't shake: nothing explodes, the rockets just fly.")]
        [SerializeField] private ShakeSettings comboShake = new ShakeSettings(0.3f, 0.45f, 25);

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

        /// <summary>
        /// Animates everything that happened in one turn, then calls onComplete once the board has settled.
        /// For each goal in 'completedGoals', 'onGoalCompleted' is called the moment its last obstacle breaks on screen.
        /// </summary>
        public void PlayTurn(TurnResult result, IReadOnlyList<Goal> completedGoals, Action<Goal> onGoalCompleted, Action onComplete)
        {
            Sequence sequence = DOTween.Sequence().SetLink(gameObject);
            Vector3 tappedPosition = GetLocalPosition(result.TappedCell, Vector2Int.one);

            // When every cell is reached. A combo only goes off once its special items have slid together.
            float firstExplosionTime = result.IsCombo ? ItemView.MergeDuration : 0f;
            ExplosionTimeline explosionTimeline = new ExplosionTimeline(result.Explosions, firstExplosionTime,
                RocketSecondsPerCell, BlastSecondsPerRing);

            // When each cell is emptied, so the items above can start falling right after.
            FallTimeline fallTimeline = new FallTimeline(FallDelayAfterEmptied);

            ScheduleHits(sequence, result, explosionTimeline);
            SlideInto(sequence, result.ComboMembers, tappedPosition, fallTimeline);
            ScheduleRemovals(sequence, result, explosionTimeline, fallTimeline);
            ScheduleCompletedGoals(sequence, result, explosionTimeline, completedGoals, onGoalCompleted);
            ScheduleExplosions(sequence, result, explosionTimeline, fallTimeline);

            // Only a combo with an explosive (a TNT) really explodes; rockets on their own just fly.
            if (result.IsCombo && HasExplosive(result.ComboMembers))
                ScheduleShake(sequence, firstExplosionTime, comboShake);

            // The merge goes before the falls: the new special item's view must exist, because it can fall this turn too.
            float specialReadyTime = result.CreatedSpecial != null
                ? ScheduleMerge(sequence, result, tappedPosition, fallTimeline)
                : 0f;

            ScheduleFalls(sequence, result, explosionTimeline, fallTimeline, specialReadyTime);

            sequence.OnComplete(() =>
            {
                RefreshHints();
                onComplete?.Invoke();
            });
        }

        /// <summary>Whether any of these special items is an explosive (e.g. a TNT) rather than only rockets.</summary>
        private static bool HasExplosive(IReadOnlyList<SpecialItem> specialItems)
        {
            for (int i = 0; i < specialItems.Count; i++)
            {
                if (specialItems[i].IsExplosive)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Items that were hit and survived react the moment the explosion reaches them.
        /// If their look changed (a vase cracks, a chalice box door opens), their break effects play.
        /// </summary>
        private void ScheduleHits(Sequence sequence, TurnResult result, ExplosionTimeline explosionTimeline)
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

                // Stars for matches and blasts; a rocket's hit stays plain, since its trail already sparkles.
                bool withStars = !explosionTimeline.IsFirstReachedByRocket(cell, item.Size);

                sequence.InsertCallback(explosionTimeline.GetReachTime(cell, item.Size), () =>
                {
                    if (view.OnHit(sprite))
                        _breakEffects.Play(particles, position, item.Size, cellSize.x, withStars);
                });
            }
        }

        /// <summary>
        /// Removed items vanish the moment the explosion reaches them, and their break effects take their place in the same instant.
        /// Their cells are marked as emptied at that moment, so the items above can follow right after.
        /// </summary>
        private void ScheduleRemovals(Sequence sequence, TurnResult result, ExplosionTimeline explosionTimeline, FallTimeline fallTimeline)
        {
            for (int i = 0; i < result.Removed.Count; i++)
            {
                Item item = result.Removed[i];
                float popTime = explosionTimeline.GetReachTime(item.Position, item.Size);
                fallTimeline.MarkEmptied(item.Position, item.Size, popTime);

                if (!_views.TryGetValue(item, out ItemView view))
                    continue;

                ParticleSet particles = spriteCatalog.GetBreakParticles(item);
                Vector3 position = GetLocalPosition(item.Position, item.Size);

                // Stars for matches and blasts; a rocket's hit stays plain, since its trail already sparkles.
                bool withStars = !explosionTimeline.IsFirstReachedByRocket(item.Position, item.Size);

                sequence.InsertCallback(popTime, () =>
                {
                    view.Remove();
                    _breakEffects.Play(particles, position, item.Size, cellSize.x, withStars);
                });

                _views.Remove(item);
            }
        }

        /// <summary>
        /// A goal can only be completed by its last obstacle breaking (a vase or stone breaks; a chalice box breaks when its
        /// last chalice is collected), so every obstacle of a goal completed this turn breaks this turn. Its completion is
        /// shown the moment the last of them breaks on screen.
        /// </summary>
        private static void ScheduleCompletedGoals(Sequence sequence, TurnResult result, ExplosionTimeline explosionTimeline,
            IReadOnlyList<Goal> completedGoals, Action<Goal> onGoalCompleted)
        {
            for (int g = 0; g < completedGoals.Count; g++)
            {
                Goal goal = completedGoals[g];
                float lastBreakTime = 0f;

                for (int i = 0; i < result.Removed.Count; i++)
                {
                    Item item = result.Removed[i];

                    if (item.GetType() == goal.ObstacleType)
                        lastBreakTime = Mathf.Max(lastBreakTime, explosionTimeline.GetReachTime(item.Position, item.Size));
                }

                sequence.InsertCallback(lastBreakTime, () => onGoalCompleted?.Invoke(goal));
            }
        }

        /// <summary>
        /// Every explosion, the moment it goes off, fires its rockets and flashes (and shakes) its blast squares.
        /// Nothing above a rocket's lane falls until that rocket has left the board.
        /// </summary>
        private void ScheduleExplosions(Sequence sequence, TurnResult result, ExplosionTimeline explosionTimeline, FallTimeline fallTimeline)
        {
            for (int i = 0; i < result.Explosions.Count; i++)
            {
                Explosion explosion = result.Explosions[i].Explosion;
                float startTime = explosionTimeline.GetStartTime(explosion);

                for (int j = 0; j < explosion.RocketLines.Count; j++)
                {
                    RocketLine line = explosion.RocketLines[j];
                    float leftBoardTime = LaunchRocket(sequence, line, startTime);
                    HoldRocketLane(fallTimeline, line, leftBoardTime + FallDelayAfterRocketLeaves);
                }

                for (int j = 0; j < explosion.BlastSquares.Count; j++)
                {
                    FlashBlastSquare(sequence, explosion.BlastSquares[j], startTime);
                    ScheduleShake(sequence, startTime, blastShake);
                }
            }
        }

        /// <summary>Shakes the camera at 'time' in the turn. Does nothing when no camera shake is set.</summary>
        private void ScheduleShake(Sequence sequence, float time, ShakeSettings shake)
        {
            if (cameraShake == null)
                return;

            sequence.InsertCallback(time, () => cameraShake.Shake(shake));
        }

        /// <summary>
        /// Holds back everything above a rocket's lane until 'time': for a horizontal rocket, the items above its row
        /// in every column; for a vertical rocket, its whole column. Falling items then never cross a flying rocket.
        /// </summary>
        private void HoldRocketLane(FallTimeline fallTimeline, RocketLine line, float time)
        {
            if (line.Direction == RocketDirection.Horizontal)
            {
                for (int x = 0; x < _board.Width; x++)
                    fallTimeline.HoldFrom(new Vector2Int(x, line.Start.y), time);

                return;
            }

            // A hold covers its cell and everything above it, so holding the bottom cell holds the whole column.
            fallTimeline.HoldFrom(new Vector2Int(line.Start.x, 0), time);
        }

        /// <summary>
        /// A big cube group slides into the tapped cell while the new special item grows there under them (the sliding cubes
        /// are drawn on top). It is complete the moment the cubes arrive, so it can fall together with everything else.
        /// Returns when it is ready.
        /// </summary>
        private float ScheduleMerge(Sequence sequence, TurnResult result, Vector3 tappedPosition, FallTimeline fallTimeline)
        {
            SlideInto(sequence, result.Merged, tappedPosition, fallTimeline);

            ItemView specialView = CreateView(result.CreatedSpecial, tappedPosition);
            float appearStartTime = Mathf.Max(0f, ItemView.MergeDuration - ItemView.AppearDuration);
            sequence.Insert(appearStartTime, specialView.PlayAppear());
            return appearStartTime + ItemView.AppearDuration;
        }

        /// <summary>
        /// Items fall into the gaps and new cubes drop in from above, each right after the gaps below it opened.
        /// An item that has to finish something first (crack from its own hit, or appear as a new special item)
        /// holds back itself and everything above it in its column, so falling items stay in order and never overlap.
        /// New cubes wait just out of sight above the frame and fall in the same time as their column, so they come into
        /// view already falling right behind it, close the small gap on the way down and land together with it.
        /// </summary>
        private void ScheduleFalls(Sequence sequence, TurnResult result, ExplosionTimeline explosionTimeline,
            FallTimeline fallTimeline, float specialReadyTime)
        {
            // First every hold, so each start time below sees all of them whatever order the falls are listed in.
            for (int i = 0; i < result.Falls.Count; i++)
            {
                ItemMove move = result.Falls[i];
                float readyTime = explosionTimeline.GetReachTime(move.From, move.Item.Size);

                if (move.Item == result.CreatedSpecial)
                    readyTime = Mathf.Max(readyTime, specialReadyTime);

                fallTimeline.HoldFrom(move.From, readyTime);
            }

            for (int i = 0; i < result.Falls.Count; i++)
            {
                ItemMove move = result.Falls[i];
                ItemView view = _views[move.Item];
                sequence.Insert(fallTimeline.GetStartTime(move.From), view.PlayFall(GetLocalPosition(move.To, move.Item.Size), move.Distance));
            }

            Vector3 spawnLift = new Vector3(0f, GetSpawnLift(), 0f);

            for (int i = 0; i < result.Spawns.Count; i++)
            {
                ItemMove move = result.Spawns[i];
                ItemView view = CreateView(move.Item, GetLocalPosition(move.From, move.Item.Size) + spawnLift);

                // Given its column's fall time (the model's distance, without the lift), it falls a little faster than
                // the cubes below it, so the small gap closes on the way down and they land together.
                sequence.Insert(fallTimeline.GetStartTime(move.From),
                    view.PlayFall(GetLocalPosition(move.To, move.Item.Size), move.Distance));
            }
        }

        /// <summary>
        /// How far above their spot in the refill stack new cubes wait (board units): just enough to clear the frame's
        /// padding plus the bit of art sticking out below a cell, so no part of a waiting cube shows inside the board mask,
        /// and no more, so they follow their column closely.
        /// </summary>
        private float GetSpawnLift()
        {
            return framePadding + cellSize.y * ArtOverhang;
        }

        /// <summary>
        /// Slides items into 'target' (merges and combos), after which their views are deleted.
        /// Their cells count as emptied once the slide is over.
        /// </summary>
        private void SlideInto<T>(Sequence sequence, IReadOnlyList<T> items, Vector3 target, FallTimeline fallTimeline) where T : Item
        {
            for (int i = 0; i < items.Count; i++)
            {
                fallTimeline.MarkEmptied(items[i].Position, items[i].Size, ItemView.MergeDuration);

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
        /// A rocket splits into two halves that fly apart from its start cell at one cell per RocketSecondsPerCell;
        /// the rocket effect carries them on until they have left the screen.
        /// Returns when both halves have left the board, which is when the items above its lane may fall.
        /// </summary>
        private float LaunchRocket(Sequence sequence, RocketLine line, float startTime)
        {
            bool horizontal = line.Direction == RocketDirection.Horizontal;
            int boardLength = horizontal ? _board.Width : _board.Height;
            int startIndex = horizontal ? line.Start.x : line.Start.y;
            Vector3 forward = horizontal ? Vector3.right : Vector3.up;

            Vector3 start = GetLocalPosition(line.Start, Vector2Int.one);
            LaunchRocketHalf(sequence, spriteCatalog.GetRocketHalf(line.Direction, true), start, forward, startTime);
            LaunchRocketHalf(sequence, spriteCatalog.GetRocketHalf(line.Direction, false), start, -forward, startTime);

            // A half has left the board once its centre is half a rocket length past the board's edge.
            float overshoot = RocketEffectPlayer.HalfSizeInCells * 0.5f;
            float cellsForward = boardLength - startIndex - HalfCell + overshoot;
            float cellsBackward = startIndex + HalfCell + overshoot;

            return startTime + Mathf.Max(cellsForward, cellsBackward) * RocketSecondsPerCell;
        }

        private void LaunchRocketHalf(Sequence sequence, Sprite sprite, Vector3 from, Vector3 direction, float startTime)
        {
            sequence.InsertCallback(startTime, () => _rocketEffects.Launch(sprite, from, direction, RocketSecondsPerCell, cellSize.x));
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