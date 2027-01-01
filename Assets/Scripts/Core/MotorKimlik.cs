using System.Collections.Generic;
using UnityEngine;

namespace Kirvana
{
    /// <summary>Her arabanin motor kimligi: gercek arabadaki silindir duzeni, rolanti, devir siniri, vites, turbo ve egzoz tinisi.</summary>
    public class MotorKimlik
    {
        public string set;              // ses ailesi (MotorSes.Yukle)
        public float olcek = 1f;        // kayit devri x olcek = bu motorun devri (atesleme sikligi farki)
        public float idle = 800f, red = 6500f;
        public int vites = 5;
        public float turbo;             // 0 yok, 1 guclu
        public float am, amSira;        // silindir sirasi dengesizligi (V6, rotary, Viper'in topallamasi)
        public float f1 = 180f, g1, f2 = 1400f, g2;   // egzoz tinisi: kalin ve tiz bolge (dB)
        public float sert;              // doygunluk 0-1
        public float ses = 1f, patla = 1f;

        static MotorKimlik K(string duzen, float idle, float red, int vites, float turbo = 0f, float kalin = 0f, float tiz = 0f, float sert = 0f, float ses = 1f, float f1 = 0f, float f2 = 0f)
        {
            MotorKimlik k = new MotorKimlik { idle = idle, red = red, vites = vites, turbo = turbo, g1 = kalin, g2 = tiz, sert = sert, ses = ses };
            switch (duzen)
            {
                case "V8": k.set = "v8"; break;                                                                         // capraz krank
                case "V8D": k.set = "f136"; break;                                                                      // duz krank
                case "V12": k.set = "v12"; break;
                case "W16": k.set = "v12"; k.olcek = 0.75f; k.f1 = 120f; break;
                case "V10": k.set = "lfa"; break;
                case "V10T": k.set = "lfa"; k.am = 0.35f; k.amSira = 2.5f; k.f1 = 110f; k.f2 = 900f; break;              // Viper: esit aralikli degil
                case "I6": k.set = "i6"; break;
                case "V6": k.set = "i6"; k.am = 0.3f; k.amSira = 1.5f; k.f1 = 210f; k.f2 = 1100f; break;
                case "VR6": k.set = "i6"; k.am = 0.2f; k.amSira = 1.5f; k.f1 = 240f; k.f2 = 1700f; break;
                case "F6": k.set = "gt3"; break;
                case "I5": k.set = "lfa"; k.olcek = 2f; k.am = 0.15f; k.amSira = 1.25f; k.f1 = 260f; break;
                case "B4": k.set = "boxer"; break;
                case "I4": k.set = "i4"; break;
                case "I3": k.set = "i6"; k.olcek = 2f; k.am = 0.2f; k.amSira = 0.75f; k.f1 = 200f; break;
                case "I2": k.set = "i4"; k.olcek = 2f; k.am = 0.3f; k.amSira = 0.5f; k.f1 = 300f; break;
                case "ROT": k.set = "i4"; k.am = 0.5f; k.amSira = 1f; k.f1 = 320f; k.f2 = 2400f; break;                  // Wankel
                case "4G": k.set = "duster"; break;                                                                     // gercek kayit
                case "4R": k.set = "r4"; break;                                                                         // gercek kayit
                default: k.set = "dizel"; break;
            }
            k.ses = ses * Mathf.Pow(10f, -(kalin * 0.5f + tiz * 0.3f) / 20f) * (1f + 0.25f * (1f - Mathf.Min(1f, ses)));   // tini degisince ses seviyesi kaymasin
            if (f1 > 0f) k.f1 = f1;
            if (f2 > 0f) k.f2 = f2;
            return k;
        }

        static Dictionary<string, MotorKimlik> t;

        static void Kur()
        {
            t = new Dictionary<string, MotorKimlik>();
            //                       duzen  rolanti devir vites turbo kalin tiz  sert  ses
            t["k_w_030d2d75"] = K("V6", 700, 6800, 6, 0f, 1f, -4f, 0f, 0.75f);                 // XJ6 3.0 V6
            t["k_w_192011ef"] = K("V8", 650, 6100, 5, 0f, 1f, -4f, 0f, 0.78f);                 // XJ V8
            t["k_w_091551ed"] = K("V8", 650, 5300, 5, 0f, 5f, -1f, 0.25f, 1f, 110f);           // IROC-Z 5.7 V8
            t["k_w_0bafa5fd"] = K("W16", 850, 6500, 7, 1f, 5f, -4f, 0.15f);                    // Veyron 8.0 W16
            t["k_w_40216c29"] = K("W16", 840, 6450, 7, 1f, 5.5f, -4.5f, 0.15f);
            t["k_w_374890e6"] = K("W16", 800, 6800, 7, 1f, 6f, -3f, 0.2f);                     // Chiron
            t["k_w_8ebbd203"] = K("W16", 800, 6850, 7, 1f, 6f, -2f, 0.25f, 1.05f);
            t["k_w_0d154803"] = K("I2", 850, 5500, 4, 0f, -2f, 2f, 0.1f, 0.6f);                // 500F, 2 silindir
            t["k_w_0ede9426"] = K("V12", 1100, 9200, 7, 0f, 1f, 5f, 0.3f, 1.15f);              // FXX K
            t["k_w_11db2d5c"] = K("V6", 700, 7500, 6, 0f, 2f, 2f, 0.15f);                      // VQ37
            t["k_w_96e6bef8"] = K("V6", 720, 7500, 6, 0f, 3f, 3f, 0.25f, 1.05f);
            t["k_w_cf851ecb"] = K("V6", 780, 7700, 6, 0f, 4f, 4f, 0.4f, 1.15f);
            t["k_w_dcb6c0e1"] = K("V6", 690, 7500, 7, 0f, 0f, -3f, 0.05f, 0.92f, 160f, 800f);
            t["k_w_15e5576f"] = K("I4", 850, 7700, 5, 0f, 0f, 3f, 0.15f);                      // 190E 2.5-16 Evo
            t["k_w_1cc15628"] = K("V6", 800, 8000, 5, 0f, -1f, 4f, 0.1f, 1f, 190f, 1900f);     // NSX 3.0 VTEC
            t["k_w_2236d2d7"] = K("B4", 750, 7000, 6, 0.9f, 3f, 1f, 0.2f);                     // STI 2004
            t["k_w_e1486bac"] = K("B4", 720, 6900, 6, 1f, 4f, 0f, 0.25f, 1.05f);
            t["k_w_26b6b60c"] = K("V8", 700, 6250, 5, 0f, 4f, 1f, 0.2f);                       // Mustang GT 4.6
            t["k_w_2935f8fa"] = K("V8", 500, 4500, 4, 0f, 2f, -7f, 0f, 0.65f, 130f, 900f);     // 331 V8 1953
            t["k_w_2da5059c"] = K("4G", 750, 6500, 6, 0.4f, 0f, -2f, 0f, 0.8f);
            t["k_w_38eb721c"] = K("V8", 650, 7200, 7, 0f, 5f, 3f, 0.35f, 1.15f, 130f);         // M156 6.2 V8
            t["k_w_3fa89e6b"] = K("V8", 520, 4900, 3, 0f, 3f, -5f, 0.05f, 0.75f, 110f, 1000f); // 383 V8 1960
            t["k_w_4016c97b"] = K("V8", 560, 4800, 3, 0f, 4f, -3f, 0.35f, 0.9f, 105f, 800f);   // pasli: delik egzoz
            t["k_w_4223fcc8"] = K("V8", 650, 5500, 4, 0f, 4f, 0f, 0.25f, 1f, 125f);            // 289 V8
            t["k_w_e06683c2"] = K("V8", 680, 5800, 4, 0f, 5f, 1f, 0.35f, 1.1f, 120f);
            t["k_w_c9b36bc8"] = K("V8", 600, 5000, 4, 0f, 5f, -2f, 0.5f, 0.95f, 115f, 850f);
            t["k_w_504ce391"] = K("I6", 700, 6500, 6, 0.6f, 1f, -1f, 0.05f, 0.9f);             // V60 Polestar 3.0T
            t["k_w_505241c8"] = K("I6", 750, 6400, 4, 0f, 1f, -2f, 0.1f, 0.9f, 170f, 1000f);   // 300 SL
            t["k_w_52320661"] = K("F6", 880, 7000, 6, 0f, 3f, 2f, 0.3f, 1.1f);                 // hava sogutmali 911
            t["k_w_52d13d3b"] = K("V8D", 1000, 8500, 6, 0f, 0f, 4f, 0.15f, 1.1f);              // F430
            t["k_w_56c780a9"] = K("I4", 800, 6000, 5, 0.8f, 2f, -1f, 0.1f, 0.95f);             // Starion 2.6T
            t["k_w_5708f2ac"] = K("V8", 1200, 8000, 6, 0f, 3f, 6f, 0.5f, 1.25f);               // DTM 4.0 V8
            t["k_w_66b93b79"] = K("V8", 900, 7200, 6, 0f, 6f, 3f, 0.5f, 1.2f, 110f);
            t["k_w_7655ffbe"] = K("V10", 850, 8250, 7, 0f, 1f, 3f, 0.15f, 1.1f);               // Estoque 5.2 V10
            t["k_w_7a246b18"] = K("B4", 750, 4200, 4, 0f, -2f, -3f, 0.05f, 0.65f, 260f, 1000f); // hava sogutmali boksor
            t["k_w_7e359874"] = K("4G", 740, 6200, 7, 0.3f, -1f, -3f, 0f, 0.75f);
            t["k_w_82fd2008"] = K("V8", 750, 6500, 5, 0f, 4f, 2f, 0.3f, 1.1f);
            t["k_w_83bcb308"] = K("4R", 820, 5700, 5, 0f, 1f, 2f, 0.3f, 0.9f);
            t["k_w_8bae74bd"] = K("I3", 900, 8500, 9, 1f, 4f, 1f, 0.3f, 1.05f);                // Gemera 2.0 3 silindir
            t["k_w_8e29bc3f"] = K("I6", 650, 5500, 5, 0f, 2f, -2f, 0.1f, 0.9f);                // DB5 4.0
            t["k_w_8f9c9f63"] = K("V8", 560, 4400, 3, 0f, 3f, -6f, 0f, 0.7f, 110f, 900f);      // Eldorado
            t["k_w_a2f62937"] = K("V8", 1000, 9000, 4, 0f, 6f, 5f, 0.6f, 1.3f);                // NASCAR V8
            t["k_w_a6a35613"] = K("V8D", 900, 8500, 6, 1f, 5f, 0f, 0.3f, 1.15f);               // CC850 5.0 TT
            t["k_w_b4e5a4c5"] = K("V8", 850, 8250, 7, 1f, 5f, 1f, 0.35f, 1.15f);               // One:1
            t["k_w_da2a656b"] = K("V8", 800, 8250, 4, 1f, 4f, -1f, 0.25f, 1.1f);               // Regera
            t["k_w_adae2edc"] = K("V8D", 900, 8300, 7, 1f, 4f, -1f, 0.25f, 1.05f);             // P1 3.8 TT
            t["k_w_d805bec0"] = K("V8D", 1000, 8400, 7, 1f, 4f, 2f, 0.45f, 1.2f);
            t["k_w_b4183ce6"] = K("V8D", 950, 9200, 8, 0.9f, 3f, 3f, 0.3f, 1.15f);             // W1 4.0 TT
            t["k_w_b6a04764"] = K("V8D", 1100, 8500, 6, 0f, 3f, 5f, 0.4f, 1.25f, 160f, 1800f); // M3 GTR P60 duz krank
            t["k_w_b9b69099"] = K("4R", 800, 6000, 5, 0f, 0f, -1f, 0f, 0.8f);                  // 405 GLX
            t["k_w_d0c64b49"] = K("I4", 850, 7200, 5, 1f, 5f, -1f, 0.35f, 1.05f, 140f, 1700f); // Evo 4G63T
            t["k_w_d99bb7b0"] = K("V6", 850, 7200, 5, 1f, 4f, -1f, 0.3f);                      // XJ220 3.5 TT V6
            t["k_w_ec0f00b7"] = K("V10T", 700, 6000, 6, 0f, 5f, -2f, 0.3f, 1.1f);              // Viper 8.0 V10
            t["k_w_ee082e41"] = K("V8D", 1000, 7750, 5, 0.9f, 3f, 0f, 0.3f, 1.05f);            // F40 2.9 TT
            t["k_w_fa3fd5ee"] = K("V8", 700, 7200, 7, 0f, 5f, 4f, 0.4f, 1.2f, 125f);           // SLS 6.2 V8
            t["k_s_malibu"] = K("V8", 620, 5300, 4, 0f, 6f, -3f, 0.45f, 1f, 95f, 750f);
            t["k_s_apollo"] = K("V8", 950, 7200, 6, 0.9f, 2f, 4f, 0.25f, 1.1f, 190f, 2200f);    // Apollo 4.2 TT V8
            t["k_s_s13"] = K("I4", 850, 7200, 5, 0.9f, 1f, 2f, 0.2f, 1f, 260f, 1000f);           // SR20DET
            t["k_s_s15"] = K("I4", 880, 7500, 6, 1f, 3f, 3f, 0.35f, 1.1f);
            t["k_s_vgt"] = K("V6", 1000, 9000, 6, 0.7f, 1f, 6f, 0.35f, 1.15f);
            t["k_s_e92"] = K("V8", 750, 8400, 6, 0f, 1f, 5f, 0.2f, 1.1f, 170f, 2000f);         // S65 4.0 V8
            t["k_s_roma"] = K("V8D", 850, 7500, 8, 0.8f, 3f, 0f, 0.15f);                       // F154
            t["k_s_rx7"] = K("ROT", 850, 7500, 5, 0.9f, 1f, 5f, 0.45f, 1.1f);                  // 13B rotary
            t["k_s_e34"] = K("I6", 750, 6700, 5, 0f, 1f, 0f, 0.1f, 0.95f);
            t["k_s_r32"] = K("VR6", 720, 6600, 6, 0f, 3f, 2f, 0.15f);                          // VR6
            t["k_s_c8"] = K("V8", 650, 6600, 8, 0f, 4f, 3f, 0.25f, 1.1f);                      // LT2
            t["k_s_fiesta"] = K("I4", 820, 6500, 6, 0.6f, 1f, 1f, 0.15f, 0.9f);
            t["k_s_mp4"] = K("V8D", 850, 8500, 7, 0.9f, 3f, 1f, 0.15f, 1.05f);
            t["k_s_r34"] = K("I6", 950, 8000, 6, 1f, 2f, 3f, 0.3f, 1.1f);                      // RB26DETT
            t["k_s_countach"] = K("V12", 950, 7500, 5, 0f, 3f, 2f, 0.3f, 1.1f);                // 5.2 V12
            t["k_s_gt500"] = K("V8", 750, 6250, 6, 0.5f, 6f, 3f, 0.45f, 1.2f, 115f);           // kompresorlu 5.4
            t["k_s_m1"] = K("I6", 900, 7000, 5, 0f, 1f, 4f, 0.2f, 1.05f);                      // M88
            t["k_s_gt40"] = K("V8", 850, 7000, 4, 0f, 6f, 1f, 0.5f, 1.2f, 105f);               // 7.0 V8
            t["k_s_a90"] = K("I5", 1100, 7500, 6, 1f, 3f, 4f, 0.5f, 1.2f);                     // Audi IMSA 5 silindir turbo
            // oyunun kendi arabalari
            t["taurino_furia"] = K("V12", 1000, 8500, 7, 0f, 3f, 4f, 0.3f, 1.15f);
            t["arrow_strale"] = K("V10", 900, 8700, 7, 0f, 1f, 5f, 0.2f, 1.1f);
            t["corvallo_rosso"] = K("V8D", 1000, 8900, 7, 0f, 0f, 5f, 0.2f, 1.15f);
            t["g_entity"] = K("V12", 1100, 8800, 7, 0f, 1f, 3f, 0.15f, 1.05f);
            t["nisora_kaze"] = K("V6", 750, 7100, 6, 1f, 4f, 1f, 0.25f, 1.05f);
            t["g_carbonizzare"] = K("V8D", 950, 8000, 7, 0.4f, 2f, 2f, 0.1f);
            t["bavaro_m"] = K("I6", 800, 7600, 7, 0.7f, 2f, 3f, 0.25f, 1.05f);
            t["g_stanier"] = K("V8", 620, 5200, 4, 0f, 1f, -5f, 0f, 0.7f);
            t["g_stanier_sivil"] = K("V8", 640, 5400, 4, 0f, 2f, -4f, 0f, 0.74f);
            t["g_stanier_taksi"] = K("V8", 610, 5100, 4, 0f, 0f, -6f, 0f, 0.68f);
            t["g_stanier_polis"] = K("V8", 660, 5700, 5, 0f, 3f, -2f, 0.1f, 0.85f);
            t["g_interceptor"] = K("V8", 680, 6000, 6, 0f, 4f, -1f, 0.15f, 0.95f);
            t["g_interceptor_sivil"] = K("V8", 670, 5900, 6, 0f, 3f, -2f, 0.1f, 0.9f);
            t["g_dominator"] = K("V8", 700, 6400, 6, 0f, 5f, 0f, 0.3f, 1.05f, 120f);
            t["g_dominator_gtx"] = K("V8", 740, 6900, 6, 0f, 6f, 2f, 0.45f, 1.15f, 115f);
            t["g_alpha"] = K("V6", 720, 6800, 6, 0f, 1f, 1f, 0.1f, 0.95f);
            t["g_granger"] = K("V8", 560, 5300, 5, 0f, 3f, -5f, 0f, 0.8f, 100f);
            t["g_granger_polis"] = K("V8", 580, 5500, 5, 0f, 4f, -4f, 0.05f, 0.85f, 100f);
            t["g_bison"] = K("V8", 570, 5100, 5, 0f, 5f, -4f, 0.15f, 0.9f, 95f);
            t["g_baller"] = K("V8", 600, 6200, 7, 0.5f, 3f, -2f, 0.1f, 0.9f);
            t["g_sandking"] = K("V8", 600, 5400, 5, 0f, 6f, -2f, 0.4f, 1.05f, 95f);
            t["t_kompakt"] = K("4R", 850, 5900, 5, 0f, -3f, 1f, 0f, 0.7f, 230f);
            t["t_hatch"] = K("4R", 800, 6100, 5, 0f, -1f, 0f, 0f, 0.75f);
            t["t_sedan"] = K("4G", 760, 6000, 5, 0f, 0f, -2f, 0f, 0.78f);
            t["t_steyson"] = K("4G", 740, 5900, 5, 0f, 1f, -3f, 0f, 0.78f);
            t["t_minivan"] = K("4G", 720, 5600, 5, 0f, 1f, -5f, 0f, 0.75f);
            t["t_coupe"] = K("I4", 820, 6900, 5, 0f, 0f, 1f, 0.1f, 0.88f);
            t["t_pikap"] = K("4G", 700, 5300, 5, 0f, 4f, -3f, 0.1f, 0.9f, 110f);
            t["t_arazi"] = K("4R", 760, 5400, 5, 0f, 3f, -2f, 0.15f, 0.9f, 120f);
            t["t_suv"] = K("V6", 680, 6300, 6, 0f, 1f, -4f, 0f, 0.8f);
            t["t_spor"] = K("I4", 880, 7800, 6, 0.6f, 2f, 3f, 0.25f, 1.05f);
            t["merk_kurier"] = K("DZ", 800, 4300, 5, 0f, -1f, 1f, 0f, 0.8f, 180f);
            t["sehir_otobus"] = K("DZ", 620, 2400, 5, 0f, 3f, -4f, 0f, 1f, 90f);
            t["p_tir"] = K("DZ", 580, 2200, 8, 0.4f, 5f, -3f, 0.15f, 1.15f, 80f);
            t["p_cekici"] = K("DZ", 650, 2700, 6, 0f, 3f, -1f, 0.1f, 1f, 100f);
            t["p_motor"] = K("I4", 1200, 14000, 6, 0f, -5f, 5f, 0.25f, 1f, 200f, 3000f);
            t["p_motor"].olcek = 1.55f;
            t["merk_kurier"].olcek = 1.8f; t["p_cekici"].olcek = 1.15f; t["sehir_otobus"].olcek = 1.05f;
            t["p_scooter"] = K("I2", 1400, 8000, 4, 0f, -6f, 2f, 0.2f, 0.6f, 200f, 2200f);
        }

        /// <summary>null = motoru yok (bisiklet, elektrikli).</summary>
        public static MotorKimlik Al(CarDef d)
        {
            if (t == null) Kur();
            MotorKimlik k;
            if (d == null || d.model == null) return t["t_sedan"];
            if (d.model == "p_bisiklet" || d.model == "k_w_675e7831") return null;
            if (t.TryGetValue(d.model, out k) || (d.prefab != null && t.TryGetValue(d.prefab, out k))) return k;
            // listede olmayan araba: guce gore, ama isminden turetilen kucuk farkla (hicbiri ayni olmasin)
            uint h = 2166136261; foreach (char c in d.model) h = (h ^ c) * 16777619;
            float a = (h & 255) / 255f - 0.5f, b = ((h >> 8) & 255) / 255f - 0.5f;
            k = d.mass > 3500f ? K("DZ", 620, 2400, 6) : d.maxSpeed > 80f ? K("V8D", 950, 8300, 7) : d.maxSpeed > 62f ? K("I6", 780, 7000, 6) : K("4G", 760, 6000, 5, 0f, 0f, -2f, 0f, 0.8f);
            k.g1 += a * 5f; k.g2 += b * 6f; k.red *= 1f + a * 0.08f; k.idle *= 1f + b * 0.1f;
            t[d.model] = k;
            return k;
        }
    }

    /// <summary>Arabaya ozel egzoz tinisi: silindir dengesizligi, iki rezonans, hafif doygunluk. Motor kaynaklarinin karisimina uygulanir.</summary>
    public class MotorTini : MonoBehaviour
    {
        public volatile float amHiz, am, sert, yuk;
        float b10 = 1f, b11, b12, a11, a12, b20 = 1f, b21, b22, a21, a22;
        readonly float[] z = new float[8];
        double faz;
        int sr;

        public void Ayarla(MotorKimlik k)
        {
            sr = AudioSettings.outputSampleRate;
            Tepe(k.f1, k.g1, 0.9f, out b10, out b11, out b12, out a11, out a12);
            Tepe(k.f2, k.g2, 0.7f, out b20, out b21, out b22, out a21, out a22);
            am = k.am; sert = k.sert;
        }

        void Tepe(float f, float db, float q, out float b0, out float b1, out float b2, out float a1, out float a2)
        {
            float A = Mathf.Pow(10f, db / 40f), w = 2f * Mathf.PI * Mathf.Min(f, sr * 0.4f) / sr, al = Mathf.Sin(w) / (2f * q), c = Mathf.Cos(w), n = 1f + al / A;
            b0 = (1f + al * A) / n; b1 = -2f * c / n; b2 = (1f - al * A) / n; a1 = b1; a2 = (1f - al / A) / n;
        }

        void OnAudioFilterRead(float[] d, int ch)
        {
            if (sr <= 0) return;
            double adim = 2.0 * System.Math.PI * amHiz / sr;
            float s = sert, m = am, g = 1f + 5f * s, norm = 1f / (1f + 1.6f * s);
            int kanal = ch > 2 ? 2 : ch;
            for (int i = 0; i < d.Length; i += ch)
            {
                float mod = 1f;
                if (m > 0f) { faz += adim; if (faz > 6.283185307) faz -= 6.283185307; mod = 1f + m * (float)System.Math.Cos(faz); }
                for (int c = 0; c < kanal; c++)
                {
                    int o = c * 4;
                    float x = d[i + c] * mod;
                    float y = b10 * x + z[o]; z[o] = b11 * x - a11 * y + z[o + 1]; z[o + 1] = b12 * x - a12 * y;
                    x = y; y = b20 * x + z[o + 2]; z[o + 2] = b21 * x - a21 * y + z[o + 3]; z[o + 3] = b22 * x - a22 * y;
                    if (s > 0.01f) { float u = y * g; y = u / (1f + (u < 0f ? -u : u)) * (1f + 1f / g) * norm; }   // egzozun yirtilmasi
                    d[i + c] = y > 1f ? 1f : y < -1f ? -1f : y;
                }
            }
        }
    }
}
