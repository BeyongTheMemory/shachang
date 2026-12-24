using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        // These seven chapters share the same hand-opened scroll. The other five
        // introduce the player in their existing opening scene or council.
        bool briefingOpen;
        sealed class Briefing
        {
            internal readonly string Title,Place,Role,First,Reply,Last,Action;
            internal readonly int Art;
            internal Briefing(string title,string place,int art,string role,string first,string reply,string last,string action)
            {
                Title=title; Place=place; Art=art; Role=role;
                First=first; Reply=reply; Last=last; Action=action;
            }
        }

        static readonly Briefing yianBrief=new Briefing("故人对饮","宜安  ·  秦军营帐",35,
            "你是桓齮的老部下。上回在赵地，你背他出了重围。\n今夜，他抱着一坛酒，掀开了你的帐帘。",
            "桓齮「{玩家}，上回欠你的命，\n今儿个连本带利，都在这儿了。」",
            "你「一条命就值这一坛酒？」",
            "桓齮「那就再欠你一条！」\n他斟满两只酒碗。帐外，探马已到了辕门。",
            "碰碗  ·  去听军报");
        static readonly Briefing mobeiBrief=new Briefing("长安赌约","漠北  ·  汉军马场",24,
            "你是霍去病麾下的骑将。还在长安时，\n你们常趁校场无人，偷偷比一场脚力。",
            "霍去病「{玩家}，长安校场，你赢过我三回。\n最后那回，赢了多少？」",
            "你「半个马身。怎么，还惦记着？」",
            "霍去病「今日再比一场。瞧见北边没有？\n这回，看谁先到狼居胥山。」",
            "上马  ·  一言为定");
        static readonly Briefing xiangfanBrief=new Briefing("荆州托印","荆州  ·  江陵城头",3,
            "你是随关羽镇守荆州多年的副将。\n大军明日北上，他把江防图和将印留在了你案上。",
            "关羽「樊城若催得紧，某也许要向你借兵。」",
            "你「若江上有变，末将敢驳回将军的调令么？」",
            "关羽「敢，某才把印交给你。\n魏军在前，东吴在后。{玩家}，\n某的身后，便交给你了。」",
            "接印  ·  巡视江防");
        static readonly Briefing northBrief=new Briefing("故乡何在","岳家军  ·  北伐途中",8,
            "你在岳飞帐下领兵十年。离乡那日，你答应母亲，\n等大军打回来，就替她把家书带给舅父。",
            "岳飞「{玩家}，这封信上的地名，\n怎么和图上这座城一样？」",
            "你「那是末将的家。信在怀里揣了十年了。」",
            "岳飞把舆图往北又展了一寸。\n「当年说好了，到城门口，放你一天假。\n我还记得。」",
            "收好家书  ·  北上");
        static readonly Briefing passBrief=new Briefing("关上长安","潼关  ·  夜巡",5,
            "你是哥舒翰麾下的守关将领。关外三道壕沟，\n哪处架桥、哪处撤军，都由你和老军侯经手。",
            "哥舒翰「{玩家}，听见没有？」\n夜风吹过城楼。老军侯停下了手里的木锤。",
            "你「是更鼓。长安城里，这会儿也该打更了。」",
            "哥舒翰「只要这座关还在，\n他们便能睡个安稳觉。」",
            "随老军侯巡关");
        static readonly Briefing tumuBrief=new Briefing("老将授旗","土木堡  ·  明军大营",10,
            "你从张辅帐下的小卒做起，如今领着营中\n最后一支还能驰援各处的骑兵。老将唤你近前。",
            "张辅「还记得你头一回上阵，走散了，\n怎么找回来的？」",
            "你「隔着半里地，瞧见了您这面旧旗。」",
            "张辅「今日换你举着。{玩家}，\n跑慢些，叫掉队的弟兄也看得见。」",
            "接旗  ·  收拢散兵");
        static readonly Briefing bitiBrief=new Briefing("替我记着","碧蹄馆  ·  前锋营",11,
            "你是李如松帐下的先锋。跟了你多年的亲兵\n李有声蹲在马旁，把鞍带又紧了紧。",
            "李有声「将军，我娘来信了。\n说是给我说了门亲事。」",
            "你「等回去了，我给你做主婚人。」",
            "李有声「您可得替我记着。」\n他把信折好，塞进贴身的衣襟里。\n岭上传来点名的声音。",
            "带李有声归队");

        Briefing OpeningBrief => campaign.Yian?yianBrief:campaign.Mobei?mobeiBrief:
            campaign.Xiangfan?xiangfanBrief:campaign.NorthernExpedition?northBrief:
            campaign.Tongguan?passBrief:campaign.Tumu?tumuBrief:campaign.Bitiguan?bitiBrief:null;

        void DrawBriefing()
        {
            var page=OpeningBrief;
            Box(0,MapTop,Width,height-MapTop,Ink);
            float y=(MapTop+MapBottom-986)/2;
            Text(0,y,Width,76,page.Title,44,Gold,true,true);
            Text(0,y+76,Width,50,page.Place,26,Jade,true);
            BookArt(new Rect(36,y+146,648,410),page.Art);
            Lines(40,y+575,640,102,page.Role,27,Paper,true);
            Box(58,y+693,604,2,Rule);
            Lines(48,y+705,624,88,page.First,27,Gold);
            Lines(48,y+795,624,67,page.Reply,27,Paper);
            Lines(48,y+864,624,116,page.Last,27,Gold);
            if(Button(48,MapBottom+35,624,94,page.Action,true)) FinishRouteStory();
        }

        const string RecallOrder="岳飞「再走两日，便是你的故乡。」\n他将催归的金牌放在图上。「还走么？」";

        // Read the resolved order in the same room. No new actions or RNG draws.
        internal string OrderReply
        {
            get {
                switch(campaign.Decision) {
                    case XiangfanEvent.Garrison: return campaign.DispatchChoice==1?
                        "关羽回书「援兵已到。江上若有动静，\n即刻燃烽，某自樊城回援。」":
                        "关羽回书「好。某说过，江防由你做主。」";
                    case XiangfanEvent.Commanders: return campaign.DispatchChoice==1?
                        "糜芳把兵符放在案上。\n「好。你我共事这些年，就到今日了。」":
                        "糜芳「你肯信我，今夜我亲自押粮。」";
                    case XiangfanEvent.Reinforcements: return campaign.DispatchChoice==1?
                        "你「告诉刘封，关将军还在等。\n请他连夜发兵。」": "你「让刘封守好上庸。关将军那里，我去。」";
                }
                if(campaign.Council) return campaign.SupportedMaSu==true?
                    "马谡「知我者，还是你。街亭见！」":
                    "马谡「连你也觉得，我只能在帐中谈兵？」";
                if(campaign.Jieting) {
                    switch(campaign.Relief) {
                        case 1: return "王平「水囊我来背。你叫弟兄们省着喝。」";
                        case 2: return "王平「山腰火起，你我前后夹击！」";
                        case 3: return "王平「车辙我来掩。你带人走小道。」";
                        case 4: return "王平「兵书交给我。山下见。」";
                    }
                    return campaign.Summit==true?"马谡「你守山口，我去扎营。」":"王平「水井就在城里。我去守井。」";
                }
                if(campaign.NorthernExpedition) return campaign.Obeyed==true?
                    "你从马上回望，已经能看见故乡的山了。\n岳飞始终没有催你。":
                    campaign.Deadline?"岳飞「争来四日。你收好家书，我去点兵。」":"岳飞「传令，全军北上。那日的假，照准。」";
                if(campaign.Yian) return campaign.Order==YianOrder.GuardCamp?"桓齮「酒给我留一半。我一定回来。」":
                    campaign.Order==YianOrder.Unite?"桓齮「好，听你一回。咱俩还并肩打。」":"桓齮「这回若再遇伏，换我背你。」";
                if(campaign.Mobei) return campaign.MarchOrder==MobeiOrder.Vanguard?"霍去病「让你先走半个马身！」":
                    campaign.MarchOrder==MobeiOrder.March?"霍去病「好，并辔。山脚下再分高低！」":"霍去病「粮车交给你。前头我给你留马。」";
                if(campaign.Tongguan) return campaign.HoldPass==true?"老军侯「桥板收了。今夜我陪您守关。」":"老军侯「桥板都在。回来时，认准我的灯。」";
                if(campaign.Tumu) return campaign.RescueOrder==TumuOrder.Emperor?"张辅「你去接驾。把旗举高，叫御营看清。」":
                    campaign.RescueOrder==TumuOrder.Army?"张辅「你举旗，我断后。三营一个也别落下。」":"张辅「你先送天子出围。我在旗下等你。」";
                if(campaign.Bitiguan) return campaign.Advance==BitiOrder.Cavalry?"李有声「将军，我替您开路！」":
                    campaign.Advance==BitiOrder.Infantry?"李有声「步军到了。我就跟在您身边。」":"李有声「我去搭把手，把炮车推上来！」";
                return null;
            }
        }

        // A third boss can lead straight to the final battle with no card offer.
        // Continue archives a claimed reward, so it must never open a second report.
        internal bool FinalRoomReport => !Replaying && campaign?.FinalReady==true &&
            game?.State==Phase.Held && !game.Yiling && !game.Yongwang &&
            (campaign.Past.Count==0 || campaign.Past[campaign.Past.Count-1].act!=campaign.Act);

        string YianReport()
        {
            bool whistle=campaign.Owns(Treasure.RavenWhistle);
            string words=!game.HuanSurvived?"桓齮战死。你回到帐中，案上还摆着两只酒碗。":
                whistle?"桓齮抛来鸦哨。「娘的，又欠你一条。撑不住就吹！」":"桓齮「娘的，又欠你一条。下回我请酒。」";
            string loot=game.HuanSurvived?(whistle?"获得黑鸦哨":"未带走黑鸦哨"):"";
            if(campaign.EarnsMountedArchery) loot+=(loot==""?"":" · ")+"「骑射」已入牌库";
            if(campaign.Reward>0) loot="军功 +"+campaign.Reward+(loot==""?"":" · "+loot);
            return words+(loot==""?"":"\n"+loot);
        }

        string StreetReport => game.HeldSummit?
            "马谡接过水囊。「若无你在，我如何下得山来？」"+
                (campaign.SummitLosses==null?"":"\n"+campaign.SummitLosses):
            game.CutOff?"马谡「张郃真退了？」\n你「是。幼常，下山喝水去。」":
            "诸葛亮「街亭守住了。幸而当日，你肯直言。」";

        string BitiRollCall => game.LiSaved && LiveCampaign && journal.bitiOrders==7?
            "李有声接过名册。「将军，这回我来点名。」\n他压低声音。「主婚的事，您还记着吧？」":
            game.LiSaved?
            "军吏「李有声！」  白马后传来一声「到！」\n「将军，主婚的事，您还记着吧？」":
            "军吏又念了一遍李有声的名字。无人应声。\n你摸到鞍带上，他今早打的那个结。";

        string NorthReport => game.TimedRetreat?"岳飞替你把信收好。「留着，下回亲手送。」\n"+campaign.EventText:
            (game.LimitedMarch?$"第 {game.Round} 轮破敌。":"金兀术败退。")+"岳飞把缰绳递给你。\n「去吧。今日，准你回家。」";

        const string BeyondSummit="传令骑牵来一匹备好的马。\n「将军，骠骑在更北的地方等您。」";

        internal string ChapterDefeat
        {
            get {
                if(campaign==null || game?.State!=Phase.Overrun || game.FinalBoss) return null;
                if(campaign.Yian) return game.LiMu && !game.HuanSurvived?"案上还摆着两只酒碗。\n这一回，谁也没能回来。":"桓齮把酒斟满，坐到了天亮。\n「欠你的这条命，叫我还给谁？」";
                if(campaign.Mobei) return "霍去病勒住马，回头望着来路。\n「说好了要比到最后的……」";
                if(campaign.Xiangfan) return campaign.Current==Room.Boss?"麦城外，关羽向南望了许久。\n「荆州……可还有消息？」":"关羽拆开江陵军报。\n这一次，落款处换了一个名字。";
                if(campaign.Jieting) return campaign.Summit==true?"马谡跪在丞相帐前。\n「上山，是谡一人的主意。与他无关。」":"诸葛亮点到你的名字。\n马谡起身，替你应了一声。";
                if(campaign.NorthernExpedition) return "岳飞从你的怀里取出那封家书。\n「这封信，我替你送。」";
                if(campaign.Tongguan) return "老军侯提着一盏灯，等到五更。\n「将军，桥板还给您留着呢。」";
                if(campaign.Tumu) return "散兵循着旧旗找了回来。\n旗还在，举旗的人却不见了。";
                if(campaign.Bitiguan) return game.Bitiguan && game.LiFallen?"军吏合上名册。\n你和李有声的名字，紧挨在一处。":"李有声一遍遍喊着将军。\n再没人应他。";
                if(campaign.Wujiang) return "江东来的亲骑又少了一人。\n这一次，没人替大王点数了。";
                if(campaign.Yiling) return "赵云在归队的名册上，给你留了一行。";
                if(campaign.Yongwang) return "杜甫醒来，窗外月色如水。\n「这一回，连你也隔在江那头了。」";
                return ChangpingDefeat;
            }
        }
    }
}
