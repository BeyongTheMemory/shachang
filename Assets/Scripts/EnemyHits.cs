namespace Shachang
{
    internal sealed partial class TroopMesh
    {
        // Resolve at contact. Reinforcements can replace a rider in the same file.
        public Frame Recoil(Battle game,Slot slot,bool follow=false)
        {
            Frame Pick(Frame impact,Frame recovery) => follow ? recovery : impact;
            var unit=game.Enemies[(int)slot];
            var rank=ranks[(int)slot];
            if(rank!=null) {
                // Some units share their ready art across encounters.
                switch(unit.Name) {
                    case "叛军刀兵": return HitArt.RebelBlade;
                    case "吴军刀盾": return HitArt.WuKnife;
                    case "截江盾兵": return HitArt.FordShield;
                    case "伏弩手": return HitArt.FordCrossbow;
                    case "楼船卫": return HitArt.ShipGuard;
                    case "索卫": return HitArt.ChainGuard;
                    case "亲卫": if(game.Yongwang) return HitArt.RoyalGuard; break;
                    case "永王李璘": return HitArt.YongKing;
                    case "火舟校尉": return HitArt.FireCaptain;
                    case "赤泉侯": return HitArt.Chiquan;
                    case "亲卫骑": return Pick(HitArt.RoyalLance,HitArt.LanceBrace);
                    case "左卫骑": case "右卫骑": return HitArt.GuardLance;
                    case "汉精骑": return HitArt.EliteLance;
                    case "汉军追骑": return Pick(HitArt.Pursuer,HitArt.LanceFold);
                    case "汉军轻骑": return HitArt.LightScout;
                    case "东城左骑": case "东城右骑": return HitArt.DongRider;
                    case "汉军左骑": case "汉军右骑": return HitArt.EscortRider;
                    case "汉军弩手": return HitArt.MarshArcher;
                    case "夺舟校尉": return HitArt.FerryOfficer;
                    case "弓骑": return HitArt.ChiefArcher;
                }
                return rank.Hit;
            }

            bool boss=slot==Slot.Boss, center=slot==Slot.Center;
            if(game.WolfPack) return boss ? HitArt.WolfKing : game.TutorialWolf ? HitArt.TutorialWolf : HitArt.Wolf;
            if(game.Boss.IsTiger) return Pick(HitArt.Tiger,HitArt.TigerFold);
            if(game.Boss.IsBear) return HitArt.Bear;
            if(game.ThiefEncounter) return boss ? HitArt.Thief : HitArt.Barricade;
            if(game.Bandits) return boss ? Pick(HitArt.Chief,HitArt.ChiefFold) : HitArt.Bandit;
            if(game.Marauders) return HitArt.Marauder;
            if(game.Routed) return HitArt.Routed;
            if(game.ZhaoTroops) return unit.IsVanguard ? HitArt.Horse : HitArt.Scout;
            if(game.Boss.Name=="廉颇") return boss ? Pick(HitArt.LianPo,HitArt.LianPoFold) : HitArt.FortShield;
            if(game.Bitiguan) return boss ? HitArt.Kobayakawa : center ? HitArt.GoldSamurai : HitArt.Gunner;
            if(game.Tongguan) {
                if(boss) return HitArt.Cui;
                if(!game.Sortie) return center ? HitArt.PassFoot : HitArt.PassLight;
                return center ? HitArt.PassDecoy : slot==Slot.Left ? HitArt.PassAmbush : HitArt.PassTongluo;
            }
            if(game.Tumu) return boss ? HitArt.Yesen : center ? HitArt.TumuGuard : HitArt.TumuRider;
            if(game.Mobei) return boss ? HitArt.SteppeKing : center ? HitArt.MobeiGuard :
                slot==Slot.Left ? Pick(HitArt.SteppeRider,HitArt.SteppeFold) : HitArt.MobeiBow;
            if(center) return HitArt.Infantry;
            if(!boss) return game.LiMu ? Pick(HitArt.LiMuBorder,HitArt.BorderBrace) : game.ZhangHe ? Pick(HitArt.TigerRider,HitArt.TigerBrace) : HitArt.Flank;
            switch(unit.Name) {
                case "赵括": return HitArt.ZhaoKuo;
                case "李牧": return HitArt.LiMu;
                case "张郃": return Pick(HitArt.ZhangHe,HitArt.ZhangHeFold);
                case "徐晃": return HitArt.XuHuang;
                case "金兀术": return Pick(HitArt.Wuzhu,HitArt.WuzhuFold);
                case "吕蒙": return HitArt.LuMeng;
                case "偏将": return HitArt.Deputy;
                case "副将": return HitArt.Vice;
                case "斥候": return HitArt.Scout;
                default: return HitArt.Horse;
            }
        }

        internal bool HasHitFrame(Battle game,Slot slot,Frame frame) =>
            frame.Sheet==Sheet.EnemyHits && (frame.UV==Recoil(game,slot).UV || frame.UV==Recoil(game,slot,true).UV) &&
            bound[(int)Sheet.EnemyHits]?.name==atlas[(int)Sheet.EnemyHits];
    }
}
