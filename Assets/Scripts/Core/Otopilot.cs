using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Otomatik pilot (BETA): GPS rotasini izleyerek arabayi kendisi surer. Online'da da calisir;
    /// yarista, etkinlikte, bolumlerde ve meslek islerinde kapali. Gaza/frene/direksiyona dokununca birakir.
    /// </summary>
    public class Otopilot : MonoBehaviour
    {
        public static Otopilot I;
        public bool on;
        public static Rect btnRect = new Rect(-1, -1, 0, 0);

        void Awake() { I = this; }

        static bool Allowed(Game g)
        {
            if (g == null || !g.inCar || g.car == null || g.state != GameState.Playing) return false;
            if (Race.I != null && Race.I.Active) return false;
            if (Bolumler.I != null && Bolumler.I.active) return false;
            if (Isler.I != null && Isler.I.job != Isler.Job.None) return false;
            if (Online.InRoom && Online.I != null && Online.I.PartyActive) return false;
            if (Gps.route.Count < 2) return false;
            return true;
        }

        void LateUpdate()
        {
            Game g = Game.I;
            if (!on) return;
            if (!Allowed(g)) { on = false; return; }
            if (Hud.gas || Hud.brake || Mathf.Abs(Hud.steer) > 0.1f || Hud.handbrake) { on = false; g.Message(Loc.T("Otomatik pilot kapandı."), 1.5f); return; }
            Vehicle v = g.car;
            Vector3 p = v.transform.position;
            // rotada ~14 m ilerideki nokta
            int best = 0; float bd = 1e9f;
            for (int i = 0; i < Gps.route.Count; i++) { float d = (Gps.route[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            Vector3 tgt = Gps.route[Gps.route.Count - 1];
            float acc = 0f;
            for (int i = best; i < Gps.route.Count - 1; i++)
            {
                acc += Util.FlatDist(Gps.route[i], Gps.route[i + 1]);
                if (acc > 14f + v.Speed * 0.6f) { tgt = Gps.route[i + 1]; break; }
            }
            Vector3 to = Util.Flat(tgt - p);
            float ang = Vector3.SignedAngle(Util.Flat(v.transform.forward), to, Vector3.up);
            v.steer = Mathf.Clamp(ang / 25f, -1f, 1f);
            float want = Mathf.Lerp(16f, 6f, Mathf.Clamp01(Mathf.Abs(ang) / 60f));
            // onu dolu: yavasla
            RaycastHit h;
            if (Physics.Raycast(p + Vector3.up * 0.8f + v.transform.forward * (v.length * 0.5f), v.transform.forward, out h, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && h.collider.attachedRigidbody != v.rb)
                want = Mathf.Min(want, h.distance < 6f ? 0f : 4f);
            float fwd = v.ForwardSpeed;
            if (Util.FlatDist(p, Gps.route[Gps.route.Count - 1]) < 12f) { want = 0f; if (v.Speed < 1f) { on = false; g.Message(Loc.T("Hedefe vardın!"), 2f); } }
            if (fwd < want - 1f) { v.throttle = 0.75f; v.brake = 0f; }
            else if (fwd > want + 2f) { v.throttle = 0f; v.brake = 0.5f; }
            else { v.throttle = 0.15f; v.brake = 0f; }
            v.handbrake = 0f; v.nitroIn = false;
        }

        GUIStyle bs;

        void OnGUI()
        {
            btnRect = new Rect(-1, -1, 0, 0);
            Game g = Game.I;
            if (!Allowed(g) || Hud.hideAll) return;
            float S = Screen.height / 720f;
            if (bs == null || bs.fontSize != (int)(15 * S)) bs = new GUIStyle(GUI.skin.button) { fontSize = (int)(15 * S), fontStyle = FontStyle.Bold };
            btnRect = new Rect(18 * S, 352 * S, 230 * S, 40 * S);
            GUI.color = on ? new Color(0.5f, 1f, 0.6f) : Color.white;
            if (GUI.Button(btnRect, on ? Loc.T("OTOPİLOT: AÇIK") : Loc.T("OTOPİLOT (BETA)"), bs)) on = !on;
            GUI.color = Color.white;
        }
    }
}
