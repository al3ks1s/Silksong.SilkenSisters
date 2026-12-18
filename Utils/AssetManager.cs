using Silksong.AssetHelper;
using Silksong.FsmUtil;
using Silksong.AssetHelper.ManagedAssets;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;

namespace SilkenSisters.Utils
{

    internal class AssetManager
    {

        internal ManagedAssetGroup<GameObject> prefabCache;
        internal ManagedAssetGroup<EnemyJournalRecord> journalItemCache;
        
        internal void RequestAssets()
        {
            prefabCache = new ManagedAssetGroup<GameObject>(new Dictionary<string, string>()
            {
                { "Organ Scene Loader", "Assets/Mods/Silken Sisters/Prefabs/Organ Scene Loader.prefab" },
                { "Tank Respawn Door", "Assets/Mods/Silken Sisters/Prefabs/door_wakeOnGround.prefab" },
                // { "Memory Group", "Assets/Mods/Silken Sisters/Prefabs/Memory Group.prefab" },
                // { "Memory Loader", "Assets/Mods/Silken Sisters/Prefabs/Organ Scene Loader Memory.prefab" },
                { "Bootstrap", "Assets/Mods/Silken Sisters/Prefabs/Bootstrap.prefab" },
            });

            journalItemCache = new ManagedAssetGroup<EnemyJournalRecord>(new Dictionary<string, string>()
            {
                { "Silken Sisters Memory", "Assets/Mods/Silken Sisters/Data Assets/Journal Entries/Entries/Silken Sisters Memory.asset" },
            });     
        }

        internal IEnumerator CacheObjects()
        {
            yield return prefabCache.Load();
            yield return journalItemCache.Load();

        }

        internal void ClearCache()
        {
            prefabCache.Unload();
        }
    }
}
