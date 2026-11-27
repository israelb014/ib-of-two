using System;
using System.Collections.Generic;
using UnityEngine;

namespace IBOfTwo
{
    /// Anything the player (or bots) can use with the interact button.
    public class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();
        public string prompt = "השתמש";
        public float radius = 1.6f;
        public bool playerOnly;
        public Func<Soldier, bool> canUse;
        public Action<Soldier> onUse;
        public bool holdToUse;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public bool CanUse(Soldier s)
        {
            if (!isActiveAndEnabled) return false;
            if (playerOnly && !s.IsHumanControlled) return false;
            return canUse == null || canUse(s);
        }

        public static Interactable Nearest(Soldier s, float extra = 0f)
        {
            Interactable best = null; float bd = float.MaxValue;
            foreach (var i in All)
            {
                float d = Vector3.Distance(Flat(i.transform.position), Flat(s.transform.position));
                if (d > i.radius + extra || Mathf.Abs(i.transform.position.y - s.transform.position.y) > 2.2f) continue;
                if (!i.CanUse(s)) continue;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
    }
}
