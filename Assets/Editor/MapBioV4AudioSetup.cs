using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Outbreak.Audio;
using Outbreak.CircuitMinigame;
using Outbreak.Game;
using Outbreak.Interaction;
using Outbreak.Interaction.GeneratorPuzzle;
using Outbreak.Interaction.QTE;
using Outbreak.PasswordDoor;
using Outbreak.Player;
using OUTBREAK.DCA;

namespace Outbreak.Editor
{
    /// <summary>
    /// Automatically assigns all AudioClips and configures AudioSources for Map_bio_1_V4.unity
    /// using Unity's SerializedObject pipeline (safe for scene YAML and asset GUIDs).
    /// </summary>
    public static class MapBioV4AudioSetup
    {
        private const string TARGET_SCENE_PATH = "Assets/Scenes/Trieu/V3/Map_bio_1_V4.unity";
        private const string AUDIO_ROOT = "Assets/Audio/";
        private const string V4_ROOT = "Assets/Audio/MapBioV4/";

        [MenuItem("Outbreak/Audio/Setup Map_bio_1_V4 Audio")]
        public static void SetupMapBioV4Scene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(TARGET_SCENE_PATH, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[MapBioV4AudioSetup] Could not open scene at '{TARGET_SCENE_PATH}'.");
                return;
            }

            RunSetupOnScene(scene);
        }

        [MenuItem("Outbreak/Audio/Setup Active Scene Audio")]
        public static void SetupActiveScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogError("[MapBioV4AudioSetup] No active scene found.");
                return;
            }

            RunSetupOnScene(scene);
        }

        private static void RunSetupOnScene(Scene scene)
        {
            AssetDatabase.Refresh();

            var missingAssets = new List<string>();
            AudioClip Load(string path)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null)
                {
                    missingAssets.Add(path);
                }
                return clip;
            }

            // Ambient
            var ambLabHum = Load(V4_ROOT + "Ambient/amb_lab_hum_loop.wav");
            var ambGenRoom = Load(V4_ROOT + "Ambient/amb_generator_room_loop.wav");
            var ambQuarantine = Load(V4_ROOT + "Ambient/amb_quarantine_eerie_loop.wav");
            var ambHelipadWind = Load(V4_ROOT + "Ambient/amb_outdoor_helipad_wind_loop.wav");

            // Doors & Drawers
            var sfxDoorOpen = Load(AUDIO_ROOT + "AutoDoor Tự Động Mở.MP3");
            var sfxDoorClose = Load(AUDIO_ROOT + "Đóng AutoDoor.MP3");
            var sfxDoorAlarm = Load(V4_ROOT + "Doors/sfx_bio_door_alarm.wav");
            var sfxDrawerOpen = Load(V4_ROOT + "Doors/sfx_cabinet_drawer_open.wav");
            var sfxDrawerClose = Load(V4_ROOT + "Doors/sfx_cabinet_drawer_close.wav");

            // Tasks & Minigames
            var sfxCircuitClick = Load(V4_ROOT + "Tasks/sfx_circuit_click.wav");
            var sfxCircuitVoltage = Load(V4_ROOT + "Tasks/sfx_circuit_voltage_change.wav");
            var sfxCircuitOverload = Load(V4_ROOT + "Tasks/sfx_circuit_overload.wav");
            var sfxDangerAbort = Load(V4_ROOT + "Tasks/sfx_minigame_danger_abort.wav");
            var sfxMinigameSuccess = Load(V4_ROOT + "Tasks/sfx_minigame_success.wav");
            var sfxGenSwitchClick = Load(V4_ROOT + "Tasks/sfx_gen_switch_click.wav");
            var sfxGenSliderTick = Load(V4_ROOT + "Tasks/sfx_gen_slider_tick.wav");
            var sfxGenLockTone = Load(V4_ROOT + "Tasks/sfx_gen_lock_tone.wav");
            var sfxGenStart = Load(V4_ROOT + "Tasks/sfx_gen_start.wav");
            var sfxFuelInsert = Load(V4_ROOT + "Tasks/sfx_fuel_insert.wav");
            var sfxFuelLoop = Load(V4_ROOT + "Tasks/sfx_fuel_generator_loop.wav");
            var sfxKeypadBeep = Load(V4_ROOT + "Tasks/sfx_keypad_beep.wav");
            var sfxKeypadUnlock = Load(V4_ROOT + "Tasks/sfx_keypad_unlock.wav");
            var sfxKeypadWrong = Load(V4_ROOT + "Tasks/sfx_keypad_wrong.wav");

            // Gameplay
            var sfxHeliArrival = Load(V4_ROOT + "Gameplay/sfx_helicopter_arrival.wav");

            // UI
            var uiClick = Load(V4_ROOT + "UI/ui_button_click.wav");
            var uiHover = Load(V4_ROOT + "UI/ui_button_hover.wav");
            var uiTaskNotif = Load(V4_ROOT + "UI/ui_notification_task.wav");
            var uiDangerWarn = Load(V4_ROOT + "UI/ui_danger_warning.wav");

            int updatedComponents = 0;

            // 1. Ambient Audio Controller
            var ambientController = Object.FindFirstObjectByType<MapBioAmbientAudioController>(FindObjectsInactive.Include);
            if (ambientController == null)
            {
                var audioRoot = new GameObject("[MapBioV4_Audio]");
                Undo.RegisterCreatedObjectUndo(audioRoot, "Create MapBioV4 Audio Controller");
                ambientController = Undo.AddComponent<MapBioAmbientAudioController>(audioRoot);
            }
            if (ambientController != null)
            {
                var so = new SerializedObject(ambientController);
                SetRef(so, "ambLabHum", ambLabHum);
                SetRef(so, "ambGeneratorRoom", ambGenRoom);
                SetRef(so, "ambQuarantineEerie", ambQuarantine);
                SetRef(so, "ambOutdoorHelipadWind", ambHelipadWind);
                SetRef(so, "uiButtonClick", uiClick);
                SetRef(so, "uiButtonHover", uiHover);
                SetRef(so, "uiNotificationTask", uiTaskNotif);
                SetRef(so, "uiDangerWarning", uiDangerWarn);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(ambientController);
                updatedComponents++;
            }

            // 2. BioAutoDoorController (3D spatial)
            foreach (var door in FindAll<BioAutoDoorController>())
            {
                var src = EnsureAudioSource(door.gameObject, is3D: true, loop: false, maxDistance: 22f);
                var so = new SerializedObject(door);
                SetRef(so, "audioSource", src);
                SetRef(so, "sfxOpen", sfxDoorOpen);
                SetRef(so, "sfxClose", sfxDoorClose);
                SetRef(so, "sfxAlarm", sfxDoorAlarm);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(door);
                updatedComponents++;
            }

            // 3. AutoDoorController (if present)
            foreach (var door in FindAll<AutoDoorController>())
            {
                var src = EnsureAudioSource(door.gameObject, is3D: true, loop: false, maxDistance: 20f);
                var so = new SerializedObject(door);
                SetRef(so, "doorAudioSource", src);
                SetRef(so, "openSFX", sfxDoorOpen);
                SetRef(so, "closeSFX", sfxDoorClose);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(door);
                updatedComponents++;
            }

            // 4. CabinetDrawerInteractable & SingleDrawerInteractable
            foreach (var drawer in FindAll<CabinetDrawerInteractable>())
            {
                var so = new SerializedObject(drawer);
                SetRef(so, "openSound", sfxDrawerOpen);
                SetRef(so, "closeSound", sfxDrawerClose);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(drawer);
                updatedComponents++;
            }

            foreach (var drawer in FindAll<SingleDrawerInteractable>())
            {
                var so = new SerializedObject(drawer);
                SetRef(so, "openSound", sfxDrawerOpen);
                SetRef(so, "closeSound", sfxDrawerClose);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(drawer);
                updatedComponents++;
            }

            // 5. EvacuationHelipad
            foreach (var helipad in FindAll<EvacuationHelipad>())
            {
                var src = EnsureAudioSource(helipad.gameObject, is3D: true, loop: false, maxDistance: 80f);
                var so = new SerializedObject(helipad);
                SetRef(so, "audioSource", src);
                SetRef(so, "sfxHelicopterArrival", sfxHeliArrival);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(helipad);
                updatedComponents++;
            }

            // 6. CircuitMinigameManager
            foreach (var circuit in FindAll<CircuitMinigameManager>())
            {
                var src = EnsureAudioSource(circuit.gameObject, is3D: false, loop: false);
                var so = new SerializedObject(circuit);
                SetRef(so, "audioSource", src);
                SetRef(so, "clickSound", sfxCircuitClick);
                SetRef(so, "voltageChangeSound", sfxCircuitVoltage);
                SetRef(so, "successSound", sfxMinigameSuccess);
                SetRef(so, "overloadSound", sfxCircuitOverload);
                SetRef(so, "dangerAbortSound", sfxDangerAbort);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(circuit);
                updatedComponents++;
            }

            // 7. GeneratorPuzzleManager & Stages
            foreach (var genMgr in FindAll<GeneratorPuzzleManager>())
            {
                var src = EnsureAudioSource(genMgr.gameObject, is3D: false, loop: false);
                var so = new SerializedObject(genMgr);
                SetRef(so, "audioSource", src);
                SetRef(so, "dangerAbortSound", sfxDangerAbort);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(genMgr);
                updatedComponents++;
            }

            foreach (var stage2 in FindAll<Stage2_Voltage>())
            {
                var src = EnsureAudioSource(stage2.gameObject, is3D: false, loop: false);
                var so = new SerializedObject(stage2);
                SetRef(so, "audioSource", src);
                SetRef(so, "switchClickSound", sfxGenSwitchClick);
                SetRef(so, "successSound", sfxMinigameSuccess);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(stage2);
                updatedComponents++;
            }

            foreach (var stage3 in FindAll<Stage3_Frequency>())
            {
                var src = EnsureAudioSource(stage3.gameObject, is3D: false, loop: false);
                var so = new SerializedObject(stage3);
                SetRef(so, "audioSource", src);
                SetRef(so, "sliderTickSound", sfxGenSliderTick);
                SetRef(so, "lockToneSound", sfxGenLockTone);
                SetRef(so, "generatorStartSound", sfxGenStart);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(stage3);
                updatedComponents++;
            }

            // 8. FuelGeneratorInteractable
            foreach (var fuelGen in FindAll<FuelGeneratorInteractable>())
            {
                var runSrc = EnsureChildAudioSource(fuelGen.transform, "Audio_FuelGeneratorRunning", is3D: true, loop: true, maxDistance: 25f, clip: sfxFuelLoop);
                var insertSrc = EnsureChildAudioSource(fuelGen.transform, "Audio_FuelInsert", is3D: true, loop: false, maxDistance: 15f, clip: sfxFuelInsert);
                var so = new SerializedObject(fuelGen);
                SetRef(so, "runningAudio", runSrc);
                SetRef(so, "insertFuelAudio", insertSrc);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(fuelGen);
                updatedComponents++;
            }

            // 9. Password Door & Alarm Indicator
            foreach (var board in FindAll<DoorPasswordBoard>())
            {
                var src = EnsureAudioSource(board.gameObject, is3D: true, loop: false, maxDistance: 15f);
                var so = new SerializedObject(board);
                SetRef(so, "audioSource", src);
                SetRef(so, "sfxButtonClick", sfxKeypadBeep);
                SetRef(so, "sfxSuccess", sfxKeypadUnlock);
                SetRef(so, "sfxWrong", sfxKeypadWrong);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(board);
                updatedComponents++;
            }

            foreach (var ui in FindAll<PasswordDoorUI>())
            {
                var src = EnsureAudioSource(ui.gameObject, is3D: false, loop: false);
                var so = new SerializedObject(ui);
                SetRef(so, "audioSource", src);
                SetRef(so, "sfxButtonClick", sfxKeypadBeep);
                SetRef(so, "sfxCorrect", sfxKeypadUnlock);
                SetRef(so, "sfxWrong", sfxKeypadWrong);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(ui);
                updatedComponents++;
            }

            foreach (var alarm in FindAll<SecretDoorAlarmIndicator>())
            {
                var src = EnsureAudioSource(alarm.gameObject, is3D: true, loop: false, maxDistance: 25f);
                var so = new SerializedObject(alarm);
                SetRef(so, "audioSource", src);
                SetRef(so, "sfxInfectedAlertChime", sfxDoorAlarm);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(alarm);
                updatedComponents++;
            }

            // 10. QTEManager
            foreach (var qte in FindAll<QTEManager>())
            {
                var src = EnsureAudioSource(qte.gameObject, is3D: false, loop: false);
                var so = new SerializedObject(qte);
                SetRef(so, "audioSource", src);
                SetRef(so, "warningSound", uiDangerWarn);
                SetRef(so, "greatSound", sfxMinigameSuccess);
                SetRef(so, "goodSound", sfxGenLockTone);
                SetRef(so, "failSound", sfxDangerAbort);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(qte);
                updatedComponents++;
            }

            // 11. FlashlightController (if present in scene)
            foreach (var flashlight in FindAll<FlashlightController>())
            {
                var src = EnsureAudioSource(flashlight.gameObject, is3D: true, loop: false, maxDistance: 12f);
                var so = new SerializedObject(flashlight);
                SetRef(so, "_audioSource", src);
                SetRef(so, "_lowBatteryClip", sfxCircuitOverload);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(flashlight);
                updatedComponents++;
            }

            EditorSceneManager.MarkSceneDirty(scene);

            if (missingAssets.Count > 0)
            {
                Debug.LogWarning($"[MapBioV4AudioSetup] Completed with {updatedComponents} components configured, but {missingAssets.Count} audio asset(s) were not found:\n- " + string.Join("\n- ", missingAssets));
            }
            else
            {
                Debug.Log($"[MapBioV4AudioSetup] Successfully configured audio on {updatedComponents} components in '{scene.name}'. Save the scene (Ctrl+S) to keep changes.");
            }
        }

        private static T[] FindAll<T>() where T : Object
        {
            return Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private static void SetRef(SerializedObject so, string propertyName, Object value)
        {
            if (value == null) return;
            var prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
            }
        }

        private static AudioSource EnsureAudioSource(GameObject go, bool is3D, bool loop, float maxDistance = 20f)
        {
            var src = go.GetComponent<AudioSource>();
            if (src == null)
            {
                src = Undo.AddComponent<AudioSource>(go);
            }
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = is3D ? 1f : 0f;
            if (is3D)
            {
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = 1.5f;
                src.maxDistance = maxDistance;
            }
            EditorUtility.SetDirty(src);
            return src;
        }

        private static AudioSource EnsureChildAudioSource(Transform parent, string childName, bool is3D, bool loop, float maxDistance, AudioClip clip)
        {
            Transform existing = parent.Find(childName);
            GameObject childGo;
            if (existing != null)
            {
                childGo = existing.gameObject;
            }
            else
            {
                childGo = new GameObject(childName);
                Undo.RegisterCreatedObjectUndo(childGo, "Create Child AudioSource");
                childGo.transform.SetParent(parent, false);
            }

            var src = EnsureAudioSource(childGo, is3D, loop, maxDistance);
            if (clip != null)
            {
                src.clip = clip;
                EditorUtility.SetDirty(src);
            }
            return src;
        }
    }
}
