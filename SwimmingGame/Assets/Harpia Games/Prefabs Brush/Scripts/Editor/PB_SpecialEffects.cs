using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Compilation;
using UnityEditor.PackageManager;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Slider = UnityEngine.UIElements.Slider;
using Toggle = UnityEngine.UIElements.Toggle;

#if HARPIA_HAS_EDITOR_COROUTINES
using Unity.EditorCoroutines.Editor;
#endif

//If any error occurs, check if you have the the package Editor Coroutines
//How to install
//https://docs.unity3d.com/Packages/com.unity.editorcoroutines@1.0/manual/index.html

namespace Harpia.PrefabBrush
{
    [SuppressMessage("Domain reload", "UDR0001:Domain Reload Analyzer")]
    public class PbSpecialEffects
    {
        public static List<VfxRoutine> routines;
        private readonly ColorField _lightColor;
        private readonly Slider _lightIntensity;
        private readonly Slider _lightRange;
        private readonly Slider _specialEffectsVolume;
        private readonly Toggle _useSpecialEffects;
        public readonly ObjectField _soundClipField;
        private bool _isInstalling;

        public PbSpecialEffects(VisualElement root)
        {
            VisualElement section = root.Q<VisualElement>("special-effects-section");

            _lightIntensity = section.Find<Slider>("light-intensity", PrefabBrushTemplate.LightIntensity);
            _useSpecialEffects = section.Find<Toggle>("use-special-effects", PrefabBrushTemplate.UseSpecialEffects);
            _specialEffectsVolume = section.Find<Slider>("special-effects-volume", PrefabBrushTemplate.SpecialEffectsVolume);
            _soundClipField = section.Find<ObjectField>("sound-clip-field", PrefabBrushTemplate.SoundClipField);
            _lightRange = section.Find<Slider>("light-range", PrefabBrushTemplate.LightRange);
            _lightColor = section.Find<ColorField>("light-color", PrefabBrushTemplate.LightColor);

#if !HARPIA_HAS_EDITOR_COROUTINES
            Button installButton = new Button(InstallCoroutines)
            {
                text = "Install Editor Coroutines and Directives"
            };
            _lightIntensity.SetActive(false);
            _useSpecialEffects.SetActive(false);
            _specialEffectsVolume.SetActive(false);
            _lightRange.SetActive(false);
            _lightColor.SetActive(false);
            _soundClipField.SetActive(false);
            section.Add(installButton);
#endif



            //Unsubscribe first, this constructor runs on every CreateGUI
            CompilationPipeline.compilationStarted -= ClearAll;
            CompilationPipeline.compilationStarted += ClearAll;
        }

        public bool UseSpecialEffects => _useSpecialEffects.value;

        private void InstallCoroutines()
        {
            if (_isInstalling) return;
            _isInstalling = true;

            bool proceed = EditorUtility.DisplayDialog("Prefab Brush", "To use the special effects feature, you need to install the Editor Coroutines package. Do you want to proceed? This will require re-compilation", "Yes", "No");
            if (!proceed) return;

            Client.Add("com.unity.editorcoroutines");
            //Lock compilation
            NamedBuildTarget namedBuildTarget = GetSymbos(out string[] defines);

            const string defineSymbol = "HARPIA_HAS_EDITOR_COROUTINES";
            bool changed = false;

            if (Array.FindIndex(defines, d => d == defineSymbol) == -1)
            {
                ArrayUtility.Add(ref defines, defineSymbol);
                changed = true;
                if (changed)
                {
                    EditorApplication.LockReloadAssemblies();
                    PlayerSettings.SetScriptingDefineSymbols(namedBuildTarget, defines);
                    EditorApplication.UnlockReloadAssemblies();
                }
            }
        }

        public void Dispose()
        {
            CompilationPipeline.compilationStarted -= ClearAll;
        }

        public void LoadValues(PrefabBrushTemplate t)
        {
            if (t == null) return;
            if (_useSpecialEffects != null) _useSpecialEffects.value = t.useSpecialEffects;
            if (_specialEffectsVolume != null) _specialEffectsVolume.value = t.specialEffectsVolume;
            if (_lightIntensity != null) _lightIntensity.value = t.lightIntensity;
            if (_lightRange != null) _lightRange.value = t.lightRange;
            if (_lightColor != null) _lightColor.value = t.lightColor;
            if (_soundClipField != null) _soundClipField.value = t.soundClipField;
        }

        public void ShowEffect(GameObject obj)
        {
#if HARPIA_HAS_EDITOR_COROUTINES
            if (!_useSpecialEffects.value) return;
            if (obj == null) return;

            VfxRoutine vfx = new()
            {
                targetGo = obj,
                targetScale = obj.transform.localScale
            };

            vfx.routine = EditorCoroutineUtility.StartCoroutineOwnerless(GrowEffect(vfx));
            routines ??= new List<VfxRoutine>();
            routines.Add(vfx);
#else
//            Debug.LogWarning("[Prefab Brush] Special effects require the Editor Coroutines package. Please install it to see the effects.");
#endif
        }

        public static void ClearAll(object o)
        {
#if HARPIA_HAS_EDITOR_COROUTINES
            if (routines == null) return;
            foreach (VfxRoutine variable in routines)
            {
                if (variable.routine != null) EditorCoroutineUtility.StopCoroutine(variable.routine);

                if (variable.targetGo != null) variable.targetGo.transform.localScale = variable.targetScale;

                if (variable.light != null) Object.DestroyImmediate(variable.light.gameObject);

                if (variable.soundGo != null) Object.DestroyImmediate(variable.soundGo);
            }

            routines?.Clear();
#endif
        }

        private IEnumerator GrowEffect(VfxRoutine vfx)
        {
            const float duration = 0.3f;
            float elapsed = 0f;
            Vector3 initialScale = Vector3.zero;
            vfx.targetGo.transform.localScale = initialScale;

            //Create a light object
            GameObject lightGo = null;
            Light l = null;
            if (_lightIntensity.value > 0)
            {
                lightGo = new GameObject("VFX_Light");
                l = lightGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = _lightRange.value;
                l.intensity = _lightIntensity.value;
                l.color = _lightColor.value;
                lightGo.transform.position = vfx.targetGo.transform.position + Vector3.up * .2f;
                lightGo.hideFlags = HideFlags.HideAndDontSave;
            }

            //Sound
            AudioClip clip = _soundClipField.value as AudioClip;
            vfx.soundGo = null;
            if (clip != null)
            {
                vfx.soundGo = new GameObject("VFX_Sound");
                vfx.soundGo.hideFlags = HideFlags.HideAndDontSave;
                AudioSource audioSource = vfx.soundGo.AddComponent<AudioSource>();
                audioSource.clip = clip;
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
                audioSource.minDistance = 0f;
                audioSource.maxDistance = 9999f;
                audioSource.volume = _specialEffectsVolume == null ? 1f : _specialEffectsVolume.value;
                vfx.soundGo.transform.position = vfx.targetGo.transform.position;
                audioSource.Play();
            }

            bool hasLight = l != null;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = elapsed / duration;
                t = Mathf.Sin(t * Mathf.PI * 0.5f);

                vfx.targetGo.transform.localScale = Vector3.Lerp(initialScale, vfx.targetScale, t);

                if (hasLight) l.intensity = Mathf.Lerp(_lightIntensity.value, 0f, t);

                yield return null;
            }

            vfx.targetGo.transform.localScale = vfx.targetScale;

            if (lightGo != null) Object.DestroyImmediate(lightGo);
            if (clip != null) Object.DestroyImmediate(vfx.soundGo);

            int index = routines.FindIndex(x => x.targetGo == vfx.targetGo);
            if (index >= 0 && index < routines.Count)
                routines.RemoveAt(index);
        }

        private static NamedBuildTarget GetSymbos(out string[] defines)
        {
            BuildTarget buildTarget = EditorUserBuildSettings.activeBuildTarget;
            NamedBuildTarget namedBuildTarget = NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(buildTarget));
            PlayerSettings.GetScriptingDefineSymbols(namedBuildTarget, out defines);
            return namedBuildTarget;
        }

        public struct VfxRoutine
        {
            public GameObject targetGo;
            public GameObject soundGo;
            public Vector3 targetScale;

#if HARPIA_HAS_EDITOR_COROUTINES
            public EditorCoroutine routine;
#endif
            public Light light;
        }
    }
}