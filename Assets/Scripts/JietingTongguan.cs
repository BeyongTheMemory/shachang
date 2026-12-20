using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        Texture2D tongguanSheet => PixelSheet("Tongguan");
        Texture2D tongguanField => PixelSheet("TongguanField");
        Texture2D tongguanTrench => PixelSheet("TongguanTrench");
        bool passHistory;
        static readonly string[] PassTitles={"长安无恙","灵宝破伏","全师而还"};
        static readonly string[] PassGoals={"守住潼关","在灵宝击败崔乾祐","架好三桥，鸣金归关"};
        static int PassResult(Battle fight) => fight.GuardingPass?0:fight.Withdrew?2:1;
        string PassTitle => game.State==Phase.Held ? PassTitles[PassResult(game)] : "潼关失守";
        string PassEnding => game.State!=Phase.Held ? "关上又擂了一遍鼓。关外无人应声。" :
            game.Withdrew ? "最后一骑过桥，老军侯才把木板抽走。\n保留军功、牌库与物品，本战无选牌。" :
            game.GuardingPass ? "贼营拔栅东去。长安城里照常打了五更。" :
            "河北捷报送到时，哥舒翰正在帐前数归来的旗。";

        void PassReport(float y,float h,string line)
        {
            string copy=passHistory ? "唐军在灵宝遇伏，败退时受阻于三堑。\n据《资治通鉴》，入关者仅八千余人。" : line;
            if(!passHistory && campaign.CardRewards.Count>0)
                copy+=game.Sortie ? "\n获得哥舒军刀，首次破敌前排得粮草和防御。" : campaign.Reward>0?"\n斩将 · 军功 +50":"";
            Text(Left,y,Span-84,h,copy,22,Paper,true);
            if(Button(Left+Span-80,y+(h-56)/2,80,56,passHistory?"战报":"史实",false,!Replaying))
                passHistory=!passHistory;
        }

        // Source bounds in the 1254 square sheet, below the three mounted attack poses.
        static readonly Rect[] PassCuts={
            new Rect(0,487,425,323),new Rect(440,437,370,375),new Rect(900,440,340,380),
            new Rect(423,818,408,430),new Rect(887,833,350,416)
        };
        void TrenchIcon(Rect cell)
        {
            GUI.DrawTexture(cell,tongguanTrench,ScaleMode.ScaleToFit);
        }

        void TongguanIcon(Rect cell,int id)
        {
            var src=PassCuts[id];
            float scale=Mathf.Min(cell.width/src.width,cell.height/src.height);
            var dst=new Rect(0,0,src.width*scale,src.height*scale);
            dst.center=cell.center;
            GUI.DrawTextureWithTexCoords(dst,tongguanSheet,new Rect(src.x/1254,1-src.yMax/1254,src.width/1254,src.height/1254));
        }
        void TongguanScene(float y,float h)
        {
            GUI.DrawTextureWithTexCoords(new Rect(0,y,720,h),tongguanField,new Rect(0,1-h/720,1,h/720));
            Box(0,y,720,h,new Color(.12f,.06f,.1f,.18f));
            TongguanIcon(new Rect(36,y+h*.07f,315,h*.91f),3);
            TongguanIcon(new Rect(426,y+h*.22f,232,h*.75f),4);
        }
        void DrawTongguanOrder(float top,float space)
        {
            Text(20,top+110,680,134,"中使「陕郡贼兵不足四千，速出潼关！」\n哥舒翰「若当真兵少，岂肯教咱们看见？」\n老军侯「小将军，关外的桥板……还收么？」",26,Paper,true);
            float y=top+266;
            if(Button(48,y,624,86,"请留关坚守",true,!Replaying)) campaign.Decide(1);
            Text(16,y+88,688,62,"三险占满召唤栏，各挡一击。坚守六轮或击败敌将。",24,Paper,true);
            y+=(space-266)*.49f;
            if(Button(48,y,624,86,"请领兵出关",false,!Replaying)) campaign.Decide(2);
            Text(16,y+88,688,62,"距离 +3，起手获得架桥。击败敌将或鸣金归关。",24,Paper,true);
            Box(36,MapBottom,648,2,Rule);
            Text(12,MapBottom,696,MapFooter,"河北急报 · 郭子仪、李光弼大破史思明。\n贼归范阳之路又断了！",25,Jade,true);
        }

        void DrawTrenches(float top)
        {
            for(int i=Battle.FormationSize-game.Trenches;i<Battle.FormationSize;i++) {
                var p=field.SquadPosition(i);
                var r=new Rect(p.x-88,top+p.y-134,176,96);
                TrenchIcon(r);
                if(Active && Click(r)) Notify("防御后仍有伤害时，破一险挡住余伤");
            }
        }

        int DraggedGuard()
        {
            if(!FieldDrag || kitSource || sourceIndex<0 || sourceIndex>=game.Hand.Count || !Arena.Contains(aimPoint)) return 0;
            switch(game.Hand[sourceIndex]) {
                case Card.ShieldSpikes: return game.SpikeGuard;
                case Card.SideBySide: return game.SideBySideGuard;
                case Card.BloodShield: return game.BloodShieldGuard+(game.GuardLocked?0:game.GuardPerLife*Mathf.Min(game.Health,game.Scale));
                case Card.BurnBlood: case Card.BitterRuse:
                    return game.GuardLocked ? 0 : game.GuardPerLife*Mathf.Min(game.Health,game.LifeCost(game.Hand[sourceIndex]));
                case Card.BackToWater: return game.BackToWaterGuard;
                case Card.ReadMoves: case Card.Parry: case Card.ShieldGuard: return game.ShieldGuardValue;
                case Card.BowGuard: case Card.SwordGuard: case Card.Guard: return game.GuardValue;
                case Card.MountedGuard: return game.MountedGuardValue;
                case Card.RestHorse: return game.CavalryDefense(3);
                case Card.RegimentalRest: return game.CavalryDefense(game.CavalryCount);
                case Card.LoneGuard: return game.CavalryDefense(game.Lone ? 5 : 2);
                case Card.RangeGuard: return game.RangeGuardValue;
                case Card.CavalryCover: return game.CoverGuard;
                case Card.ReinIn: return game.ReinGuard;
                case Card.ReformRanks: return game.ReformGuard;
                case Card.Stronghold: return game.StrongholdGuard;
                default: return 0;
            }
        }

        string PursuitWarning()
        {
            string label="追入隘道";
            foreach(var unit in game.Enemies) {
                if(!unit.Alive || unit.Doubt || unit.Slot==Slot.Boss || unit.Slot==Slot.Center) continue;
                int n=unit.Slot==Slot.Left ? 4 : 5;
                int damage=unit.Status.Modify(game.AttackAtMorale(game.Points(n),unit.Morale),game.Status);
                label+=(unit.Slot==Slot.Left?" · 落石 ":" · 绕后 ")+damage;
            }
            return label=="追入隘道" ? "两翼已无伏兵" : label;
        }
    }
}
