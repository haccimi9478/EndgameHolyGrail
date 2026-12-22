using System;

namespace HGW.Tactical
{
    public readonly struct SkillImpact
    {
        public readonly int First, FirstPierce, Second, SecondPierce;
        public int Total => First+Second;
        internal SkillImpact(int first,int pierce=0,int second=0,int secondPierce=0)
        {
            First=first; FirstPierce=pierce;
            Second=second; SecondPierce=secondPierce;
        }

        // One hit stops at a health bar boundary. Only a second hit can reach the next bar.
        internal static int Hit(int power,int pierce,int reduction,int maxHealth,
            ref int health,ref int bars,ref int shield)
        {
            if(health<=0) return 0;
            int incoming=Math.Max(0,power-Math.Max(0,reduction-pierce));
            int absorbed=Math.Min(shield,incoming);
            shield-=absorbed;
            int loss=Math.Min(health,incoming-absorbed);
            health-=loss;
            if(health==0 && bars>1) { bars--; health=maxHealth; }
            return loss;
        }

        internal int Forecast(BattleUnitState target,int reduction,out int absorbed)
        {
            int hp=target.Health,bars=target.HealthBars,shield=target.Shield;
            int loss=Hit(First,FirstPierce,reduction,target.MaxHealth,ref hp,ref bars,ref shield);
            if(Second>0) loss+=Hit(Second,SecondPierce,reduction,target.MaxHealth,ref hp,ref bars,ref shield);
            absorbed=target.Shield-shield;
            return loss;
        }
    }

    public sealed partial class TacticalBattleState
    {
        static int SkillPierce(BattleSkillDefinition card) => card.Id switch
        {
            "rook_arrow"=>20, "hex_thorn"=>int.MaxValue, _=>0
        };

        // With no aim, show the current pre-mitigation value, excluding path-dependent bonuses.
        public SkillImpact SkillPower(int slot,GridPosition? aim=null)
        {
            var card=skills[slot].Definition;
            int print=CouncilCards.Print(card);
            if(card.Id==FormationCards.Passive)
                return new SkillImpact(FindUnitById(card.OwnerId)?.Attack ?? card.Damage);
            if(print==0 || card.Damage==0) return new SkillImpact(card.Damage,SkillPierce(card));
            bool gate=aim.HasValue && Through(councillor.Position,aim.Value);
            int extra=ExtraDamage(Cannon,gate,Charged);
            if(print!=13) return new SkillImpact(card.Damage+extra,Pierce(Cannon,Charged));
            // Transform consumes charge and the outgoing stance's prime, leaving the other prime intact.
            return new SkillImpact(Point+extra,Pierce(Cannon,Charged),
                2*Point+ExtraDamage(!Cannon,gate,false),Pierce(!Cannon,false));
        }

        // Call once for each victim returned by SkillFootprint. Splash uses the projectile path,
        // while a piercing line may reach some units before passing through the gate.
        public int PreviewHealthLoss(int slot,GridPosition aim,BattleUnitState target,out int absorbed)
        {
            var path=CouncilCards.Print(skills[slot].Definition)==11 ? target.Position : aim;
            int reduction=target.IsBoss ? LinkedReduction(target) : target.DamageReduction;
            return SkillPower(slot,path).Forecast(target,reduction,out absorbed);
        }
    }
}
