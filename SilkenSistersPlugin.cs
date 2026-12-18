using al3ks1sCore.AssetManagers;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using PrepatcherPlugin;
using SilkenSisters.Patches;
using SilkenSisters.Utils;
using Silksong.AssetHelper.ManagedAssets;
using Silksong.DataManager;
using System;
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.SceneManagement;
using SD = System.Diagnostics;

// Idea by AidaCamelia0516

// Three levels of fight :
// Lvl 1: Lace 1 Skipped -> Fight lace 1 and phantom at the same time       -> Cutscene shows hornet and lace instead of phantom, the moment parry is hit, phantom kicks lace out and take the bullet
// Lvl 2: Deep memory in organ chamber -> Lace 2 + Phantom                  -> This time lace takes the bullet, single final phase of dragoon dash
// Lvl 3: Taunt challenge in deep memory -> Lace 2 + Phantom on steroids    -> Fakeout cutscene, goes on normally until lace repels hornet + Hard phase

// ^.*SilkenSisters.*$

namespace SilkenSisters
{

    public class SaveData
    {
        public bool laceMourned { get; set; }
    }

    [BepInAutoPlugin(id: "io.github.al3ks1s.silkensisters")]
    [BepInDependency(al3ks1sCore.al3ks1sCorePlugin.Id)]
    [BepInDependency(BepInExUtilities.BepInExUtilitiesPlugin.Id)]
    [BepInDependency(Silksong.FsmUtil.Plugin.Id)]
    [BepInDependency(Silksong.I18N.I18NPlugin.Id)]
    [BepInDependency(Silksong.AssetHelper.AssetHelperPlugin.Id)]
    [BepInDependency(PrepatcherPlugin.PrepatcherPlugin.Id)]
    [BepInDependency(Silksong.DataManager.DataManagerPlugin.Id)]
    [BepInDependency(Silksong.UnityHelper.UnityHelperPlugin.Id)]
    [BepInDependency("io.github.flibber-hk.filteredlogs", BepInDependency.DependencyFlags.SoftDependency)]
    public partial class SilkenSisters : BaseUnityPlugin, ISaveDataMod<SaveData>
    {
        public static SilkenSisters instance;
        public static string SilkenSistersPath = string.Empty; // Catalog load path do not touch

        private SaveData _saveData = new();

        [AllowNull]
        public SaveData SaveData { get => _saveData; set => _saveData = value ?? new(); }
        
        internal AssetManager assetManager = new AssetManager();
        internal SilkenSistersConfig configManager = new SilkenSistersConfig();
        
        internal static ManualLogSource Log;

        public static IResourceLocator SilkenSistersCatalog;

        private GameObject organLoaderCache;
        private GameObject tankRespawnMarker;

        internal Harmony _langagepatches;
        internal Harmony _encounterpatches;

        private void Awake()
        {
            //FilteredLogs.API.ApplyFilter(Name, BepInEx.Logging.LogLevel.Fatal | BepInEx.Logging.LogLevel.Error | BepInEx.Logging.LogLevel.Warning);

            SilkenSisters.instance = this;

            SilkenSisters.Log = new ManualLogSource("SilkenSisters");
            BepInEx.Logging.Logger.Sources.Add(Log);

            SilkenSistersPath = CatalogManager.GetAssetPath(Info, "Assets");
            SilkenSistersCatalog = CatalogManager.Instance.LoadCatalog(SilkenSistersPath, "Assets", "catalog");

            configManager.BindConfig(Config);
            assetManager.RequestAssets();

            SceneManager.sceneLoaded += onSceneLoaded;

            _encounterpatches = Harmony.CreateAndPatchAll(typeof(EncounterPatches));
            StartCoroutine(WaitAndPatch()); 
            
            Log.LogMessage($"Plugin loaded and initialized");
        }

        void Start()
        {

        }

        void OnDestroy()
        {
            assetManager.ClearCache();

            _langagepatches.UnpatchSelf();
            _encounterpatches.UnpatchSelf();
        } 
        private IEnumerator WaitAndPatch()
        {
            yield return new WaitForSeconds(2f); // Give game time to init Language
            _langagepatches = Harmony.CreateAndPatchAll(typeof(Language_Get_Patch));

            yield return assetManager.CacheObjects();
            assetManager.prefabCache.InstantiateAsset("Bootstrap");
            var journalItem = assetManager.journalItemCache["Silken Sisters Memory"];
            EnemyJournalManager.Instance.recordList.Add(journalItem.Result);

        }

        private void onSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Log.LogDebug($"[onSceneLoaded] Scene loaded : {scene.name}, active scene : {SceneManager.GetActiveScene()}");
            if (scene.name == "Organ_01")
                StartCoroutine(AddLoader());
        }

        public IEnumerator AddLoader()
        {
            yield return null; // Wait for a frame because we have to. Somehow.
            yield return new WaitUntil(() => { return assetManager.prefabCache.IsLoaded; });
            assetManager.prefabCache.InstantiateAsset<GameObject>("Organ Scene Loader"); 
        }

        private void Update()
        {

            CheckDebugKeybinds();

            if (Input.GetKey(configManager.modifierKey.Value) && Input.GetKeyDown(KeyCode.Y))
            {
                PlayerDataAccess.defeatedPhantom = true;
                PlayerDataAccess.defeatedLaceTower = true;
                PlayerDataAccess.blackThreadWorld = true;
                PlayerDataAccess.hasNeedolinMemoryPowerup = true;
                SilkenSisters.Log.LogWarning($"[CanSetup] Scene:{SceneManager.GetActiveScene().name} " +
                                                        $"DefeatedLace2:{PlayerDataAccess.defeatedLaceTower} " +
                                                        $"DefeatedPhantom:{PlayerDataAccess.defeatedPhantom} " +
                                                        $"Act3:{PlayerDataAccess.blackThreadWorld} " +
                                                        $"Needolin:{PlayerDataAccess.hasNeedolinMemoryPowerup}");
            }
        }

        [SD.Conditional("DEBUG")]
        private void CheckDebugKeybinds()
        {

            if (Input.GetKey(configManager.modifierKey.Value) && Input.GetKeyDown(KeyCode.U))
            {
                PlayerData.instance.defeatedPhantom = true;
                PlayerData.instance.blackThreadWorld = true;
                HeroController.instance.RefillSilkToMaxSilent();
                var op = SceneManager.LoadSceneAsync("Organ_01", LoadSceneMode.Single);
                op.completed += (AsyncOperation op) =>
                {

                };
            }

            if (Input.GetKey(configManager.modifierKey.Value) && Input.GetKeyDown(KeyCode.H))
            {
                HeroController.instance.gameObject.transform.position = new Vector3(102, 105, 0);
            }
            
            if (Input.GetKey(configManager.modifierKey.Value) && Input.GetKeyDown(KeyCode.K))
            {
                PlayerData.instance.defeatedPhantom = true;
                PlayerData.instance.blackThreadWorld = false;
                PlayerData.instance.defeatedLaceTower = false;
                PlayerData.instance.encounteredLaceTower = false;
                HeroController.instance.RefillSilkToMaxSilent();
                var op = SceneManager.LoadSceneAsync("Organ_01", LoadSceneMode.Single);
                op.completed += (AsyncOperation op) =>
                {

                };
            }

            if (Input.GetKey(configManager.modifierKey.Value) && Input.GetKeyDown(KeyCode.P))
            {
                PlayerData.instance.defeatedPhantom = true;
                PlayerData.instance.defeatedLaceTower = true;
                PlayerData.instance.encounteredLaceTower = true;
                PlayerData.instance.blackThreadWorld = true;
                PlayerData.instance.hasNeedolinMemoryPowerup = true;
                SilkenSisters.Log.LogWarning($"[CanSetup] Scene:{SceneManager.GetActiveScene().name} " +
                    $"DefeatedLace2:{PlayerDataAccess.defeatedLaceTower} " +
                    $"DefeatedPhantom:{PlayerDataAccess.defeatedPhantom} " +
                    $"Act3:{PlayerDataAccess.blackThreadWorld} " +
                    $"Needolin:{PlayerDataAccess.hasNeedolinMemoryPowerup}");
                var op = SceneManager.LoadSceneAsync("Organ_01", LoadSceneMode.Single);
                op.completed += (AsyncOperation op) =>
                {

                };
            }

            if (Input.GetKey(configManager.modifierKey.Value) && Input.GetKeyDown(KeyCode.L))
            {
                PlayerDataAccess.defeatedPhantom = false;
                PlayerDataAccess.defeatedLace1 = false;
                PlayerDataAccess.defeatedLaceTower = false;
                PlayerDataAccess.encounteredLaceTower = false;
                PlayerDataAccess.blackThreadWorld = false;
                PlayerDataAccess.hasNeedolinMemoryPowerup = false;
                PlayerDataAccess.encounteredLace1 = false;
                SilkenSisters.Log.LogWarning($"[CanSetup] " +
                    $"Scene:{SceneManager.GetActiveScene().name} " +
                    $"defeatedLace1:{PlayerDataAccess.defeatedLace1} " +
                    $"Defeated lace tower: {PlayerDataAccess.defeatedLaceTower} " +
                    $"DefeatedPhantom:{PlayerDataAccess.defeatedPhantom} " +
                    $"Act3:{PlayerDataAccess.blackThreadWorld}");
                var op = SceneManager.LoadSceneAsync("Organ_01", LoadSceneMode.Single);
                op.completed += (AsyncOperation op) =>
                {

                };
            }
        }
    }
}