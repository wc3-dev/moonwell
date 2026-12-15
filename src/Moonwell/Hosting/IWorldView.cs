namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Whether a player sees a unit, so that a unit of the player's may target it.</summary>
        bool Sees(player player, unit unit);

        /// <summary>Whether a player sees a place on the ground: neither fog nor black mask covers it for the player (IsVisibleToPlayer).</summary>
        bool SeesPlace(player player, float x, float y);

        /// <summary>Starts a patch of vision for a player over a place, as small as lets a unit there be targeted (128 was seen, 11-03).</summary>
        fogmodifier SeeAround(player player, float x, float y);

        /// <summary>Stops and ends a patch of vision.</summary>
        void StopSeeing(fogmodifier patch);

        /// <summary>Starts a fog modifier of a player over a circle: state 0 visible, 1 fogged, 2 masked; shared with the allies who share the player's vision.</summary>
        fogmodifier MakeVision(player player, int state, float x, float y, float radius, bool overUnits);

        /// <summary>Starts a fog modifier of a player over a rect, as MakeVision.</summary>
        fogmodifier MakeVisionRect(player player, int state, float left, float bottom, float right, float top, bool overUnits);

        /// <summary>Stops and ends a fog modifier.</summary>
        void EndVision(fogmodifier vision);

        /// <summary>Whether the fog of war is on.</summary>
        bool IsFogOn();

        /// <summary>Turns the fog of war on or off, for every player.</summary>
        void SetFogOn(bool on);

        /// <summary>Whether the black mask is on.</summary>
        bool IsBlackMaskOn();

        /// <summary>Turns the black mask on or off, for every player.</summary>
        void SetBlackMaskOn(bool on);

        /// <summary>Pings the minimap on this machine: a colour of 0-255 parts, flashy or not.</summary>
        void Ping(float x, float y, float seconds, int red, int green, int blue, bool flashy);

        /// <summary>Pans a player's camera to a place at the game's own glide (PanCameraTo), on that player's machine only.</summary>
        void PanCamera(player p, float x, float y);

        /// <summary>Pans a player's camera to a place over some seconds (PanCameraToTimed), on that player's machine only; 0 is at once.</summary>
        void PanCameraTimed(player p, float x, float y, float seconds);

        /// <summary>Makes a minimap icon of a model at a place, coloured, shown over the black mask.</summary>
        minimapicon MakeIcon(string path, float x, float y, int red, int green, int blue);

        /// <summary>Makes a minimap icon of a model on a unit, which it follows, as MakeIcon.</summary>
        minimapicon MakeIconOn(string path, unit unit, int red, int green, int blue);

        /// <summary>Shows or hides a minimap icon, on this machine.</summary>
        void ShowIcon(minimapicon icon, bool shown);

        /// <summary>Removes a minimap icon.</summary>
        void EndIcon(minimapicon icon);

        /// <summary>Whether the player at this machine sees a unit.</summary>
        bool LocalSees(unit unit);
    }
}
