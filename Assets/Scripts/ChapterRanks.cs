using UnityEngine;

namespace Shachang
{
    internal sealed partial class TroopMesh
    {
        // Wild animals and outlaws never appear in a chapter formation. Reuse
        // those two samplers, including when a replacement wing enters later.
        sealed class RankArt
        {
            public readonly string Atlas;
            public readonly Frame[] Poses;
            public readonly Frame Hit;
            public RankArt(string atlas,Frame hit,params Frame[] poses) { Atlas=atlas; Hit=hit; Poses=poses; }
        }

        readonly RankArt[] ranks=new RankArt[4];

        void SetChapterRanks(Battle game)
        {
            void Assign(RankArt center,RankArt wing=null,RankArt boss=null,RankArt right=null)
            {
                ranks[(int)Slot.Center]=center;
                ranks[(int)Slot.Left]=wing ?? center;
                ranks[(int)Slot.Right]=right ?? wing ?? center;
                ranks[(int)Slot.Boss]=boss;
            }

            var encounter=game.Special;
            if(game.Rebels) {
                // The short blade, red headband and round shield have no faction insignia.
                var leader=game.RebelLeader==Rebel.Drummer ? rebelDrum : game.RebelLeader==Rebel.Breaker ?
                    rebelMace : game.RebelLeader==Rebel.Brute ? rebelHammer : rebelGuard;
                Assign(leader,zhaoScout,leader);
            }
            else if(game.Yiling) Assign(wuBlockade,wuSpear,luXun,wuArcher);
            else if(game.Yongwang) Assign(sailor,navy,wuCaptain,riverArcher);
            else if(game.Wujiang) Assign(riverLance,game.PursuersHere?riverLance:riverScout,riverGeneral);
            else switch(encounter) {
                case Encounter.WuChase: Assign(wuPursuit); break;
                case Encounter.Torch: Assign(wuTorch); break;
                case Encounter.Overseer: Assign(wuPursuit,wuSpear,wuOverseer,wuArcher); break;
                case Encounter.FordAmbush: Assign(wuBlockade,wuArcher,wuAmbusher); break;
                case Encounter.RiverPatrol: Assign(navy,riverArcher); break;
                case Encounter.RiverChain: Assign(boatman,riverArcher); break;
                case Encounter.FireShip: Assign(boatman,riverArcher,wuCaptain); break;
                case Encounter.FerryScout: Assign(riverLance,riverScout); break;
                case Encounter.MarshRiders: Assign(riverBow,riverScout,null,riverBow); break;
                case Encounter.Dongcheng: Assign(riverLance,riverScout,riverGeneral); break;
                case Encounter.None: Assign(null); break;
                case Encounter.ZhaoScout: Assign(zhaoScout); break;
                case Encounter.ZhaoCharge: Assign(zhaoCharge); break;
                case Encounter.Rampart: Assign(rampart,zhaoBow,warden); break;
                case Encounter.Border: Assign(border); break;
                case Encounter.ZhaoAmbush: Assign(zhaoAmbush); break;
                case Encounter.Yanmen: Assign(frontier,yanmen,yanmenChief); break;
                case Encounter.Nomad: Assign(nomad); break;
                case Encounter.HorseBow: Assign(horseBow); break;
                case Encounter.Chieftain: Assign(bodyguard,outrider,chieftain,horseBow); break;
                case Encounter.Cao: Assign(caoVanguard); break;
                case Encounter.Navy: Assign(navy); break;
                case Encounter.Reinforcements: Assign(caoShield,caoPike,caoCaptain); break;
                case Encounter.Disguise: Assign(boatman,sailor,wuCaptain); break;
                case Encounter.WeiScout: Assign(weiScout); break;
                case Encounter.Supplies: Assign(supplies); break;
                case Encounter.Tigers: Assign(weiShield,tigerGuard,weiCaptain); break;
                case Encounter.Decoy: Assign(decoy); break;
                case Encounter.Mountain: Assign(mountain); break;
                case Encounter.Yan: Assign(yanDecoy,yanRider,yanChief); break;
                case Encounter.Jin: Assign(jinRider); break;
                case Encounter.Archers: Assign(jurchen); break;
                case Encounter.Armor: Assign(pagoda,hookRider,jinChief); break;
                case Encounter.Oirat: Assign(oirat); break;
                case Encounter.Raiders: Assign(raider); break;
                case Encounter.Siege: Assign(skirmisher,hunter,oiratChief); break;
                case Encounter.Spears: Assign(ashigaru); break;
                case Encounter.Guns: Assign(matchlock); break;
                case Encounter.Samurai: Assign(retainer,redGunner,daimyo); break;
                default: throw new System.ArgumentOutOfRangeException(nameof(encounter));
            }

            string primary=null,secondary=null;
            foreach(var rank in ranks) {
                if(rank==null) continue;
                if(rank.Poses[0].Sheet==Sheet.QWild) primary=rank.Atlas;
                else secondary=rank.Atlas;
            }
            atlas[(int)Sheet.QWild]=primary ?? "QWild";
            atlas[(int)Sheet.QOutlaws]=secondary ?? "QOutlaws";
        }

        public Frame ChapterFrame(Slot slot,int pose) => ranks[(int)slot].Poses[pose];

        internal bool HasChapterFrame(Battle game,Slot slot,Frame frame)
        {
            var rank=ranks[(int)slot];
            if(rank!=null && frame.Sheet==Sheet.EnemyHits)
                return HasHitFrame(game,slot,frame);
            if(rank==null || material.GetTexture("_"+frame.Sheet)?.name!=rank.Atlas) return false;
            foreach(var pose in rank.Poses)
                if(pose.Sheet==frame.Sheet && pose.UV==frame.UV) return true;
            return false;
        }
    }
}
