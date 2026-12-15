namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>How far a patch of vision reaches around a place; the probe's 128 let a unit there be targeted (11-03).</summary>
        private const float PatchReach = 128.0f;

        /// <summary>IsUnitVisible.</summary>
        public bool Sees(player player, unit unit)
        {
            return Natives.IsUnitVisible(unit, player);
        }

        /// <summary>IsVisibleToPlayer.</summary>
        public bool SeesPlace(player player, float x, float y)
        {
            return Natives.IsVisibleToPlayer(x, y, player);
        }

        /// <summary>A visible fog modifier of radius 128, started: CreateFogModifierRadius and FogModifierStart.</summary>
        public fogmodifier SeeAround(player player, float x, float y)
        {
            var patch = Natives.CreateFogModifierRadius(player, Natives.FOG_OF_WAR_VISIBLE, x, y, PatchReach, true, false);
            Natives.FogModifierStart(patch);
            return patch;
        }

        /// <summary>FogModifierStop and DestroyFogModifier.</summary>
        public void StopSeeing(fogmodifier patch)
        {
            Natives.FogModifierStop(patch);
            Natives.DestroyFogModifier(patch);
        }

        /// <summary>CreateFogModifierRadius, shared vision on as the game's own triggers make it, and FogModifierStart.</summary>
        public fogmodifier MakeVision(player player, int state, float x, float y, float radius, bool overUnits)
        {
            var vision = Natives.CreateFogModifierRadius(player, FogStateOf(state), x, y, radius, true, overUnits);
            Natives.FogModifierStart(vision);
            return vision;
        }

        /// <summary>CreateFogModifierRect over a rect made for it and removed after, and FogModifierStart.</summary>
        public fogmodifier MakeVisionRect(player player, int state, float left, float bottom, float right, float top, bool overUnits)
        {
            var where = Natives.Rect(left, bottom, right, top);
            var vision = Natives.CreateFogModifierRect(player, FogStateOf(state), where, true, overUnits);
            Natives.RemoveRect(where);
            Natives.FogModifierStart(vision);
            return vision;
        }

        /// <summary>FogModifierStop and DestroyFogModifier.</summary>
        public void EndVision(fogmodifier vision)
        {
            StopSeeing(vision);
        }

        /// <summary>IsFogEnabled.</summary>
        public bool IsFogOn()
        {
            return Natives.IsFogEnabled();
        }

        /// <summary>FogEnable.</summary>
        public void SetFogOn(bool on)
        {
            Natives.FogEnable(on);
        }

        /// <summary>IsFogMaskEnabled.</summary>
        public bool IsBlackMaskOn()
        {
            return Natives.IsFogMaskEnabled();
        }

        /// <summary>FogMaskEnable.</summary>
        public void SetBlackMaskOn(bool on)
        {
            Natives.FogMaskEnable(on);
        }

        /// <summary>PingMinimapEx.</summary>
        public void Ping(float x, float y, float seconds, int red, int green, int blue, bool flashy)
        {
            Natives.PingMinimapEx(x, y, seconds, red, green, blue, flashy);
        }

        /// <summary>PanCameraTo, where the player is the local one.</summary>
        public void PanCamera(player p, float x, float y)
        {
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.PanCameraTo(x, y);
            }
        }

        /// <summary>PanCameraToTimed, where the player is the local one.</summary>
        public void PanCameraTimed(player p, float x, float y, float seconds)
        {
            if (Natives.GetLocalPlayer() == p)
            {
                Natives.PanCameraToTimed(x, y, seconds);
            }
        }

        /// <summary>CreateMinimapIcon, shown wherever the player has not seen the ground too (FOG_OF_WAR_MASKED), as the campaign's are.</summary>
        public minimapicon MakeIcon(string path, float x, float y, int red, int green, int blue)
        {
            return Natives.CreateMinimapIcon(x, y, red, green, blue, path, Natives.FOG_OF_WAR_MASKED);
        }

        /// <summary>CreateMinimapIconOnUnit, as MakeIcon.</summary>
        public minimapicon MakeIconOn(string path, unit unit, int red, int green, int blue)
        {
            return Natives.CreateMinimapIconOnUnit(unit, red, green, blue, path, Natives.FOG_OF_WAR_MASKED);
        }

        /// <summary>SetMinimapIconVisible.</summary>
        public void ShowIcon(minimapicon icon, bool shown)
        {
            Natives.SetMinimapIconVisible(icon, shown);
        }

        /// <summary>DestroyMinimapIcon.</summary>
        public void EndIcon(minimapicon icon)
        {
            Natives.DestroyMinimapIcon(icon);
        }

        /// <summary>The game's fog state of MakeVision's number: 0 visible, 1 fogged, 2 masked.</summary>
        private static fogstate FogStateOf(int state)
        {
            return state == 0 ? Natives.FOG_OF_WAR_VISIBLE : state == 1 ? Natives.FOG_OF_WAR_FOGGED : Natives.FOG_OF_WAR_MASKED;
        }

        /// <summary>IsUnitVisible for the local player.</summary>
        public bool LocalSees(unit unit) => Natives.IsUnitVisible(unit, Natives.GetLocalPlayer());
    }
}
