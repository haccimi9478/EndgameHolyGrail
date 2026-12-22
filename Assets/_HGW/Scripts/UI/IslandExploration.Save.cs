using HGW.Challenge;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HGW.ChallengeUI
{
    public sealed partial class IslandExploration
    {
        // A one-shot handoff. Opening GameBoard directly or running an editor trial
        // must never replace a player's expedition.
        static ExpeditionStore requestedStore;
        static ExpeditionSave requestedSave;
        ExpeditionStore store;
        readonly HashSet<string> completed = new HashSet<string>();
        DateTime lastSave;
        internal bool SaveFailed { get; private set; }
        internal string SaveStatus => store==null ? "调试模式，本次探索不写入存档" :
            SaveFailed ? "存档写入失败，退出可能丢失进度" :
            fighting && !victorySaved ? "已保存开战前的进度，继续时将重新挑战" :
            $"远征已自动保存    /    {lastSave:HH:mm:ss}";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRequest() => BeginExpedition(null,null);

        internal static void BeginExpedition(ExpeditionStore slot, ExpeditionSave snapshot)
        {
            requestedStore=slot;
            requestedSave=snapshot;
        }

        void LoadExpedition()
        {
            store=requestedStore;
            var data=requestedSave;
            ResetRequest();
#if UNITY_EDITOR
            if(UnityEditor.SessionState.GetString(TrialKey,"").Length>0) { store=null; return; }
#endif
            if(store==null || data==null) return;
            if(!data.TryRestore(out var previous))
                throw new InvalidOperationException("远征存档未通过校验");
            run=previous;
            completed.UnionWith(data.completed);
            pendingHex=data.pendingHex;
            if(pendingHex!=0) hexLoot="已结算奖励  ·  请选择强化";
            previewCannon=run.Kit.StartInCannon;
            if(data.cell<grid.cells.Length && grid.cells[data.cell].stage==data.region)
                current=data.cell;
            lastSave=new DateTime(data.savedUtc,DateTimeKind.Utc).ToLocalTime();
        }

        void BeginSaving()
        {
            if(store==null) return;
            if(pendingHex!=0) OpenPage(4);
            if(lastSave==default || store.Recovered) Checkpoint();
        }

        bool victorySaved;
        internal void Checkpoint()
        {
            if(fighting) return;
            victorySaved=false;
            WriteCheckpoint();
        }

        void WriteCheckpoint()
        {
            if(store==null || grid==null) return;
            victorySaved=fighting;
            var data=ExpeditionSave.Capture(run,current,grid.cells[current].stage,completed,pendingHex);
            SaveFailed=!store.Save(data);
            if(SaveFailed) Notify("自动存档失败，请检查磁盘空间和权限");
            else lastSave=DateTime.Now;
        }

        internal void RetrySave()
        {
            if(SaveFailed && (!fighting || victorySaved)) WriteCheckpoint();
        }

        void OnApplicationQuit() => RetrySave();
    }
}
