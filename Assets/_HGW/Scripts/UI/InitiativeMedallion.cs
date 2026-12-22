using HGW.Tactical;
using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    // One shared material per battle. UV0 samples the atlas, vertex RGB carries
    // the local coordinates and two flags, leaving alpha for the CanvasGroup.
    internal sealed class InitiativeMedallion : RawImage
    {
        bool friendly, acting;

        public void Bind(Texture atlas, BattleUnitState unit)
        {
            // Columns are King through Pawn in ChessPiece order, white above black.
            int column=(int)(unit.Piece==ChessPiece.None ? ChessPiece.Pawn : unit.Piece)-1;
            texture=atlas;
            friendly=unit.Team==BattleTeam.Ally;
            uvRect=new Rect(column/6f,friendly?.5f:0,1f/6,.5f);
        }

        public void SetActing(bool value)
        {
            if (acting==value) return;
            acting=value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            base.OnPopulateMesh(vh);
            byte flags=(byte)((friendly?170:0)+(acting?85:0));
            UIVertex v=default;
            for (int i=0;i<4;i++)
            {
                vh.PopulateUIVertex(ref v,i);
                v.color=new Color32((byte)(i>=2 ? 255 : 0),(byte)(i==1 || i==2 ? 255 : 0),flags,255);
                vh.SetUIVertex(v,i);
            }
        }
    }
}
