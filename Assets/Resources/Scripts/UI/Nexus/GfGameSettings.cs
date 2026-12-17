using System;
using System.Collections.Generic;
using Assets.Resources.Scripts.Economy.Domain;
using UnityEngine;

namespace Assets.Resources.Scripts.UI.Nexus
{
    /// <summary>
    /// System settings backed by PlayerPrefs: audio (master via AudioListener, music/SFX via SoundManager
    /// sources), display (fullscreen / vsync / frame cap / resolution), gameplay (default battle speed,
    /// damage numbers) and reduced motion. Applied at startup and whenever a value changes.
    /// </summary>
    public static class GfGameSettings
    {
        static bool loaded;
        static float master = GfGameSettingsRules.DefaultVolume;
        static float music = GfGameSettingsRules.DefaultVolume;
        static float sfx = GfGameSettingsRules.DefaultVolume;
        static bool fullscreen = true;
        static bool vsync = true;
        static int frameCap = GfGameSettingsRules.DefaultFrameCap;
        static int resWidth;
        static int resHeight;
        static float battleSpeed = GfGameSettingsRules.DefaultBattleSpeed;
        static bool damageNumbers = true;
        static bool reducedMotion;

        public static event Action Changed;

        static void EnsureLoaded()
        {
            if (loaded)
                return;
            loaded = true;
            master = GfGameSettingsRules.ClampVolume(PlayerPrefs.GetFloat(GfGameSettingsRules.MasterVolumeKey, GfGameSettingsRules.DefaultVolume));
            music = GfGameSettingsRules.ClampVolume(PlayerPrefs.GetFloat(GfGameSettingsRules.MusicVolumeKey, GfGameSettingsRules.DefaultVolume));
            sfx = GfGameSettingsRules.ClampVolume(PlayerPrefs.GetFloat(GfGameSettingsRules.SfxVolumeKey, GfGameSettingsRules.DefaultVolume));
            fullscreen = PlayerPrefs.GetInt(GfGameSettingsRules.FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
            vsync = PlayerPrefs.GetInt(GfGameSettingsRules.VSyncKey, QualitySettings.vSyncCount > 0 ? 1 : 0) == 1;
            frameCap = GfGameSettingsRules.SanitizeFrameCap(PlayerPrefs.GetInt(GfGameSettingsRules.FrameCapKey, GfGameSettingsRules.DefaultFrameCap));
            resWidth = PlayerPrefs.GetInt(GfGameSettingsRules.ResolutionWidthKey, 0);
            resHeight = PlayerPrefs.GetInt(GfGameSettingsRules.ResolutionHeightKey, 0);
            battleSpeed = GfGameSettingsRules.SanitizeBattleSpeed(PlayerPrefs.GetFloat(GfGameSettingsRules.BattleSpeedKey, GfGameSettingsRules.DefaultBattleSpeed));
            damageNumbers = PlayerPrefs.GetInt(GfGameSettingsRules.DamageNumbersKey, 1) == 1;
            reducedMotion = PlayerPrefs.GetInt(GfGameSettingsRules.ReducedMotionKey, 0) == 1;
        }

        public static float MasterVolume { get { EnsureLoaded(); return master; } set { EnsureLoaded(); master = GfGameSettingsRules.ClampVolume(value); Save(GfGameSettingsRules.MasterVolumeKey, master); ApplyAudio(); Notify(); } }
        public static float MusicVolume { get { EnsureLoaded(); return music; } set { EnsureLoaded(); music = GfGameSettingsRules.ClampVolume(value); Save(GfGameSettingsRules.MusicVolumeKey, music); ApplyAudio(); Notify(); } }
        public static float SfxVolume { get { EnsureLoaded(); return sfx; } set { EnsureLoaded(); sfx = GfGameSettingsRules.ClampVolume(value); Save(GfGameSettingsRules.SfxVolumeKey, sfx); ApplyAudio(); Notify(); } }
        public static bool Fullscreen { get { EnsureLoaded(); return fullscreen; } set { EnsureLoaded(); fullscreen = value; PlayerPrefs.SetInt(GfGameSettingsRules.FullscreenKey, value ? 1 : 0); PlayerPrefs.Save(); ApplyDisplay(); Notify(); } }
        public static bool VSync { get { EnsureLoaded(); return vsync; } set { EnsureLoaded(); vsync = value; PlayerPrefs.SetInt(GfGameSettingsRules.VSyncKey, value ? 1 : 0); PlayerPrefs.Save(); ApplyDisplay(); Notify(); } }
        public static int FrameCap { get { EnsureLoaded(); return frameCap; } set { EnsureLoaded(); frameCap = GfGameSettingsRules.SanitizeFrameCap(value); PlayerPrefs.SetInt(GfGameSettingsRules.FrameCapKey, frameCap); PlayerPrefs.Save(); ApplyDisplay(); Notify(); } }
        public static float BattleSpeed { get { EnsureLoaded(); return battleSpeed; } set { EnsureLoaded(); battleSpeed = GfGameSettingsRules.SanitizeBattleSpeed(value); Save(GfGameSettingsRules.BattleSpeedKey, battleSpeed); Notify(); } }
        public static bool DamageNumbers { get { EnsureLoaded(); return damageNumbers; } set { EnsureLoaded(); damageNumbers = value; PlayerPrefs.SetInt(GfGameSettingsRules.DamageNumbersKey, value ? 1 : 0); PlayerPrefs.Save(); Notify(); } }
        public static bool ReducedMotion { get { EnsureLoaded(); return reducedMotion; } set { EnsureLoaded(); reducedMotion = value; PlayerPrefs.SetInt(GfGameSettingsRules.ReducedMotionKey, value ? 1 : 0); PlayerPrefs.Save(); Notify(); } }

        public static int ResolutionWidth { get { EnsureLoaded(); return resWidth > 0 ? resWidth : Screen.width; } }
        public static int ResolutionHeight { get { EnsureLoaded(); return resHeight > 0 ? resHeight : Screen.height; } }

        public static void SetResolution(int w, int h)
        {
            EnsureLoaded();
            if (w <= 0 || h <= 0)
                return;
            resWidth = w;
            resHeight = h;
            PlayerPrefs.SetInt(GfGameSettingsRules.ResolutionWidthKey, w);
            PlayerPrefs.SetInt(GfGameSettingsRules.ResolutionHeightKey, h);
            PlayerPrefs.Save();
            ApplyDisplay();
            Notify();
        }

        public static List<(int w, int h)> AvailableResolutions()
        {
            var raw = new List<(int w, int h)>();
            foreach (var r in Screen.resolutions)
                raw.Add((r.width, r.height));
            raw.Add((Screen.width, Screen.height));
            if (resWidth > 0 && resHeight > 0)
                raw.Add((resWidth, resHeight));
            var list = GfGameSettingsRules.UniqueResolutions(raw);
            if (list.Count == 0)
                list.Add((Screen.width, Screen.height));
            return list;
        }

        static void Save(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
        }

        static void Notify() => Changed?.Invoke();

        /// <summary>Applies everything that has a live engine target. Safe to call repeatedly.</summary>
        public static void ApplyAll()
        {
            EnsureLoaded();
            ApplyAudio();
            ApplyDisplay();
        }

        public static void ApplyAudio()
        {
            EnsureLoaded();
            AudioListener.volume = master;
            var sound = SoundManager.Instance;
            if (sound == null)
                return;
            if (sound.backgroundMusic != null)
                sound.backgroundMusic.volume = music;
            if (sound.soundEffect != null)
                sound.soundEffect.volume = sfx;
            if (sound.soundEffectLoop != null)
                sound.soundEffectLoop.volume = sfx;
        }

        public static void ApplyDisplay()
        {
            EnsureLoaded();
            QualitySettings.vSyncCount = vsync ? 1 : 0;
            Application.targetFrameRate = frameCap <= 0 ? -1 : frameCap;
#if !UNITY_EDITOR
            int w = resWidth > 0 ? resWidth : Screen.width;
            int h = resHeight > 0 ? resHeight : Screen.height;
            Screen.SetResolution(w, h, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            loaded = false;
            Changed = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyOnStartup()
        {
            ApplyAll();
        }
    }
}
