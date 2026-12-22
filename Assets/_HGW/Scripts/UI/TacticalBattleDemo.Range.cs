using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HGW.ChallengeUI
{
    public sealed partial class TacticalBattleDemo
    {
        // Batch every legal cell into one mesh. The shader animates it between board refreshes.
        Mesh motes;
        Material moteInk;
        readonly List<Vector3> centres=new();
        readonly List<Vector2> corners=new();
        readonly List<int> indices=new();
        const int Glints=9;

        void ClearMotes()
        {
            if (motes) motes.Clear();
            centres.Clear();
        }

        void AddMotes(Vector3 origin)
        {
            for (int i=0;i<Glints;i++)
            {
                int k=centres.Count;
                // The board is flat, so the shader can use y for the glint index.
                var seed=new Vector3(origin.x,i,origin.z);
                for (int j=0;j<4;j++) centres.Add(seed);
                if (k<corners.Count) continue;
                corners.Add(new Vector2(-1,-1));
                corners.Add(new Vector2(-1,1));
                corners.Add(new Vector2(1,1));
                corners.Add(new Vector2(1,-1));
                indices.Add(k); indices.Add(k+1); indices.Add(k+2);
                indices.Add(k); indices.Add(k+2); indices.Add(k+3);
            }
        }

        void DrawMotes()
        {
            if (centres.Count==0) return;
            if (!motes)
            {
                var cloud=new GameObject("Target glints",typeof(MeshFilter),typeof(MeshRenderer));
                cloud.transform.SetParent(arenaRoot.transform,false);
                motes=new Mesh {name="Target glints"};
                motes.MarkDynamic();
                cloud.GetComponent<MeshFilter>().sharedMesh=motes;
                var renderer=cloud.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                moteInk=new Material(Resources.Load<Shader>("Chess/RangeMotes"));
                renderer.sharedMaterial=moteInk;
            }
            motes.SetVertices(centres);
            motes.SetUVs(0,corners,0,centres.Count);
            motes.SetTriangles(indices,0,centres.Count/4*6,0,false);
            motes.bounds=new Bounds(Vector3.up*.5f,new Vector3(10,2,10));
        }

        void DisposeMotes()
        {
            if (motes) Destroy(motes);
            if (moteInk) Destroy(moteInk);
            motes=null;
            moteInk=null;
            centres.Clear();
        }
    }
}
