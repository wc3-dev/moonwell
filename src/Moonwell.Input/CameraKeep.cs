namespace Moonwell
{
    /// <summary>
    /// What <c>Camera.Keep</c> holds in a scope: the numbers this machine's camera had when it was called, which are this
    /// machine's own, so they are written and read only inside <c>Local.For</c>. When the scope ends they go back to the
    /// camera of the player, on that player's machine.
    /// </summary>
    internal sealed class CameraKeep : Scoped
    {
        private readonly Camera camera;

        [MachineLocal]
        private float targetX;
        [MachineLocal]
        private float targetY;
        [MachineLocal]
        private float distance;
        [MachineLocal]
        private float angleOfAttack;
        [MachineLocal]
        private float rotation;
        [MachineLocal]
        private float roll;
        [MachineLocal]
        private float fieldOfView;
        [MachineLocal]
        private float farZ;
        [MachineLocal]
        private float zOffset;

        internal CameraKeep(Camera camera)
        {
            this.camera = camera;
        }

        /// <summary>Reads the camera on the machine of its player, as it is now.</summary>
        internal void Take()
        {
            Local.For(camera.Player, () =>
            {
                targetX = camera.TargetX;
                targetY = camera.TargetY;
                distance = camera.Distance;
                angleOfAttack = camera.AngleOfAttack;
                rotation = camera.Rotation;
                roll = camera.Roll;
                fieldOfView = camera.FieldOfView;
                farZ = camera.FarZ;
                zOffset = camera.ZOffset;
            });
        }

        /// <summary>Puts the camera back as it was read, at once.</summary>
        internal override void Finish()
        {
            Local.For(camera.Player, () =>
            {
                camera.PanTo(targetX, targetY, 0f);
                camera.SetDistance(distance);
                camera.SetAngleOfAttack(angleOfAttack);
                camera.SetRotation(rotation);
                camera.SetRoll(roll);
                camera.SetFieldOfView(fieldOfView);
                camera.SetFarZ(farZ);
                camera.SetZOffset(zOffset);
            });
        }
    }
}
