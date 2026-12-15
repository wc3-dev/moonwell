using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The fake world's destructables, as IWorldDestructables declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>The life of each destructable whose life has changed; one not here has DestructableLifeAtStart.</summary>
        private readonly Dictionary<destructable, float> destructableLives = new Dictionary<destructable, float>();

        /// <summary>The most life of each destructable whose most has changed; one not here has DestructableLifeAtStart.</summary>
        private readonly Dictionary<destructable, float> destructableMaxLives = new Dictionary<destructable, float>();

        /// <summary>The type id of a destructable; 0 once it is removed or vanished. Counts the read.</summary>
        public int DestructableTypeId(destructable destructable)
        {
            DestructableTypeReads++;
            if (destructableTypes.TryGetValue(destructable, out var typeId))
            {
                return typeId;
            }

            return 0;
        }

        /// <summary>The x of a destructable; 100 unless placed, and 0 once it is removed or vanished.</summary>
        public float DestructableX(destructable destructable)
        {
            if (DestructableTypeId(destructable) == 0)
            {
                return 0.0f;
            }

            return destructablePlaces.TryGetValue(destructable, out var place) ? place[0] : 100f;
        }

        /// <summary>The y of a destructable; -50 unless placed, and 0 once it is removed or vanished.</summary>
        public float DestructableY(destructable destructable)
        {
            if (DestructableTypeId(destructable) == 0)
            {
                return 0.0f;
            }

            return destructablePlaces.TryGetValue(destructable, out var place) ? place[1] : -50f;
        }

        /// <summary>Makes a destructable where the game would put a tree, on the 64 grid (1000 is 960, seen 10-26), and records what was asked; null for a type in Unmakeable, as CreateDestructable gives for a unit's id (seen 11-02).</summary>
        public destructable SpawnDestructable(int typeId, float x, float y, float facing, float scale, int variation)
        {
            DestructableSpawns.Add(new DestructableSpawn { TypeId = typeId, X = x, Y = y, Facing = facing, Scale = scale, Variation = variation });
            if (Unmakeable.Contains(typeId))
            {
                return null!;
            }

            var created = NewDestructable(typeId);
            spawnedDestructables.Add(created);
            PlaceDestructable(created, 64f * (int)(x / 64f), 64f * (int)(y / 64f));
            return created;
        }

        /// <summary>Makes a destructable as SpawnDestructable does, recording the height asked.</summary>
        public destructable SpawnDestructableAt(int typeId, float x, float y, float z, float facing, float scale, int variation)
        {
            var made = SpawnDestructable(typeId, x, y, facing, scale, variation);
            DestructableSpawns[DestructableSpawns.Count - 1].Z = z;
            DestructableSpawns[DestructableSpawns.Count - 1].Made = made;
            return made;
        }

        /// <summary>Kills a destructable as KillDestructable does: life 0 and its death inside the call when watched; nothing for one already dead (seen 11-02).</summary>
        public void SlayDestructable(destructable destructable)
        {
            Refuse();
            if (DestructableTypeId(destructable) != 0 && DestructableLifeOf(destructable) > 0f)
            {
                Fell(destructable);
            }
        }

        /// <summary>The life of a destructable; 0 once it is removed or vanished.</summary>
        public float DestructableLifeOf(destructable destructable)
        {
            Refuse();
            if (DestructableTypeId(destructable) == 0)
            {
                return 0f;
            }

            return destructableLives.TryGetValue(destructable, out var life) ? life : DestructableLifeAtStart;
        }

        /// <summary>Sets a destructable's life as SetDestructableLife does: clamped to its most, and below 0.405 (0.4 and less, seen 11-02) it dies, its death inside the call when watched. On a dead one the life is set, as the game sets it.</summary>
        public void PutDestructableLife(destructable destructable, float life)
        {
            Refuse();
            if (DestructableTypeId(destructable) == 0)
            {
                return;
            }

            if (life < 0.405f)
            {
                if (DestructableLifeOf(destructable) > 0f)
                {
                    Fell(destructable);
                }

                return;
            }

            var most = DestructableMaxLifeOf(destructable);
            destructableLives[destructable] = life < most ? life : most;
        }

        /// <summary>The most life of a destructable; 0 once it is removed or vanished.</summary>
        public float DestructableMaxLifeOf(destructable destructable)
        {
            Refuse();
            if (DestructableTypeId(destructable) == 0)
            {
                return 0f;
            }

            return destructableMaxLives.TryGetValue(destructable, out var most) ? most : DestructableLifeAtStart;
        }

        /// <summary>Sets a destructable's most life as SetDestructableMaxLife does, kept as a whole number (80.7 is 81): a full one stays full and one above the new most falls to it (seen 11-02); one below it keeps its life, which the game was not seen to do.</summary>
        public void PutDestructableMaxLife(destructable destructable, float most)
        {
            Refuse();
            if (DestructableTypeId(destructable) == 0)
            {
                return;
            }

            var whole = (float)(int)(most + 0.5f);
            var life = DestructableLifeOf(destructable);
            var full = life >= DestructableMaxLifeOf(destructable);
            destructableMaxLives[destructable] = whole;
            if (full || life > whole)
            {
                destructableLives[destructable] = whole;
            }
        }

        /// <summary>Records the restore, and brings a dead destructable back as DestructableRestoreLife does: 0 or the most and above give the most, below 0.5 gives 0.5; nothing for a living one (seen 11-02).</summary>
        public void RestoreDestructable(destructable destructable, float life, bool birth)
        {
            Refuse();
            RestoredLives.Add(life);
            RestoredBirths.Add(birth);
            if (DestructableTypeId(destructable) == 0 || DestructableLifeOf(destructable) > 0f)
            {
                return;
            }

            var most = DestructableMaxLifeOf(destructable);
            destructableLives[destructable] = life == 0f || life >= most ? most : (life < 0.5f ? 0.5f : life);
        }

        /// <summary>The death itself: life 0, and the death event inside the call for a watched destructable.</summary>
        private void Fell(destructable destructable)
        {
            destructableLives[destructable] = 0f;
            if (Watched.Contains(destructable))
            {
                Inbound.DestructableDied(destructable);
            }
        }

        /// <summary>Records a destructable removed by the runtime, and reads its type id as 0. As the game does, it fires the death event of a watched destructable inside the call, for one that was alive and for one already dead (seen 10-23).</summary>
        public void DeleteDestructable(destructable destructable)
        {
            RemovedDestructables.Add(destructable);
            if (Watched.Contains(destructable))
            {
                Inbound.DestructableDied(destructable);
            }

            destructableTypes[destructable] = 0;
        }

        private readonly HashSet<destructable> invulnerableDestructables = new HashSet<destructable>();

        private readonly Dictionary<destructable, float> occluderHeights = new Dictionary<destructable, float>();

        /// <summary>Records a show or a hide.</summary>
        public void DisplayDestructable(destructable destructable, bool shown) => DestructableCalls.Add("show " + shown);

        /// <summary>Records an animation played or queued.</summary>
        public void AnimateDestructable(destructable destructable, string name, bool queued) => DestructableCalls.Add((queued ? "queue " : "animate ") + name);

        /// <summary>Records an animation speed.</summary>
        public void PaceDestructableAnimations(destructable destructable, float speed) => DestructableCalls.Add("speed " + speed);

        /// <summary>Records a tint.</summary>
        public void TintDestructable(destructable destructable, int red, int green, int blue, int alpha) => DestructableCalls.Add("tint " + red + " " + green + " " + blue + " " + alpha);

        /// <summary>Whether a destructable was made invulnerable.</summary>
        public bool DestructableInvulnerableOf(destructable destructable) => invulnerableDestructables.Contains(destructable);

        /// <summary>Records and keeps whether a destructable is invulnerable.</summary>
        public void PutDestructableInvulnerable(destructable destructable, bool invulnerable)
        {
            DestructableCalls.Add("invulnerable " + invulnerable);
            if (invulnerable)
            {
                invulnerableDestructables.Add(destructable);
            }
            else
            {
                invulnerableDestructables.Remove(destructable);
            }
        }

        /// <summary>DestructableName.</summary>
        public string DestructableNameOf(destructable destructable) => DestructableName;

        /// <summary>The occluder height set, 0 until set.</summary>
        public float DestructableOccluderHeightOf(destructable destructable) => occluderHeights.TryGetValue(destructable, out var height) ? height : 0f;

        /// <summary>Records and keeps an occluder height.</summary>
        public void PutDestructableOccluderHeight(destructable destructable, float height)
        {
            DestructableCalls.Add("occluder " + height);
            occluderHeights[destructable] = height;
        }

        /// <summary>Records a doodad animation near a place.</summary>
        public void AnimateDoodads(int typeId, float x, float y, float radius, bool nearestOnly, string name) => DoodadAnimations.Add("near " + typeId + " " + x + " " + y + " " + radius + " " + nearestOnly + " " + name);

        /// <summary>Records a doodad animation inside a rect.</summary>
        public void AnimateDoodadsIn(int typeId, float left, float bottom, float right, float top, string name) => DoodadAnimations.Add("in " + typeId + " " + left + " " + bottom + " " + right + " " + top + " " + name);
    }
}
