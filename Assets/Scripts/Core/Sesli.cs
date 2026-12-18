using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Sesli arama: Unity Vivox. Iki kisi ayni ozel kanala girer (sadece ses).
    /// Vivox acilamazsa arama yazili olarak bilgi verir; oyun etkilenmez.
    /// </summary>
    public static class Sesli
    {
        static bool inited, loggedIn, working;
        static string current = "";
        public static string error = "";
        /// <summary>Arama ekraninda gorunen ses durumu (izin, baglanti).</summary>
        public static string durum = "";
        public static bool joined;
        /// <summary>Karsi taraf kanala girince (arayan taraf bunu "kabul edildi" sinyali olarak da kullanir).</summary>
        public static Action<string> PeerJoined;
        static bool hooked;
        static string listenCh = "";

        /// <summary>
        /// Vivox sunucu bilgileri (Unity Dashboard > Vivox > Credentials). Gizli anahtar bilerek yok:
        /// token'i Unity Authentication verir. Her UnityServices.InitializeAsync cagrisinda kullanilmali.
        /// </summary>
        public static InitializationOptions Ayar(InitializationOptions o = null)
        {
            if (o == null) o = new InitializationOptions();
            o.SetOption("com.unity.services.vivox.server", "https://unity.vivox.com/appconfig/18968-ceyo_-15304");
            o.SetOption("com.unity.services.vivox.domain", "mtu1xp.vivox.com");
            o.SetOption("com.unity.services.vivox.issuer", "18968-ceyo_-15304");
            return o;
        }

        /// <summary>Arama baslarken: mikrofon izni ve Vivox girisi.</summary>
        public static async void Prepare()
        {
            // Microphone sinifina basvurmak Unity'nin manifeste RECORD_AUDIO izni eklemesini saglar (Vivox bunu kendiliginden eklemeyebilir)
            try { int n = Microphone.devices.Length; Debug.Log("mikrofon sayisi: " + n); } catch { }
            MicIste();
            await Login();
        }

        static void MicIste()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
#endif
        }

        /// <summary>Mikrofon izni verilene kadar bekler (en fazla ~20 sn). Izin penceresi acikken kanala girmek sesi bozar.</summary>
        static async Task<bool> MicHazir()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) return true;
            MicIste();
            for (int w = 0; w < 80; w++)
            {
                await Task.Delay(250);
                if (UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) return true;
            }
            return false;
#else
            await Task.Yield();
            return true;
#endif
        }

        static async Task Login()
        {
            if (loggedIn || working) return;
            working = true;
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync(Ayar());
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
                for (int w = 0; w < 20 && VivoxService.Instance == null; w++) await Task.Delay(250);
                if (VivoxService.Instance == null) throw new Exception("Vivox servisi yok (durum " + UnityServices.State + ")"); if (false) throw new Exception("Vivox servisi yok (kayit edilmedi)");
                if (!inited) { await VivoxService.Instance.InitializeAsync(); inited = true; }
                if (!VivoxService.Instance.IsLoggedIn)
                    await VivoxService.Instance.LoginAsync(new LoginOptions { DisplayName = Account.I != null ? Account.I.username : "oyuncu" });
                if (!hooked) { VivoxService.Instance.ParticipantAddedToChannel += OnParticipantAdded; hooked = true; }
                loggedIn = true;
                error = "";
            }
            catch (Exception e)
            {
                string m = (e.GetType().Name + ": " + e.Message + " @" + (e.StackTrace ?? "").Split((char)10)[0]) ?? ""; if (m.Length > 110) m = m.Substring(0, 110);
                error = "Sesli arama kullanılamıyor: " + m;
                Debug.Log("Vivox: " + e.Message);
            }
            working = false;
        }

        static void OnParticipantAdded(VivoxParticipant p)
        {
            try { if (p != null && !p.IsSelf && p.ChannelName == current && PeerJoined != null) PeerJoined(p.ChannelName); }
            catch (Exception e) { Debug.Log("Vivox katilimci: " + e.Message); }
        }

        /// <summary>Giris bitene kadar bekler (en fazla ~12 sn).</summary>
        static async Task<bool> GirisBekle()
        {
            await Login();
            for (int w = 0; w < 48 && !loggedIn && working; w++) await Task.Delay(250);
            return loggedIn;
        }

        /// <summary>
        /// Arayan taraf, arama calarken sessizce kanala girer ve bekler: karsi taraf kanala girince arama acilir.
        /// "Kabul edildi" mesaji (arkadas servisi) kaybolsa bile calisan ikinci bir sinyal.
        /// </summary>
        public static async void Listen(string channel)
        {
            if (string.IsNullOrEmpty(channel)) return;
            try { int n = Microphone.devices.Length; Debug.Log("mikrofon sayisi: " + n); } catch { }
            MicIste();
            durum = "Ses hazırlanıyor...";
            if (!await GirisBekle()) { durum = ""; return; }
            try
            {
                if (!string.IsNullOrEmpty(current) && current != channel) { try { await VivoxService.Instance.LeaveChannelAsync(current); } catch { } }
                current = channel; listenCh = channel;
                await VivoxService.Instance.JoinGroupChannelAsync(channel, ChatCapability.AudioOnly);
                VivoxService.Instance.MuteInputDevice();   // acilana kadar mikrofon kapali
                durum = "Ses kanalı hazır, karşı taraf bekleniyor";
                Debug.Log("Vivox kanal dinleniyor: " + channel);
            }
            catch (Exception e)
            {
                string m = e.GetType().Name + ": " + e.Message; if (m.Length > 90) m = m.Substring(0, 90);
                error = "Sesli bağlantı kurulamadı: " + m;
                durum = "";
                Debug.Log("Vivox dinleme: " + e.Message);
            }
        }

        public static async void Join(string channel)
        {
            if (string.IsNullOrEmpty(channel)) return;
            joined = false;
            durum = "Ses bağlanıyor...";
            if (!await GirisBekle()) { durum = ""; return; }
            bool mic = await MicHazir();
            try
            {
                bool zatenIcinde = listenCh == channel && current == channel;
                if (!zatenIcinde)
                {
                    if (!string.IsNullOrEmpty(current)) { try { await VivoxService.Instance.LeaveChannelAsync(current); } catch { } }
                    current = channel;
                    await VivoxService.Instance.JoinGroupChannelAsync(channel, ChatCapability.AudioOnly);
                }
                if (mic) VivoxService.Instance.UnmuteInputDevice();
                joined = true;
                durum = mic ? "Ses bağlı" : "Ses bağlı ama mikrofon izni yok: karşı taraf seni duymaz. Telefon ayarlarından mikrofon iznini aç.";
                Debug.Log("Vivox kanal girildi: " + channel + " mikrofon=" + mic);
            }
            catch (Exception e)
            {
                string m = e.GetType().Name + ": " + e.Message; if (m.Length > 90) m = m.Substring(0, 90);
                error = "Sesli bağlantı kurulamadı: " + m;
                durum = "";
                Debug.Log("Vivox kanal: " + e.Message);
            }
        }

        public static async void Leave()
        {
            joined = false; durum = ""; listenCh = "";
            if (string.IsNullOrEmpty(current) || !loggedIn) { current = ""; return; }
            string ch = current;
            current = "";
            try { await VivoxService.Instance.LeaveChannelAsync(ch); } catch (Exception e) { Debug.Log("Vivox cikis: " + e.Message); }
        }

        public static void Mute(bool m)
        {
            if (!loggedIn) return;
            try { if (m) VivoxService.Instance.MuteInputDevice(); else VivoxService.Instance.UnmuteInputDevice(); } catch { }
        }

        /// <summary>Hoparlor: acikken ses yuksek, kapaliyken kisik (kulaklik gibi).</summary>
        public static void Speaker(bool on)
        {
            if (!loggedIn) return;
            try { VivoxService.Instance.SetOutputDeviceVolume(on ? 10 : -15); } catch { }
        }
    }
}
