using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Cenox ekonomisi: banka (ATM'den yatir/cek, gunluk faiz), gunluk giris odulu (7 gunluk seri),
    /// araba sigortasi (patlayan kendi araban bedava yenilenir), olunce/yakalaninca cepteki paranin bir kismi gider.
    /// </summary>
    public class Economy : MonoBehaviour
    {
        public static Economy I;

        public const float PocketLoss = 0.25f;         // olunce / yakalaninca cepteki paranin %25'i gider
        public const int InsurancePrice = 5000, InsuranceDays = 7;
        public static readonly int[] DailyRewards = { 1000, 1500, 2000, 3000, 4000, 5000, 10000 };

        public int Bank { get { return PlayerPrefs.GetInt("banka", 0); } }
        public int DailyStreak { get { return PlayerPrefs.GetInt("gunluk_seri", 0); } }
        public bool dailyPending;
        int dailyAmount;
        float atmCheckT;
        public int nearAtm = -1;
        public bool atmOpen;              // telefon bankasi ATM basinda acildi (yatir/cek serbest)
        readonly List<Vector3> atms = new List<Vector3>();
        bool built;
        Texture2D white;
        GUIStyle sBtn, sLab, sBig;

        void Awake()
        {
            I = this;
            white = new Texture2D(2, 2);
            white.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            white.Apply();
        }

        static int Today() { return (int)(DateTime.Now.Date - new DateTime(2024, 1, 1)).TotalDays; }

        // ---------------------------------------------------------------- banka
        public string Deposit(int amount)
        {
            Game g = Game.I;
            if (amount <= 0) return "Tutar gir.";
            if (g.money < amount) return "Cebinde o kadar Cenox yok.";
            g.AddMoney(-amount);
            SetBank(Bank + amount);
            Sfx.UI(Sfx.cash, 0.7f);
            return null;
        }

        public string Withdraw(int amount)
        {
            Game g = Game.I;
            if (amount <= 0) return "Tutar gir.";
            if (Bank < amount) return "Bankada o kadar Cenox yok.";
            SetBank(Bank - amount);
            g.AddMoney(amount);
            Sfx.UI(Sfx.cash, 0.7f);
            return null;
        }

        /// <summary>Bankadan dogrudan odeme (ZıpHat paketleri, sigorta). Yetmezse false.</summary>
        public bool PayFromBank(int amount)
        {
            if (amount <= 0 || Bank < amount) return false;
            SetBank(Bank - amount);
            return true;
        }

        static void SetBank(int v)
        {
            PlayerPrefs.SetInt("banka", Mathf.Max(0, v));
            PlayerPrefs.SetInt("kayit_ts", (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() & 0x7fffffff));
            PlayerPrefs.Save();
        }

        /// <summary>Gunluk faiz: gunde %1, en fazla 5.000 Cenox. Gecen her gun icin bir kez (en fazla 7 gun birikir).</summary>
        void Interest()
        {
            int today = Today(), last = PlayerPrefs.GetInt("banka_faiz_gun", today);
            int days = Mathf.Clamp(today - last, 0, 7);
            if (days > 0 && Bank > 0)
            {
                int gain = 0;
                int b = Bank;
                for (int i = 0; i < days; i++) { int f = Mathf.Min(5000, b / 100); gain += f; b += f; }
                if (gain > 0)
                {
                    SetBank(Bank + gain);
                    if (Game.I != null) Game.I.Message("Banka faizi: +" + Util.Money(gain), 3f);
                }
            }
            PlayerPrefs.SetInt("banka_faiz_gun", today);
        }

        // ---------------------------------------------------------------- gunluk odul
        void CheckDaily()
        {
            int today = Today(), last = PlayerPrefs.GetInt("gunluk_son", -10);
            if (last == today) { dailyPending = false; return; }
            int streak = last == today - 1 ? DailyStreak % 7 + 1 : 1;
            dailyAmount = DailyRewards[streak - 1];
            dailyPending = true;
        }

        public void ClaimDaily()
        {
            if (!dailyPending) return;
            int today = Today(), last = PlayerPrefs.GetInt("gunluk_son", -10);
            if (last == today) { dailyPending = false; return; }   // baska cihazda bugun alinmis (bulut)
            int streak = last == today - 1 ? DailyStreak % 7 + 1 : 1;
            PlayerPrefs.SetInt("gunluk_son", today);
            PlayerPrefs.SetInt("gunluk_seri", streak);
            PlayerPrefs.Save();
            dailyPending = false;
            Game.I.AddMoney(DailyRewards[streak - 1]);
            Sfx.UI(Sfx.cash, 1f);
            Game.I.Big("GÜNLÜK ÖDÜL +" + Util.Money(DailyRewards[streak - 1]), new Color(1f, 0.85f, 0.25f), 2.5f);
        }

        // ---------------------------------------------------------------- sigorta
        public bool Insured { get { return PlayerPrefs.GetInt("sigorta_bitis", 0) > Today(); } }
        public int InsuranceDaysLeft { get { return Mathf.Max(0, PlayerPrefs.GetInt("sigorta_bitis", 0) - Today()); } }

        public string BuyInsurance()
        {
            Game g = Game.I;
            if (g.money >= InsurancePrice) g.AddMoney(-InsurancePrice);
            else if (!PayFromBank(InsurancePrice)) return "Yetersiz Cenox! (" + Util.Money(InsurancePrice) + ")";
            int start = Mathf.Max(Today(), PlayerPrefs.GetInt("sigorta_bitis", 0));
            PlayerPrefs.SetInt("sigorta_bitis", start + InsuranceDays);
            PlayerPrefs.Save();
            Sfx.UI(Sfx.cash, 0.8f);
            return null;
        }

        /// <summary>Kendi araban patladi: sigorta yoksa bir sonraki cagirmada yeniden yapim ucreti alinir.</summary>
        public static void OnOwnedCarDestroyed(Vehicle v)
        {
            if (v == null || v.def == null || !Shops.Owned(v.def.model)) return;
            PlayerPrefs.SetInt("hurda_" + v.def.model, 1);
            PlayerPrefs.Save();
            if (Game.I != null)
                Game.I.Message(I != null && I.Insured ? "Araban patladı. Sigortan var: çekiciyle ücretsiz yenisi gelir." : "Araban patladı! Sigortan yok: yeniden yaptırmak " + Util.Money(RebuildPrice(v.def)) + ".", 4f);
        }

        public static int RebuildPrice(CarDef d) { return Mathf.Max(3000, d.price / 5); }

        /// <summary>Cekici cagirirken: hurda araba icin ucret (sigorta varsa 0). Odeyemezse hata mesaji.</summary>
        public static string PayRebuild(CarDef d, out bool wasScrap)
        {
            wasScrap = PlayerPrefs.GetInt("hurda_" + d.model, 0) == 1;
            if (!wasScrap) return null;
            if (I != null && I.Insured) { PlayerPrefs.SetInt("hurda_" + d.model, 0); return null; }
            int price = RebuildPrice(d);
            Game g = Game.I;
            if (g.money >= price) g.AddMoney(-price);
            else if (I == null || !I.PayFromBank(price)) return "Araban hurda! Yeniden yapım " + Util.Money(price) + ", Cenox'un yetmiyor.";
            PlayerPrefs.SetInt("hurda_" + d.model, 0);
            PlayerPrefs.Save();
            return null;
        }

        /// <summary>Olunce / yakalaninca: cepteki paranin %25'i (en az eski ceza) gider, bankadaki kalir.</summary>
        public static int PocketFee(int money, int minFee)
        {
            return Mathf.Min(money, Mathf.Max(minFee, Mathf.RoundToInt(money * PocketLoss)));
        }

        // ---------------------------------------------------------------- ATM'ler
        void BuildAtms()
        {
            built = true;
            atms.Clear();
            int[][] nodes = { new[] { 1, 1 }, new[] { 3, 2 }, new[] { 5, 1 }, new[] { 2, 4 }, new[] { 4, 4 }, new[] { 6, 5 }, new[] { 1, 6 }, new[] { 4, 6 }, new[] { 6, 3 }, new[] { 3, 5 } };
            GameObject root = new GameObject("atmler");
            Material body = Mats.Color(new Color(0.15f, 0.35f, 0.6f), 0.4f, 0.6f);
            Material scr = Mats.Emit(new Color(0.3f, 0.9f, 0.5f), 1.2f);
            Material sign = Mats.Emit(new Color(1f, 0.8f, 0.2f), 1.0f);
            foreach (int[] n in nodes)
            {
                if (!City.ValidNode(n[0], n[1])) continue;
                Vector3 c = City.Node(n[0], n[1]);
                Vector3 p = c + new Vector3(City.ROAD_HALF + 3.2f, 0f, City.ROAD_HALF + 6f);
                p.y = City.CURB;
                GameObject a = GameObject.CreatePrimitive(PrimitiveType.Cube);
                a.name = "atm"; a.transform.SetParent(root.transform, false);
                a.transform.position = p + Vector3.up * 1.0f;
                a.transform.localScale = new Vector3(0.9f, 2f, 0.7f);
                a.GetComponent<Renderer>().sharedMaterial = body;
                GameObject s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(s.GetComponent<Collider>());
                s.transform.SetParent(a.transform, false);
                s.transform.localPosition = new Vector3(-0.51f, 0.18f, 0f); s.transform.localScale = new Vector3(0.02f, 0.25f, 0.6f);
                s.GetComponent<Renderer>().sharedMaterial = scr;
                GameObject t = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(t.GetComponent<Collider>());
                t.transform.SetParent(a.transform, false);
                t.transform.localPosition = new Vector3(0f, 0.47f, 0f); t.transform.localScale = new Vector3(1.05f, 0.08f, 0.8f);
                t.GetComponent<Renderer>().sharedMaterial = sign;
                atms.Add(p);
            }
        }

        public List<Vector3> Atms { get { return atms; } }

        void Update()
        {
            Game g = Game.I;
            if (g == null || g.city == null) return;
            if (!built) { BuildAtms(); Interest(); CheckDaily(); }
            atmCheckT -= Time.unscaledDeltaTime;
            if (atmCheckT <= 0f)
            {
                atmCheckT = 0.3f;
                nearAtm = -1;
                if (!g.inCar && g.state == GameState.Playing)
                    for (int i = 0; i < atms.Count; i++)
                        if (Util.FlatDist(atms[i], g.PlayerPos) < 3.2f) { nearAtm = i; break; }
            }
        }

        void OnGUI()
        {
            Game g = Game.I;
            if (g == null || Hud.hideAll) return;
            float W = Screen.width, H = Screen.height, S = H / 720f;
            if (sBtn == null)
            {
                sBtn = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(22 * S), fontStyle = FontStyle.Bold };
                sLab = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20 * S), alignment = TextAnchor.MiddleCenter, wordWrap = true };
                sBig = new GUIStyle(sLab) { fontSize = Mathf.RoundToInt(30 * S), fontStyle = FontStyle.Bold };
            }
            // ATM dugmesi
            if (g.state == GameState.Playing && nearAtm >= 0)
            {
                Rect r = new Rect(W * 0.5f - 120 * S, H - 230 * S, 240 * S, 60 * S);
                Hud.DugmeVar();
                if (GUI.Button(r, Loc.T("ATM (BANKA)"), sBtn)) { Hud.phonePage = 10; atmOpen = true; g.SetState(GameState.Phone); }
            }
            // gunluk odul penceresi
            if (dailyPending && g.state == GameState.Playing)
            {
                Hud.FareGerek();
                int today = Today(), last = PlayerPrefs.GetInt("gunluk_son", -10);
                int streak = last == today - 1 ? DailyStreak % 7 + 1 : 1;
                float w = 620 * S, h = 300 * S;
                Rect box = new Rect(W * 0.5f - w / 2, H * 0.5f - h / 2, w, h);
                GUI.color = new Color(0f, 0f, 0f, 0.8f); GUI.DrawTexture(box, white); GUI.color = Color.white;
                GUI.color = new Color(1f, 0.85f, 0.25f);
                GUI.Label(new Rect(box.x, box.y + 10 * S, w, 50 * S), Loc.T("GÜNLÜK ÖDÜL"), sBig);
                GUI.color = Color.white;
                float cw = (w - 40 * S) / 7f;
                for (int i = 0; i < 7; i++)
                {
                    Rect c = new Rect(box.x + 20 * S + i * cw, box.y + 75 * S, cw - 6 * S, 90 * S);
                    GUI.color = i + 1 < streak ? new Color(0.3f, 0.7f, 0.35f, 0.9f) : (i + 1 == streak ? new Color(1f, 0.75f, 0.2f, 0.95f) : new Color(1f, 1f, 1f, 0.15f));
                    GUI.DrawTexture(c, white);
                    GUI.color = Color.white;
                    GUI.Label(new Rect(c.x, c.y + 4 * S, c.width, 30 * S), (i + 1) + ". " + Loc.T("gün"), sLab);
                    GUI.Label(new Rect(c.x, c.y + 40 * S, c.width, 40 * S), (DailyRewards[i] / 1000f).ToString("0.#") + "K", sLab);
                }
                GUI.Label(new Rect(box.x, box.y + 172 * S, w, 40 * S), Loc.T("Her gün gir, seri büyüsün. 7. gün büyük ödül! Bir gün kaçırırsan seri sıfırlanır."), sLab);
                if (GUI.Button(new Rect(box.x + w / 2 - 130 * S, box.y + h - 80 * S, 260 * S, 64 * S), Loc.T("AL  +") + Util.Money(DailyRewards[streak - 1]), sBtn)) ClaimDaily();
            }
        }
    }
}
