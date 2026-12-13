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
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
#endif
            await Login();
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

        public static async void Join(string channel)
        {
            if (string.IsNullOrEmpty(channel)) return;
            await Login();
            if (!loggedIn) return;
            try
            {
                if (!string.IsNullOrEmpty(current)) { try { await VivoxService.Instance.LeaveChannelAsync(current); } catch { } }
                current = channel;
                await VivoxService.Instance.JoinGroupChannelAsync(channel, ChatCapability.AudioOnly);
                VivoxService.Instance.UnmuteInputDevice();
            }
            catch (Exception e)
            {
                error = "Sesli bağlantı kurulamadı.";
                Debug.Log("Vivox kanal: " + e.Message);
            }
        }

        public static async void Leave()
        {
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
