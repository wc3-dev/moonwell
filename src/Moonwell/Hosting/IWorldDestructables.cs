namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>The type id of a destructable; 0 once the game has removed it.</summary>
        int DestructableTypeId(destructable destructable);

        /// <summary>The x of a destructable.</summary>
        float DestructableX(destructable destructable);

        /// <summary>The y of a destructable.</summary>
        float DestructableY(destructable destructable);

        /// <summary>Creates a destructable of a type at a place, with a facing, a scale and a variation; null for a type the game makes none of.</summary>
        destructable SpawnDestructable(int typeId, float x, float y, float facing, float scale, int variation);

        /// <summary>Creates a destructable as SpawnDestructable does, standing at a height (CreateDestructableZ).</summary>
        destructable SpawnDestructableAt(int typeId, float x, float y, float z, float facing, float scale, int variation);

        /// <summary>Kills a destructable through the game (KillDestructable); the game delivers its death before the call returns, and nothing for one already dead.</summary>
        void SlayDestructable(destructable destructable);

        /// <summary>The life of a destructable; 0 when it is dead or the game has removed it.</summary>
        float DestructableLifeOf(destructable destructable);

        /// <summary>Sets the life of a destructable (SetDestructableLife), clamped to its most life; 0.4 or less kills it, the death delivered before the call returns.</summary>
        void PutDestructableLife(destructable destructable, float life);

        /// <summary>The most life of a destructable; 0 once the game has removed it.</summary>
        float DestructableMaxLifeOf(destructable destructable);

        /// <summary>Sets the most life of a destructable (SetDestructableMaxLife), which the game keeps as a whole number.</summary>
        void PutDestructableMaxLife(destructable destructable, float most);

        /// <summary>Brings a dead destructable back to life (DestructableRestoreLife), with or without its birth animation; nothing for a living one.</summary>
        void RestoreDestructable(destructable destructable, float life, bool birth);

        /// <summary>Removes a destructable from the world.</summary>
        void DeleteDestructable(destructable destructable);

        /// <summary>Shows or hides a destructable (ShowDestructable).</summary>
        void DisplayDestructable(destructable destructable, bool shown);

        /// <summary>Plays an animation of a destructable by name (SetDestructableAnimation), or queues it (QueueDestructableAnimation).</summary>
        void AnimateDestructable(destructable destructable, string name, bool queued);

        /// <summary>Sets the speed of a destructable's animations (SetDestructableAnimationSpeed).</summary>
        void PaceDestructableAnimations(destructable destructable, float speed);

        /// <summary>Tints a destructable (SetDestructableVertexColor).</summary>
        void TintDestructable(destructable destructable, int red, int green, int blue, int alpha);

        /// <summary>Whether a destructable is invulnerable.</summary>
        bool DestructableInvulnerableOf(destructable destructable);

        /// <summary>Makes a destructable invulnerable or not.</summary>
        void PutDestructableInvulnerable(destructable destructable, bool invulnerable);

        /// <summary>The name of a destructable's type, in this machine's language.</summary>
        string DestructableNameOf(destructable destructable);

        /// <summary>The height up to which a destructable hides what is behind it from sight.</summary>
        float DestructableOccluderHeightOf(destructable destructable);

        /// <summary>Sets the height up to which a destructable hides what is behind it from sight.</summary>
        void PutDestructableOccluderHeight(destructable destructable, float height);

        /// <summary>Plays an animation on the doodads of a type within a radius of a place, or on the nearest one only (SetDoodadAnimation).</summary>
        void AnimateDoodads(int typeId, float x, float y, float radius, bool nearestOnly, string name);

        /// <summary>Plays an animation on the doodads of a type inside a rect (SetDoodadAnimationRect).</summary>
        void AnimateDoodadsIn(int typeId, float left, float bottom, float right, float top, string name);
    }
}
