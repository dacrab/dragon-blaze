namespace Core.Services
{
    /// <summary>Camera feedback consumed by gameplay/environment code without depending on the camera implementation.</summary>
    public interface ICameraJuice
    {
        /// <summary>Short cinematic impulse; the stronger the force, the bigger the shake.</summary>
        void Shake(float force);

        /// <summary>Momentary zoom punch that eases back to the resting camera size.</summary>
        void ZoomPunch(float strength = 0.85f, float duration = 0.35f);
    }
}
