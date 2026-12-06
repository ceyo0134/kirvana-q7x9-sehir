using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Telefon aramalari: hikaye karakterleri oyuncuyu arar. Oyun durmaz; sag ustte arama karti ve altyazi gorunur.
    /// Kart dokununca satir gecilir.
    /// </summary>
    public class Calls : MonoBehaviour
    {
        public static Calls I;
        class Call { public string who; public string[] lines; public Action done; }
        readonly Queue<Call> queue = new Queue<Call>();
        Call cur;
        public bool ringing, inCall;
        public string who = "", speaker = "", line = "";
        public float ringT, lineT, lineDur;
        int idx;
        float ringSnd;
        public static Rect card;   // Hud cizer ve buraya yazar; dokunma kontrolu icin

        void Awake() { I = this; }

        /// <summary>Arama siraya koy. Satirlar "Konusan: metin" bicimindedir.</summary>
        public static void Make(string who, Action done, params string[] lines)
        {
            if (I == null) { if (done != null) done(); return; }
            I.queue.Enqueue(new Call { who = who, lines = lines, done = done });
        }

        public bool Busy { get { return cur != null || queue.Count > 0; } }

        public void Tap()
        {
            if (cur == null) return;
            if (ringing) { Answer(); return; }
            if (inCall) Next();
        }

        void Answer()
        {
            ringing = false;
            inCall = true;
            idx = -1;
            Sfx.UI(Sfx.pickup, 0.4f);
            Next();
        }

        void Next()
        {
            idx++;
            if (cur == null || idx >= cur.lines.Length)
            {
                Call c = cur;
                cur = null;
                inCall = ringing = false;
                speaker = line = who = "";
                if (c != null && c.done != null) c.done();
                return;
            }
            string l = cur.lines[idx];
            int k = l.IndexOf(':');
            speaker = k > 0 ? l.Substring(0, k) : cur.who;
            line = k > 0 ? l.Substring(k + 1).Trim() : l;
            lineT = 0f;
            lineDur = 2.6f + line.Length * 0.06f;
        }

        void Update()
        {
            Game g = Game.I;
            if (g == null || !g.Loaded) return;
            bool free = g.state == GameState.Playing || g.state == GameState.Taxi;
            float dt = Time.unscaledDeltaTime;
            if (cur == null)
            {
                if (queue.Count > 0 && g.state == GameState.Playing)
                {
                    cur = queue.Dequeue();
                    who = cur.who;
                    ringing = true;
                    ringT = 0f;
                    ringSnd = 0f;
                }
                return;
            }
            if (!free) return;   // menu/sinematik sirasinda arama bekler
            if (ringing)
            {
                ringT += dt;
                ringSnd -= dt;
                if (ringSnd <= 0f) { ringSnd = 1.3f; Sfx.UI(Sfx.ring, 0.55f); }
                if (ringT > 2.4f) Answer();   // kendiliginden acilir
                return;
            }
            if (inCall)
            {
                lineT += dt;
                if (lineT >= lineDur) Next();
            }
        }
    }
}
