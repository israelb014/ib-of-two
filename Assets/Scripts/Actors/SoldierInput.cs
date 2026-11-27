using UnityEngine;

namespace IBOfTwo
{
    public enum Team { Players, Enemies }
    public enum SoldierState { Normal, Cover, Roll, Downed, Dragged, Dragging, Reviving, Feign, Scripted, Dead }

    /// What a brain (human or AI) wants a soldier to do this frame.
    public struct SoldierInput
    {
        public Vector3 move;          // world space, magnitude 0..1
        public Vector3 aimPoint;      // world point to aim at
        public bool aim, fire, firePressed, sprint, crouch;
        public bool roll, cover, interact, reload, grenade, melee, switchWeapon, special, feign, overkill;
        public bool faceAim;          // strafe even when not aiming (AI combat)
        public float leanSide;        // AI: preferred lean side in high cover
        public CoverPoint takeCover;  // AI: enter this cover point when close enough
    }

    public abstract class Brain : MonoBehaviour
    {
        [System.NonSerialized] public Soldier soldier;
        public abstract void Think(ref SoldierInput input);
        public virtual bool IsHuman => false;
    }
}
