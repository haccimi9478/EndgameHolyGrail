using System.Collections.Generic;
using static HGW.Tactical.ChessPiece;

namespace HGW.Tactical
{
    public static class IslandCampaign
    {
        public const int Tower = 10;
        public static readonly string[] Names = {
            "苏醒的教堂","西岸","南岛","码头","西南外岛","海湾","东南岬角","东岸","东北外岛","北部群岛","中心塔"
        };
        public static readonly string[] Topics = {
            "初始召唤","黑车 · 直线追击","黑兵 · 十字围堵","黑象 · 斜线封锁","黑马 · 越子突袭",
            "黑后 · 八向压制","黑王 · 近身反击","黑车 · 群体治疗","黑象 · 群体护盾","黑马 · 近身剑气","黑王 · 王炮与护卫"
        };

        public sealed class Encounter
        {
            public readonly int Stage, Cell;
            public readonly string Id, Title;
            public readonly ChessPiece Focus;
            public readonly string Hint;
            readonly (ChessPiece role, int x, int y)[] formation;
            public readonly int Rounds = 8;
            readonly GridPosition[] cover = System.Array.Empty<GridPosition>();

            internal Encounter(IslandLevel level) : this(level.stage, level.cell, level.id,
                level.title, level.hint, level.units.ConvertAll(u => (u.piece, u.x, u.y)).ToArray())
            {
                Rounds = level.rounds;
                cover = level.cover.ConvertAll(p => new GridPosition(p.x,p.y)).ToArray();
            }

            public IslandLevel ToLevel()
            {
                var level = new IslandLevel { id=Id, title=Title, hint=Hint, stage=Stage, cell=Cell, rounds=Rounds };
                foreach (var (piece,x,y) in formation) level.units.Add(new IslandLevel.Unit(piece,x,y));
                foreach (var p in cover) level.cover.Add(new UnityEngine.Vector2Int(p.X,p.Y));
                return level;
            }

            public Encounter(int stage, int cell, string id, string title, string hint,
                params (ChessPiece role, int x, int y)[] units)
            {
                Stage=stage;
                Cell=cell;
                Id=id;
                Title=title;
                Hint=hint;
                formation=units;
                Focus=units[0].role;
            }

            // The first piece is the lesson focus. Initiative determines who acts first.
            public void Deploy(TacticalBattleState battle)
            {
                for (int i=0;i<formation.Length;i++)
                {
                    var (role,x,y)=formation[i];
                    var (name,hp,attack,reach,move)=role switch {
                        Pawn=>("黑潮步卒",56,14,1,1),
                        Bishop=>("暮色术士",72,17,3,2),
                        Knight=>("夜巡骑士",84,19,2,2),
                        Queen=>("潮汐女王",116,22,2,2),
                        King=>("黑冠领主",144,26,1,1),
                        _=>("赤甲守卫",94,20,1,2)
                    };
                    string id=Id+"_"+i;
                    if (Stage==1)
                    {
                        id=TacticalBattleState.GuardId;
                        hp=160;
                        attack=24;
                    }
                    else
                    {
                        // Solo teaching encounters must survive an opening burst.
                        hp+=Stage*10 + (formation.Length==1 ? 64 : 0);
                        attack+=Stage*2 + (formation.Length==1 ? 5 : 0);
                    }
                    if (i==0 && Stage>=7)
                    {
                        name=Stage==7?"祈愈守卫":Stage==8?"结界术士":"剑气骑士";
                        hp+=28;
                    }
                    battle.AddUnit(new BattleUnitState(id,name,BattleTeam.Enemy,new GridPosition(x,y),
                        hp,attack,reach,move,piece:role,ability:i==0 ? Stage switch {
                            7=>EnemyAbility.Heal,8=>EnemyAbility.Ward,9=>EnemyAbility.Burst,
                            _=>EnemyAbility.None
                        } : EnemyAbility.None));
                }
                foreach (var p in cover) battle.AddCover(p);
            }
        }

        public static readonly IReadOnlyList<Encounter> Battles = new Encounter[] {
            new Encounter(1,134,"Combat_1","赤甲守卫","黑车横竖走两格，只打十字邻格。\n避开它的落点四周，从侧面反击。",(Rook,6,4)),
            new Encounter(2,167,"Combat_2","黑潮步卒","黑兵只走一格，也只打十字邻格。\n它能先走再打，别被黑兵包围。",(Pawn,3,4),(Pawn,5,2),(Pawn,5,6)),
            new Encounter(3,204,"Combat_5","交错斜线","黑象斜走两格，沿斜线打三格。\n两象各守一色，先清掉其中一只。",(Bishop,4,1),(Bishop,6,6)),
            new Encounter(3,220,"Pier","暮色哨塔","黑象无法换格色。横移一格换色，\n让黑兵挡住它的斜线。",(Bishop,5,4),(Pawn,4,3),(Pawn,3,6)),
            new Encounter(4,436,"Combat_3","夜巡骑士","黑马走日字，也打日字，能越子。\n看它跳完的位置，再避开日字格。",(Knight,5,4)),
            new Encounter(4,446,"Reef","越阵奇袭","黑马会跳过前排，贴身反而打不到。\n注意两匹黑马的日字格能否交叠。",(Knight,3,5),(Pawn,3,3),(Knight,6,1)),
            new Encounter(5,232,"Bay","潮汐女王","黑后横竖斜都能走两格、打两格。\n它不能穿子，留意移动后的射线。",(Queen,5,4)),
            new Encounter(5,246,"Inlet","女王近卫","黑后兼有车与象的攻击方向。\n让前排挡住射线，再绕侧翼进攻。",(Queen,6,5),(Rook,4,3),(Bishop,5,1)),
            new Encounter(6,293,"Combat_4","黑冠领主","黑王八方向走一格，打周围八格。\n它能走后再打，在两格外消耗它。",(King,3,4),(Pawn,5,2)),
            new Encounter(6,290,"Cape","王之扈从","黑王连斜邻格也能打。拉开距离，\n先解决能远程支援它的黑象。",(King,4,3),(Bishop,6,2)),
            new Encounter(7,258,"East","祈愈守卫","祈愈黑车每行动两次为全队回血。\n集中攻击，抢在治疗前击倒一枚。",(Rook,5,4),(Pawn,3,2)),
            new Encounter(7,271,"Cliff","不息防线","黑车还活着就会反复治疗。\n优先击倒它，提防黑马绕后。",(Rook,5,2),(Bishop,4,1),(Pawn,5,5),(Knight,5,6)),
            new Encounter(8,345,"Shoal","结界术士","黑象首次行动加盾，之后隔次触发。\n尽早除掉它，阻止护盾继续叠加。",(Bishop,4,1),(Knight,6,4),(Pawn,4,6)),
            new Encounter(8,329,"Strait","叠盾阵列","护盾会保留，击倒黑象只阻止新盾。\n集中破盾，别把伤害分散给全队。",(Bishop,5,4),(Rook,5,2),(Pawn,3,5),(Knight,6,6)),
            new Encounter(9,402,"North","剑气骑士","黑马起跳前先释放剑气。\n横竖步数之和不超过两格就会受伤。",(Knight,3,4),(Bishop,6,3),(Rook,5,1)),
            new Encounter(9,396,"Fjord","北境剑阵","先离开黑马身边的剑气范围，\n再检查它跳跃后的日字攻击。",(Knight,3,3),(Queen,6,5),(Pawn,4,5),(Bishop,5,2))
        };

        public static Encounter Find(string id)
        {
            foreach (var group in Battles) if (group.Id==id) return group;
            return null;
        }
    }
}
