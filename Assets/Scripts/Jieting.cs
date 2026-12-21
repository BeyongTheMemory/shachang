using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting : MonoBehaviour
    {
        Battle game;
        Font body;
        Rect pressed;
        GUIStyle style;
        enum TerrainKind { Field, ZhaoKuoSortie, WolfForest, BanditPass, LianPoFort, Summit, City, JinCamp, NorthernPlain, Xiangfan, Mobei, Tongguan, Bitiguan }
        TerrainKind ground;
        Texture2D terrain => PixelSheet(GroundSheet);
        Texture2D chibiCards => PixelSheet("ChibiCards");
        Texture2D cardsA => PixelSheet("QCardsA");
        Texture2D cardsB => PixelSheet("QCardsB");
        Texture2D leadChargeArt => PixelSheet("LeadCharge");
        Texture2D longRaidArt => PixelSheet("LongRaid");
        Texture2D cavalrySupportArt => PixelSheet("CavalrySupport");
        Texture2D chargeSupportArt => PixelSheet("ChargeSupport");
        Texture2D distanceToolsArt => PixelSheet("DistanceTools");
        Texture2D riderSupportArt => PixelSheet("RiderSupport");
        Texture2D items => PixelSheet("Items");
        Texture2D marks => PixelSheet("Marks");
        Texture2D chapters => PixelSheet("QStories");
        Texture2D riderSheet => PixelSheet("Chibi");
        Texture2D infantrySheet => PixelSheet("Infantry");
        Texture2D shieldSheet => PixelSheet("Shield");
        Texture2D shieldTactics => PixelSheet("ShieldTactics");
        Texture2D shieldArts => PixelSheet("ShieldArts");
        Texture2D shieldCounters => PixelSheet("ShieldCounters");
        Texture2D shieldManeuvers => PixelSheet("ShieldManeuvers");
        Texture2D shieldResolve => PixelSheet("ShieldResolve");
        Texture2D immovableArt => PixelSheet("Immovable");
        Texture2D archerSheet => PixelSheet("Archer");
        Texture2D archerTactics => PixelSheet("ArcherTactics");
        Texture2D archerArts => PixelSheet("ArcherArts");
        Texture2D archerTian => PixelSheet("ArcherTian");
        Texture2D mountedArcheryArt => PixelSheet("MountedArchery");
        Texture2D fieryAssaultArt => PixelSheet("FieryAssault");
        Texture2D archerManeuvers => PixelSheet("ArcherManeuvers");
        Texture2D archerFlow => PixelSheet("ArcherFlow");
        Texture2D archerPower => PixelSheet("ArcherPower");
        string GroundSheet => ground==TerrainKind.Bitiguan ? "BitiField" : ground==TerrainKind.Tongguan ? "TongguanField" : ground==TerrainKind.Mobei ? "MobeiField" : ground==TerrainKind.LianPoFort ? "ChibiFort" : "QFields";
        internal bool ShowsTerrain(string name) => terrain && ground.ToString()==name &&
            terrain.name==GroundSheet;

        static Texture2D PixelSheet(string name) => PixelSheets.Get(name);

        Texture2D yianSheet => PixelSheet("Yian");
        Texture2D yianStory => PixelSheet("YianStory");
        Texture2D huanRear => PixelSheet("HuanRear");
        float allyTime, raidTime;
        HitBar allyHit;
        bool awaitingReturn;
        RunAction[] replay;
        int cursor;
        float wait;
        string code="", codeHint="";
        GUIStyle inputStyle;
        internal bool Replaying => replay!=null;
        bool Busy => game!=null && (YilingBusy || ferryTime>0 || RiverBusy || huoTime>0 || allyTime>0 || raidTime>0 || field.Moving || Riding || field.Withdrawing || field.Falling || field.ShowingStronghold || field.ShowingFlood || awaitingReturn || FlyingToDrawPile);
        internal enum Tab { Action, Kits, Treasures }
        internal Tab CurrentTab { get; private set; }
        internal float PanelTop => height-364;
        internal float HandTop => PanelTop+12;
        float FieldTop => game?.DefendingArmy==true ? 154 : 68;
        internal Rect Arena => new Rect(0,FieldTop,Width,PanelTop-208-FieldTop);
        const int TreasureColumns=6, TreasureSlots=2*TreasureColumns;
        Texture2D openingTreasures => PixelSheet("OpeningTreasures");
        int selectedTreasure;
        int selectedReward;
        bool rewardTools;
        bool Riding => field.Riding;
        Battlefield field;
        internal Battle Game => game;
        internal Battlefield Field => field;
        internal bool PreviewClock;
        bool details;
        string impact, order;
        bool Modal => help || restart || details || Inspecting || game?.State!=Phase.Command;
        bool help, restart;
        string notice;
        float until;
        int selected=-1, selectedKit=-1;
        bool ChoosingKit => selectedKit>=0;
        internal bool Discarding => ChoosingKit && game.Bag[selectedKit]==Kit.BrickForJade;
        internal bool Targeting => selected>=0;
        bool Ready => !Modal && !Busy && !Replaying;
        bool Active => Ready && !Targeting && !ChoosingKit;
        // Only creating a new run may consult external entropy.
        static int NextSeed() => System.BitConverter.ToInt32(System.Guid.NewGuid().ToByteArray(),0) & int.MaxValue;

        void Awake()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            // Keep the 60 fps timer running even when macOS suspends display sync.
            QualitySettings.vSyncCount=0;
#endif
            Application.targetFrameRate = 60;
#if UNITY_STANDALONE && !UNITY_EDITOR
            // Unity can restore the last window size from the old landscape build.
            if (Screen.width > Screen.height)
                Screen.SetResolution(405, 720, FullScreenMode.Windowed);
#endif
            body = Resources.Load<Font>("JietingSC");
            titleFont=body;
            field=new GameObject("Jieting").AddComponent<Battlefield>();
            field.transform.SetParent(transform,false);
            field.Setup(GetComponent<Camera>());
            ReadJournal();
#if UNITY_WEBGL && !UNITY_EDITOR
            ShachangStartProfile();
#endif
#if SHACHANG_WECHAT && !UNITY_EDITOR
            ShachangListenReview();
#endif
            BeginOpening();
            if(!mainMenu && !openingDusk) StartCampaign(NextSeed());
        }

        internal void OpenRestart() => restart=true;
        internal void OpenHelp() => help=true;
        internal void OpenHandDetails() => details=true;
        internal void OpenRewardTools() => rewardTools=true;

        internal void CloseDialog()
        {
            if(RevealedChoice) return;
            if(Inspecting) CloseInspection();
            else if(rewardTools) rewardTools=false;
            else help=restart=details=false;
        }

        internal void StartBattle(int seed,string version=Battle.Version)
        {
            campaign=null;
            replay=null;
            cursor=0;
            ShowBattle(new Battle(seed,version));
        }

        string ProtectedMessage => game.ThiefEncounter ? "路障保护飞贼，先击破路障" : "中军保护主将，先击破中军";
        bool ChangpingBoss => campaign?.Changping==true && campaign.Current==Room.Boss;

        TerrainKind ChapterTerrain()
        {
            if(campaign.Yiling || campaign.Yongwang || campaign.Wujiang) return TerrainKind.Field;
            if(campaign.Changping) return TerrainKind.LianPoFort;
            if(campaign.Yian) return TerrainKind.ZhaoKuoSortie;
            if(campaign.Mobei) return TerrainKind.Mobei;
            if(campaign.Xiangfan) return TerrainKind.Xiangfan;
            if(campaign.Jieting) return TerrainKind.Summit;
            if(campaign.Tongguan) return TerrainKind.Tongguan;
            if(campaign.NorthernExpedition) return TerrainKind.JinCamp;
            if(campaign.Tumu) return TerrainKind.NorthernPlain;
            return TerrainKind.Bitiguan;
        }

        void ShowBattle(Battle battle)
        {
            ShowingActIntro=false;
            if(game!=null) game.CardsGeneratedOrExhausted-=BeginCardFlight;
            flights.Clear();
            resolvingHandCenter=null;
            huoTime=allyTime=raidTime=0;
            summitStarted=false;
            bitiHistory=passHistory=summitDismissed=tumuDismissed=false;
            allyHit=default;
            game=battle;
            ferryTime=0;
            ferryPage=0;
            ResetYilingScene();
            ResetRiverScene();
            ResetFinalScene();
            field.gameObject.SetActive(game!=null);
            if(game!=null) {
                game.CardsGeneratedOrExhausted+=BeginCardFlight;
                // Resolve from the actual formation, including fights inside mystery rooms.
                ground=game.ScriptedEncounter ? ChapterTerrain() : game.Bitiguan ? TerrainKind.Bitiguan : game.Tongguan ? TerrainKind.Tongguan : game.Tumu ? TerrainKind.NorthernPlain : game.Mobei ? TerrainKind.Mobei : game.LiMu ? (game.DefendingCamp ? TerrainKind.LianPoFort : TerrainKind.ZhaoKuoSortie) : game.ZhangHe ? (game.CutOff ? TerrainKind.Summit : TerrainKind.City) :
                    game.JinGeneral ? TerrainKind.JinCamp :
                    ChangpingBoss ? (campaign.StratagemAccepted==true ? TerrainKind.ZhaoKuoSortie : TerrainKind.LianPoFort) :
                    game.ZhaoVanguard ? TerrainKind.ZhaoKuoSortie : game.ZhaoScouts ? TerrainKind.BanditPass :
                    (game.WolfPack || game.Boss.IsBeast) ? TerrainKind.WolfForest : (game.Bandits || game.ThiefEncounter || game.Marauders || game.Routed) ? TerrainKind.BanditPass :
                    campaign?.Xiangfan==true ? TerrainKind.Xiangfan :
                    campaign?.NorthernExpedition==true ? TerrainKind.NorthernPlain : TerrainKind.Field;
                if(height>0) field.Resize(Arena.height);
                field.ResetFormation(game);
            }
            ResetBars();
            CancelSelection();
            help = restart = details = false;
            CurrentTab=Tab.Action;
            selectedTreasure=selectedReward=0;
            trainingPage=trainingCard=-1;
            rewardTools=false;
            CloseInspection();
            EnlargedCard=null;
            ClearPointer();
            code=codeHint="";
            awaitingReturn=false;
            pressed=default;
            until = 0;
            if(game?.CutOff==true) Notify("断水绝道 · 粮草 −2 · 士气 −5");
            else if(game?.ScoutPenalty==true) Notify(Campaign.HasScoutPursuit(game.RulesVersion) ? "军机泄露 · 本战开局阵势 −1" : "斥候报信 · 本战开局阵势 −1");
        }

        static void Fill(Rect r, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        static void Box(float x,float y,float w,float h,Color color) => Fill(new Rect(x,y,w,h),color);
        readonly GUIContent measureLabel=new GUIContent();
        int FitLabel(string label,float width,int preferred,bool bold=false)
        {
            style.font=body;
            style.fontSize=preferred;
            style.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            measureLabel.text=label;
            float used=style.CalcSize(measureLabel).x;
            return used<=width ? preferred : Mathf.Max(12,Mathf.FloorToInt(preferred*width/used));
        }

        void Text(float x,float y,float w,float h,string text,int size,Color color,bool center=false,bool heading=false)
        {
            style.font = body;
            style.fontSize = size;
            style.normal.textColor = color;
            style.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            style.fontStyle = heading ? FontStyle.Bold : FontStyle.Normal;
            GUI.Label(new Rect(x,y,w,h),text,style);
        }

        bool Click(Rect r)
        {
            Event e=Event.current;
            if (e.button!=0 || !r.Contains(e.mousePosition)) return false;
            if (e.type==EventType.MouseDown) {
                pressed=r;
                e.Use();
                return false;
            }
            if (e.type!=EventType.MouseUp || pressed!=r) return false;
            pressed=default;
            e.Use();
            return true;
        }
        bool Button(float x,float y,float w,float h,string label,bool strong=false,bool enabled=true)
        {
            Rect r = new Rect(x,y,w,h);
            bool hover = enabled && r.Contains(Event.current.mousePosition);
            Color fill=strong ? (hover ? Hex(0xcc583d) : Red) : (hover ? Rule : Panel);
            ButtonFace(r,fill,strong,enabled);
            Text(x,y,w,h,label,27,enabled?Paper:Grey,true,true);
            return enabled && Click(r);
        }

        const float Width = 720, MinHeight = 1280;
        float height;

#if UNITY_WEBGL || WEIXINMINIGAME
        const bool ShowGameTitle = true;
#else
        static readonly bool ShowGameTitle =
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-wechatLayout") >= 0;
#endif

#if SHACHANG_WECHAT && !UNITY_EDITOR
        bool reportedFrame;
#endif
        void OnGUI()
        {
#if SHACHANG_WECHAT && !UNITY_EDITOR
            var input=Event.current;
            if(PixelSheets.Loading && input.type!=EventType.Layout && input.type!=EventType.Repaint) {
                if(PixelSheets.Failed && input.type==EventType.MouseUp) PixelSheets.Retry();
                input.Use();
                return;
            }
            DrawScreen();
            if(!reportedFrame && input.type==EventType.Repaint) {
                reportedFrame=true;
                PixelSheets.ShachangFirstFrame();
            }
            if(PixelSheets.ShowProgress && input.type==EventType.Repaint) {
                GUI.matrix=Matrix4x4.identity;
                GUI.color=Color.white;
                Box(0,0,Screen.width,Screen.height,new Color(.03f,.06f,.1f,.72f));
                Text(0,Screen.height*.45f,Screen.width,Screen.height*.1f,
                    PixelSheets.Failed?"加载失败，点击重试":"加载中…",Mathf.RoundToInt(Screen.width*.04f),Paper,true,true);
            }
#else
            DrawScreen();
#endif
        }

        void DrawScreen()
        {
            if (style == null) style = new GUIStyle { richText = false };
            Rect area = Screen.safeArea;
            if (area.width <= 0 || area.height <= 0) return;
            if(openingDusk) { DrawOpening(area); return; }
            if(mainMenu && journalPage==JournalPage.Closed) { DrawMainMenu(area); return; }
            // Keep the title beside the WeChat menu, outside the playable area and dialogs.
            float titleHeight = 0;
            if (ShowGameTitle) {
                float topInset = (Screen.height - area.yMax) * Width / area.width;
                float statusBar = area.height / area.width > 1.95f ? 92 : 44;
                titleHeight = 84 + Mathf.Max(0, statusBar - topInset);
            }
            float scale = Mathf.Min(area.width / Width, area.height / (MinHeight + titleHeight));
            height = Mathf.Min(1640, area.height / scale - titleHeight);
            var origin = new Vector3(area.center.x - Width * scale / 2,
                Screen.height - area.center.y - (height - titleHeight) * scale / 2, 0);
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one * scale);
            if(FinalTransition) { DrawFinalTransition(titleHeight); return; }
            if(ShowingActIntro) { DrawActIntro(titleHeight); return; }
            if (ShowGameTitle && Event.current.type == EventType.Repaint) {
                Box(0,-titleHeight,Width,titleHeight,Ink);
                Box(24,-57,6,32,Red);
                Text(46,-82,300,80,"无限沙场",34,Gold,false,true);
                Box(0,-2,Width,2,Rule);
            }
            var e=Event.current;
            if(EnlargedCard.HasValue && e.type!=EventType.Layout && e.type!=EventType.Repaint) {
                if(e.button==0 && HandlePointer(e.type,e.mousePosition)) e.Use();
                return;
            }
            if(e.type==EventType.MouseDown) pressed=default;
            if(ShowGameTitle && !mainMenu) JournalMenu();
            if(journalPage!=JournalPage.Closed) { DrawJournal(); return; }
            if(e.type==EventType.KeyDown && heldCard.HasValue && e.keyCode==KeyCode.Escape) {
                AbortPointer();
                e.Use();
            }
            if(e.button==0 && HandlePointer(e.type,e.mousePosition)) e.Use();
            Box(0,0,Width,height,Ink);

            if(game==null) DrawCampaign();
            else DrawBattle();
            if(e.type==EventType.Repaint && EnlargedCard.HasValue) DrawEnlargedCard(EnlargedCard.Value);
        }

        void DrawBattle()
        {
            if(YilingStory && !Busy && !CardsInFlight) { DrawYilingEnding(); return; }
            if(FerryStory && !Busy && !CardsInFlight) { DrawFerryEnding(); return; }
            Rect arena=Arena;
            float bottom=arena.yMax;
            field.Resize(arena.height);
            var e=Event.current;
            Header();
            if(game.DefendingArmy) DrawCampOrders();
            var beforeShake=GUI.matrix;
            if(!journal.hideShake && field.BowShake!=Vector2.zero)
                GUI.matrix=beforeShake*Matrix4x4.Translate(field.BowShake);
            Ground(arena.y,arena.height);
            if(game.Yiling) DrawYilingEscort(arena);
            GUI.matrix=beforeShake;
            Player(bottom);
            Tabs(bottom+132);
            PanelBand(PanelTop,279);
            switch(CurrentTab) {
                case Tab.Action: Hand(HandTop); break;
                case Tab.Kits: Kits(); break;
                case Tab.Treasures: TreasureGrid(PanelTop); break;
            }
            Footer();
            if(e.type==EventType.Repaint) DrawCardFlight();
            if(Modal && !Busy && (InReview || !FinalEnded && campaign?.FinalReady!=true)) { Overlay(); return; }
            if(dragging && e.type==EventType.Repaint) DrawAim();
            if(e.rawType==EventType.MouseUp) pressed=default;
            if(e.type!=EventType.KeyDown) return;
            if(e.keyCode==KeyCode.Escape) {
                if(pointing) { AbortPointer(); return; }
                if(RaisedCard>=0 || Targeting || ChoosingKit) CancelSelection();
                else SwitchTab(Tab.Action);
                return;
            }
            if(!Ready || pointing) return;
            if(Discarding) {
                int idx=e.keyCode==KeyCode.Alpha0 ? 9 : e.keyCode-KeyCode.Alpha1;
                if(idx>=0 && idx<game.Hand.Count) UseSelectedKit(idx);
            }
            if(e.keyCode==KeyCode.Space) EndTurn();
        }

        // Scripted previews only. Player input commits cards on a valid drop.
        internal void Issue(int index)
        {
            if(!Ready) return;
            if(ChoosingKit) {
                if(Discarding && index>=0 && index<game.Hand.Count) UseSelectedKit(index);
                return;
            }
            if(selected==index) { CancelSelection(); return; }
            string blocked=game.Blocked(index);
            if(blocked!=null) { Notify(blocked); return; }
            if(NeedsTarget(game.Hand[index],game.RulesVersion)) {
                selected=index;
                until=0;
                return;
            }
            if(!Targeting) PlayCard(index,null);
        }

        internal void CancelSelection()
        {
            RaisedCard=selected=selectedKit=-1;
            pressed=default;
            until=0;
        }

        internal void ChooseKit(int index)
        {
            if(!Ready || Targeting || index<0 || index>=game.Bag.Count) return;
            if(selectedKit==index) { CancelSelection(); return; }
            if(game.Bag[index]==Kit.BrickForJade && game.Hand.Count==0) {
                Notify("没有可弃的手牌，锦囊已保留");
                return;
            }
            selectedKit=index;
            if(Discarding) CurrentTab=Tab.Action;
            until=0;
            pressed=default;
        }

        void UseSelectedKit(int discardIndex=-1)
        {
            if(!Ready || !ChoosingKit) return;
            Kit kit=game.Bag[selectedKit];
            int count=game.Hand.Count;
            if(!game.UseKit(selectedKit,discardIndex)) return;
            CurrentTab=Tab.Action;
            CancelSelection();
            if(kit==Kit.BrickForJade) {
                int drawn=game.Hand.Count-count+1;
                Notify($"弃 1 抽 {drawn} · 手牌共 {game.Hand.Count} 张");
            } else Notify(game.KitResult);
        }

        internal void Target(Enemy enemy)
        {
            if(!Ready || !Targeting) return;
            if(!game.CanTarget(game.Hand[selected],enemy)) {
                Notify(enemy==game.Boss && game.BossProtected ? ProtectedMessage : "无法选择该目标");
                return;
            }
            PlayCard(selected,enemy);
        }

        void PlayCard(int index,Enemy target,int discardIndex=-1)
        {
            Card card=game.Hand[index];
            if(RequiresChoice(card) && discardIndex<0) {
                CancelSelection();
                OpenArcherChoice(index);
                return;
            }
            if(card==Card.Lamplight && discardIndex<0) {
                CancelSelection();
                OpenPile(Inspection.Discard);
                retrieveFromHand=index;
                return;
            }
            var origin=HandRect(index,HandTop).center;
            if(!game.Commit(index,target,discardIndex)) return;
            resolvingHandCenter=origin;
            CancelSelection();
            if(card==Card.Ferry) {
                ResolveFerry();
                resolvingHandCenter=null;
            } else if(card==Card.Overlord) {
                xiangTarget=target.Slot;
                xiangStrike=.82f;
                until=0;
            } else if(card==Card.Flood) {
                field.Signal(card);
                until=0;
            } else if(IsAttack(card) && (card!=Card.Elite || game.Riders.Exists(r=>game.RiderStrikes(r,card)>0))) {
                BeginAction(Cards[(int)card].Name);
            } else {
                int count=game.Hand.Count, previousGuard=game.Guard;
                int previousDistance=game.Distance, previousPower=game.BowPower;
                bool recover=(card==Card.Regroup || card==Card.ReformShields) && game.BonusActive(card);
                bool recruit=(card==Card.Recruit || card==Card.Replenish) && game.BonusActive(card);
                int healing=card==Card.Replenish ? game.ReplenishLife : 0;
                int previousExhausted=game.Exhausted.Count;
                if(card==Card.Dismantle) discardFlightIndex=0;
                int previousHealth=game.Health;
                bool revived=game.Revived, whistle=game.WhistleUsed;
                bool pursuing=game.PursuitStacks>0 || game.HasRideDamage;
                if(pursuing || game.LifeCost(card)>0) SnapshotEnemies();
                game.Resolve();
                if(pursuing || (!whistle && game.WhistleUsed)) ShowPursuitHits();
                if(!whistle && game.WhistleUsed) raidTime=1;
                if(game.Health<previousHealth) HeroHit=new HitBar(previousHealth,game.Health,false);
                discardFlightIndex=-1;
                resolvingHandCenter=null;
                field.Signal(recruit ? (card==Card.Replenish ? Card.ShieldSummon : Card.Cavalry) : card);
                var move=DisplayedCard(card);
                if(card>=Card.DrawString && card<=Card.SunShot) {
                    if(game.Guard>previousGuard) field.Defend();
                    string status=game.AtFullTension?"满弦 · 首箭破防":$"弓力 {game.BowPower}/{game.BowLimit}";
                    string change=game.BowPower>previousPower ? $"弓力 +{game.BowPower-previousPower}" :
                        card==Card.RelaxString?$"抽到 {game.Hand.Count-count} 张":move.Name;
                    Notify(change+" · "+status);
                } else if(card==Card.ReinIn) {
                    if(game.Guard>previousGuard) field.Defend();
                    Notify($"距离 −{previousDistance-game.Distance} · 防御 +{game.Guard-previousGuard}");
                } else if(card==Card.TravelLight) Notify("距离 −2 · 粮草 +2");
                else if(card==Card.SpurOn) Notify($"距离 −1 · 抽到 {game.Hand.Count-count} 张");
                else if(card==Card.ReformRanks) {
                    if(game.Guard>previousGuard) field.Defend();
                    Notify($"防御 +{game.Guard-previousGuard}" +
                        (game.Distance>previousDistance ? $" · 距离 +{game.Distance-previousDistance}" : ""));
                } else if(game.LifeCost(card)>0) {
                    if(game.Guard>previousGuard) field.Defend();
                    string result=card==Card.BurnBlood ? "下张牌免费" : card==Card.BitterRuse ?
                        $"抽到 {game.Hand.Count-count} 张" : $"防御 +{game.Guard-previousGuard}";
                    string paid=game.Revived && !revived ? "不屈复活至 1 生命" : $"生命 −{previousHealth-game.Health}";
                    Notify(paid+" · "+result);
                } else if(card==Card.BackToWater) {
                    if(game.Guard>previousGuard) field.Defend();
                    Notify($"背水一战 · 防御 +{game.Guard-previousGuard}");
                } else if(card==Card.Unyielding) Notify("不屈 · 本战首次阵亡时复活");
                else if(card==Card.StandFirm) Notify("死战不退 · 生命越低，增益越多");
                else if(card==Card.DesperateCounter) Notify($"完全格挡 · 反击 {game.DesperatePower} ×{game.DesperateCounters}");
                else if(card==Card.BloodValor) Notify($"每次失血 · 士气 +{game.MoralePerLoss}");
                else if(card==Card.LivingWall) Notify($"每失去 1 生命 · 防御 +{game.GuardPerLife}");
                else if(card==Card.ReadMoves) {
                    if(game.Guard>previousGuard) field.Defend();
                    Notify($"防御 +{game.Guard-previousGuard} · 每次全挡下轮多抽 1 张");
                } else if(card==Card.Intimidate) Notify("完全格挡 · 攻击者下轮力竭");
                else if(card==Card.ShieldReinforcements) Notify($"增援 · 召唤 {Mathf.Min(2,game.RiderCapacity)} 队盾兵");
                else if(card==Card.ShedArmor) Notify($"防御 −{3*game.Scale} · 粮草 +1 · 可用 {game.Grain}");
                else if(card==Card.Parry) {
                    if(game.Guard>previousGuard) field.Defend();
                    Notify($"防御 +{game.Guard-previousGuard} · 完全格挡反击 {game.ParryStacks} 次");
                } else if(card==Card.Redirect) Notify("借力打力 · 完全格挡反弹一半");
                else if(card==Card.PatientDefense) Notify($"本战每次完全格挡 · 士气 +{game.MoralePerBlock}");
                else if(card==Card.ShieldSpikes) {
                    if(game.Guard>previousGuard) field.Defend();
                    Notify($"防御 +{game.Guard-previousGuard} · 每击反伤 {game.Spikes}");
                } else if(card==Card.SideBySide || card==Card.BowGuard || card==Card.Guard || card==Card.SwordGuard || card==Card.ShieldGuard || card==Card.United || card==Card.CavalryCover || card==Card.MountedGuard) {
                    if(game.Guard>previousGuard) {
                        field.Defend();
                        Notify($"防御 +{game.Guard-previousGuard}   ·   当前防御 {game.Guard}");
                    } else until=0;
                } else if(card==Card.Qingye) Notify($"清野进入弃牌堆 · 可用粮草 {game.Grain}");
                else if(card==Card.Draw || card==Card.Courier) Notify($"抽到 {game.Hand.Count-count} 张 · 手牌 {game.Hand.Count}/{HandLimit}");
                else if(card==Card.GrainRaid) Notify($"轻骑劫粮 · 粮草 +{game.RaidGrain}");
                else if(card==Card.Plunder) Notify("趁势夺粮 · 粮草 +2");
                else if(card==Card.Forage) Notify($"以战养战 · 粮草 +{game.CavalryCount}");
                else if(card==Card.Recruit) Notify($"抽到 {game.Hand.Count-count} 张"+(recruit ? " · 召唤一队骑兵" : ""));
                else if(card==Card.Regroup) Notify(recover ? $"取回后撤 · 抽到 {game.Hand.Count-count-1} 张" : $"抽到 {game.Hand.Count-count} 张");
                else if(card==Card.Lamplight) Notify("挑灯看剑 · 取回「"+Cards[(int)game.Hand[game.Hand.Count-1]].Name+"」");
                else if(card==Card.Dismantle) Notify($"过河拆桥 · 消耗 {game.Exhausted.Count-previousExhausted} 张弃牌");
                else if(card==Card.Skirmish || card==Card.CoverShot || card==Card.RangeGuard) {
                    if(game.Guard>previousGuard) field.Defend();
                    Notify($"防御 +{game.Guard-previousGuard} · 距离 {game.Distance}");
                } else if(card==Card.Calibrate || card==Card.BreakWind || card==Card.Restock || card==Card.Sidestep) Notify($"{move.Name} · 手牌 +{game.Hand.Count-count} · 距离 {game.Distance}");
                else if(card==Card.Lure || card==Card.FullDraw) Notify($"{move.Name} · 距离 {game.Distance} · 粮草 {game.Grain}");
                else if(card==Card.QuickRetreat) Notify($"急退 · 距离 +{game.Distance-previousDistance}"+(game.Hand.Count>count ? $" · 抽到 {game.Hand.Count-count} 张牌" : ""));
                else if(card==Card.ChaseWind) Notify($"追风 · 本回合增距还可抽 {game.WindDrawsLeft} 张牌");
                else if(card==Card.DrawBow || card==Card.ShedGuard) Notify($"{move.Name} · 距离 +{game.Distance-previousDistance}");
                else if(card==Card.Roam) Notify($"游弋 · 本回合减距还可抽 {game.RoamDrawsLeft} 张牌");
                else if(card==Card.SwiftWind) Notify("其疾如风 · 每回合首次增距额外 +2");
                else if(card==Card.ArrowMomentum) Notify($"箭势如虹 · 每张攻击牌使后续伤害 +{game.Scale}");
                else if(card==Card.Stockpile) Notify($"蓄势待发 · 当前距离可获 {game.ReserveGrain} 粮草");
                else if(card==Card.FieryAssault) Notify($"侵略如火 · 每耗 1 距离，本回合攻击伤害 +{game.Scale}");
                else if(card==Card.FlyingGeneral) Notify("飞将 · 每回合首张攻击保留距离");
                else if(card==Card.MasterArcher) Notify("神射 · 最佳射程扩大至 2 至 6");
                else if(card==Card.LightningRide) Notify("风驰电掣 · 每回合首次增距粮草 +1");
                else if(card==Card.Unerring) Notify("箭无虚发 · 每回合首次进入射程抽 2 张");
                else if(card==Card.MountedArchery) Notify($"骑射 · 下回合起距离重置为 {ArcherDistance}");
                else if(card==Card.Relentless) Notify($"连绵不绝 · {(game.ComboPlayedThisTurn?"下回合":"本回合")}首张连击牌 +{game.RelentlessStacks} 剑");
                else if(card==Card.Replenish) Notify(recruit ? "补充兵员 · 召唤一队盾兵" : $"盾兵合计恢复 {healing} 点生命");
                else if(card==Card.HiddenBlade) Notify($"防御 −{2*game.Scale} · 抽到 {game.Hand.Count-count} 张");
                else if(card==Card.ReformShields) Notify(recover ? $"取回防御 · 抽到 {game.Hand.Count-count-1} 张" : $"抽到 {game.Hand.Count-count} 张");
                else if(card==Card.Brotherhood) Notify($"每队盾兵阵亡 · 士气 +{game.ShieldMoraleOnDeath}");
                else if(card==Card.Bulwark) Notify($"万夫莫开 · 下回合起每队防御 +{3*game.Scale}");
                else if(card==Card.Immovable) Notify($"不动如山 · 每回合最多保留 {game.GuardCarryLimit} 防御");
                else if(card==Card.IronWall) Notify($"铜墙铁壁 · 本战阵势 +1");
                else if(card==Card.ShieldWall) Notify($"盾阵 · 本回合阵势 +{WallBonus}");
                else if(card==Card.Fervor) Notify($"激昂 · 下回合士气 +{game.NextMoraleBonus}");
                else if(card==Card.Fury) until=0;
                else if(card==Card.Stronghold) Notify($"防御 +{game.StrongholdGuard}  ·  敌军全体力竭 1 轮");
                else if(card==Card.PaperStrategy) Notify($"抽 {game.Hand.Count-count} 张 · 士气 +3 · 己方破绽 {game.Status.ExposedRounds} 轮");
                else if(card==Card.Weaken || card==Card.Expose) Notify(target.Name+" · "+StatusLabel(target.Status));
                else Notify(move.Name+" · "+move.Text.Replace("\n","，"));
            }
        }

        void Notify(string text)
        {
            notice=text;
            until=Time.unscaledTime+1.45f;
        }
        internal void EndTurn()
        {
            if(Active) FinishTurn();
        }

        void FinishTurn()
        {
            CancelSelection();
            CurrentTab=Tab.Action;
            if(game.DeployCaltrops()) field.Defend();
            if(game.HuanActs) { allyTime=1; until=0; return; }
            StartEnemyActions();
        }

        void StartEnemyActions()
        {
            if(game.EnemyActs) MarchNext();
            else {
                ResolveContact();
                TurnBegan();
            }
        }

        void TurnBegan()
        {
            awaitingReturn=false;
            until=0;
            if(game.State==Phase.Escaped) { field.ShowImpact(); return; }
            if(game.State!=Phase.Command && !(game.State==Phase.Held && game.LastRiderDamage>0)) return;
            bool openingAttack=game.LastRiderDamage>0 && game.Riders.Count>0;
            if(game.ScoutPursuit && game.ScoutEscapes>0) field.ShowImpact();
            field.BeginTurn(game.Guard>0,openingAttack);
            int normal=MaxGrain+(game.Escort?1:0)-(game.CutOff?2:0);
            if(game.Special==Encounter.Supplies && game.Round==3 && !game.IsExtraTurn && game.TurnGrain<normal)
                Notify($"魏军断粮 · 本回合粮草 −{normal-game.TurnGrain}");
            else if(game.TurnGrain<normal) Notify($"破釜沉舟 · 本回合粮草 −{normal-game.TurnGrain}");
            else if(game.GuardingPass && !game.IsExtraTurn && game.Round==3) Notify("河北急报 · 诸郡纷纷归唐");
            else if(game.GuardingPass && !game.IsExtraTurn && game.Round==5) Notify("河北急报 · 叛军北路已断");
            else if(game.Sortie && !game.IsExtraTurn && game.Round==4) Notify("东风骤起 · 提防火攻");
            else if(game.Mobei && !game.IsExtraTurn && game.Round==7) Notify("霍去病已先行 · 冲锋可截住左贤王");
            else if(game.Escort && !game.IsExtraTurn && game.Round==3) Notify("粮草送达 · 霍去病已会合");
            else if(game.DefendingCamp && game.Round==6 && !game.IsExtraTurn) Notify("桓齮回援 · 赵骑下轮围杀");
            else if(game.AmbushNow && game.CanAmbush && !game.Rescuing)
                Notify(game.Hand.Contains(Card.Rescue) ? "十面埋伏 · 可打出舍身相护" : "十面埋伏 · 先破边骑救桓齮");
            else if(game.IsExtraTurn) Notify("动如雷霆 · 额外回合");
            else if(game.Loot!=null) {
                Notify(game.Loot);
                until+=openingAttack?1.5f:.6f;
            }
            else if(game.ShieldOpeningGuard>0) Notify($"盾兵 {game.ShieldCount} 队 · 防御 +{game.ShieldOpeningGuard}");
        }

        internal bool LoadCode(string input)
        {
            if(input!=null && input.Trim().StartsWith(BattleReview.Prefix,System.StringComparison.Ordinal))
                return OpenSharedReport(input.Trim());
            if(!RunAction.TryRead(input,out int seed,out var commands,out var version,out int snapshot,out var verified)) return false;
            if(!input.Contains("-")) {
                ChooseProfession(seed);
                return true;
            }
            if(mainMenu) LeaveMenu();
            else CloseJournal();
            if(verified!=null) {
                StartCampaign(seed,version,snapshot,verified.Starters,verified.TutorialRun,verified.MemorialUnlocked,verified.TianUnlocks);
                playbackRun=true;
            } else StartBattle(seed,version);
            if(commands.Length>0 || WatchOnly) {
                playbackRun=true;
                replay=commands;
                wait=.55f;
            }
            return true;
        }

        // A shared code can show a locked profession, but cannot start a playable run with it.
        bool WatchOnly => !PreviewClock && campaign!=null && !journal.Unlocked(campaign.Profession);

        void StopReplay()
        {
            if(!WatchOnly) { replay=null; return; }
            OpenMenu();
            GUIUtility.ExitGUI();
        }

        void ReplayStep(float dt)
        {
            if(!Replaying || Busy || CardsInFlight) return;
            if(cursor>=replay.Length) {
                if(WatchOnly && !InReview) return;
                replay=null;
                if(PreviewClock) until=0;
                else Notify("回放结束");
                return;
            }
            wait-=dt;
            if(wait>0) return;
            wait=.65f;
            var action=replay[cursor++];
            switch(action.Kind) {
                case 'A': IssueAid(action.Index); break;
                case 'Z': BeginFinal(); break;
                case 'R': EnterRoom(action.Index); break;
                case 'C': ContinueRoute(action.Index); break;
                case 'B': Exchange(action.Index); break;
                case 'Y': TurnInItem(action.Index*10+action.Pick); break;
                case 'H': campaign.Decide(action.Index); break;
                case 'S': campaign.Rest(); break;
                case 'J': SubmitVisit(action.Index*10+action.Pick); break;
                case 'T': campaign.Train(action.Index*10+action.Pick); break;
                case 'P': PlayCard(action.Index,action.Pick<0?null:game.Enemies[action.Pick]); break;
                case 'V': case 'L': PlayCard(action.Index,null,action.Pick); break;
                case 'K':
                    string name=KitNames[(int)game.Bag[action.Index]];
                    game.UseKit(action.Index,action.Pick);
                    Notify("使用锦囊 · "+name);
                    break;
                case 'E': FinishTurn(); break;
            }
        }

        void MarchNext()
        {
            var foe=game.NextAttacker;
            string action=game.ScriptedEncounter || game.Wujiang ? foe.Name+" · "+foe.Intent : foe.Diverted ? foe.Name+" · "+foe.Intent : foe.BorderRider ? "赵国边骑 · "+foe.Intent : foe.Buffing ? foe.Name+" · "+(foe.Inspiring ? $"鼓舞 · 全体士气 +{Enemy.RallyMorale}" : foe.Intent) :
                foe.Summoning ? (foe.IsMarauder ? "流寇招手 · 召唤同伴" : "狼王长嚎 · 召唤小狼") :
                foe.SpreadingRumor ? "溃兵散布流言 · 我方士气 −1" :
                foe.IsScout ? "赵军斥候 · 举盾防御" :
                foe.IsVanguard ? (foe.Preparing ? "赵军先锋 · 拉开距离" : $"先锋冲锋 · 距离 {foe.ChargeDistance} · {foe.Damage} 伤害") :
                foe.HasOrders && (foe.Order!=EnemyOrder.Attack || foe.IsWolf) ? foe.Name+" · "+foe.Intent :
                foe.IsTiger ? "凶虎扑咬 · 击伤我方主将后加入两张受伤" :
                foe.IsBear ? (game.Stunned ? "巨熊挥掌 · 本轮不会再次击晕" : "巨熊挥掌 · 击伤我方主将会造成击晕") :
                foe.IsThief ? "飞贼突袭 · 击伤我方主将后偷牌" :
                foe.IsBandit ? foe.Name+" · "+foe.Intent : foe.Name+"进攻 · "+foe.Damage+" 伤害";
            BeginAction(action,foe.Slot);
        }

        void EnemyReturned()
        {
            awaitingReturn=false;
            if(game.BetweenAttacks) MarchNext();
            else TurnBegan();
        }

        AudioSource bowSound;
        bool bowSoundPlayed;
        void PlayBowSound()
        {
            if(!bowSound) {
                if(!GetComponent<AudioListener>()) gameObject.AddComponent<AudioListener>();
                bowSound=gameObject.AddComponent<AudioSource>();
                bowSound.playOnAwake=false;
                bowSound.clip=Resources.Load<AudioClip>("Jieting/BowRelease");
                bowSound.volume=.58f;
            }
            bowSound.Play();
        }

        void BeginAction(string name,Slot? attacker=null)
        {
            until=0;
            order=name;
            impact=null;
            bowSoundPlayed=false;
            if(game.FinalBoss && attacker.HasValue) StartFinalCast();
            field.March(attacker,game.Pending);
        }

        void Update()
        {
#if SHACHANG_WECHAT && !UNITY_EDITOR
            if(game!=null) field.RefreshSheets();
            PixelSheets.Tick();
            if(PixelSheets.Loading) return;
#endif
#if SHACHANG_WECHAT && !UNITY_EDITOR
            if(!PreviewClock) CheckInvitations();
#endif
            UpdateProfile();
            if(openingDusk || mainMenu || journalPage==JournalPage.Profession) { openingTime+=Mathf.Min(.1f,Time.unscaledDeltaTime); return; }
            if(PreviewClock) return;
            Advance(Time.unscaledDeltaTime);
            if(campaign!=null && (campaign.OnMap || campaign.Complete || game?.State==Phase.Held || game?.State==Phase.Overrun))
                RecordProgress();
        }

        internal void Advance(float dt)
        {
            if(ShowingActIntro) {
                actTime+=dt;
                if(actTime>=ActDuration) EndActIntro();
                return;
            }
            if(FinalTransition) { AdvanceFinalTransition(dt); return; }
            if(!Busy && !CardsInFlight && !InReview) {
                if(campaign?.FinalReady==true && !Replaying && !FerryStory && !YilingStory) { BeginFinal(); return; }
                if(FinalEnded) { EndFinal(); return; }
            }
            if(heldCard.HasValue && !journal.hideMagnifier) {
                // Let the next drag event arrive even when a single frame stalls.
                holdTime+=PreviewClock ? dt : Mathf.Min(dt,.1f);
                if(holdTime>=CardHoldDelay) OpenCardDetail(heldCard.Value);
            }
            if(RaisedCard>=0) raiseTime+=dt;
            if(game==null) { ReplayStep(dt); return; }
            if(!PreviewClock) dt*=1+journal.speed*.5f;
            if(game.FinalBoss && !(Casting && castRound>=8)) realmTime+=dt;
            TickCardFlight(dt);
            TickBars(dt);
            allyHit.Tick(dt);
            if(ferryTime>0) {
                field.Step(dt);
                ferryTime=Mathf.Max(0,ferryTime-dt);
                return;
            }
            if(game.Yiling && AdvanceYiling(dt)) return;
            if(game.Wujiang && AdvanceRiver(dt)) return;
            if(HuoCharging) {
                float previous=huoTime;
                huoTime=Mathf.Max(0,huoTime-dt);
                if(previous>.5f && huoTime<=.5f) field.ShowImpact();
                return;
            }
            if(allyTime>0) {
                float previous=allyTime;
                allyTime=Mathf.Max(0,allyTime-dt);
                field.Step(dt);
                if(previous>.5f && allyTime<=.5f) {
                    ResolveContact();
                    field.ShowImpact();
                }
                if(allyTime==0 && game.State==Phase.Command) StartEnemyActions();
                return;
            }
            if(raidTime>0) {
                raidTime=Mathf.Max(0,raidTime-dt);
                return;
            }
            int contacts=field.Step(dt);
            if(field.Releasing && !bowSoundPlayed) {
                bowSoundPlayed=true;
                PlayBowSound();
            }
            if((game.Pending==Card.Flood && field.FloodTime>=Battlefield.FloodContact) ||
                (IsAreaAttack(game.Pending) && contacts>0)) {
                SnapshotEnemies();
                areaScore=game.FinalDamage;
                int life=game.Health;
                game.Resolve();
                if(life>game.Health) HeroHit=new HitBar(life,game.Health,false);
                resolvingHandCenter=null;
                foreach(var enemy in game.Enemies) {
                    int slot=(int)enemy.Slot;
                    enemyHits[slot]=new HitBar(beforeEnemy[slot],enemy.Health,beforeGuard[slot]>0 && enemy.Guard==0);
                }
                field.ShowImpact();
                return;
            }
            if(contacts==0) {
                if(awaitingReturn && !field.Moving) EnemyReturned();
                ReplayStep(dt);
                return;
            }
            if(field.EnemyTurn) {
                for(int i=0;i<contacts && game.State==Phase.Command;i++) {
                    var actor=game.NextAttacker;
                    EnemyContact();
                    // A retaliation kill cancels any remaining contacts in this animation, including slow frames.
                    if(game.LastRetaliation>0 && !actor.Alive) {
                        field.StopCombo();
                        field.ShowImpact();
                        break;
                    }
                }
                if(game.Health==0) field.StopCombo();
                awaitingReturn=true;
                if(!field.Moving) EnemyReturned();
            } else for(int i=0;i<contacts && game.Pending.HasValue;i++) {
                Enemy foe=game.Recipient(game.PendingTarget);
                if(game.Pending==Card.Barrage || game.Pending==Card.LotusSong || game.Pending==Card.SwordStorm || foe!=game.PendingTarget || game.PendingTarget==game.Center) field.AimBarrage(foe.Slot);
                int previous=foe.Health, guard=foe.Guard, life=game.Health;
                long priorScore=game.FinalDamage;
                bool evading=foe.Evading, covered=foe!=game.PendingTarget;
                bool showOthers=game.Pending==Card.TwinEagles || game.PursuitStacks>0 || game.HasRideDamage || IsCharge(game.Pending);
                if(showOthers) SnapshotEnemies();
                game.ResolveCardContact();
                if(life>game.Health) HeroHit=new HitBar(life,game.Health,false);
                if(showOthers) ShowPursuitHits();
                if(!game.Pending.HasValue) resolvingHandCenter=null;
                if((!foe.Alive && !game.Pending.HasValue) || game.State!=Phase.Command) field.StopCombo();
                enemyHits[(int)foe.Slot]=new HitBar(previous,foe.Health,guard>0 && foe.Guard==0);
                field.ShowImpact();
                impact=foe.Name+(guard>foe.Guard?" 防御 −"+(guard-foe.Guard):"");
                if(previous!=foe.Health || guard==foe.Guard) impact+=" −"+(previous-foe.Health);
                if(game.FinalBoss) impact="伤害 +"+(game.FinalDamage-priorScore);
                if(!foe.Alive) impact+="  击破";
                if(evading && !foe.Evading) impact="闪避";
                if(covered) impact="掩护 · "+impact;
                if(game.HasIronArmor(foe) && previous-foe.Health+guard-foe.Guard==IronArmorLimit)
                    impact="重甲 · "+impact;
                if(life>game.Health && (foe.Order==EnemyOrder.Parry || game.Special==Encounter.Decoy || game.Special==Encounter.Spears)) impact+="  反击 −"+(life-game.Health);
            }
        }

        void ShowPursuitHits()
        {
            foreach(var enemy in game.Enemies) {
                int i=(int)enemy.Slot;
                if(beforeEnemy[i]!=enemy.Health || beforeGuard[i]!=enemy.Guard)
                    enemyHits[i]=new HitBar(beforeEnemy[i],enemy.Health,beforeGuard[i]>0 && enemy.Guard==0);
            }
        }

        void EnemyContact()
        {
            int previous=game.Health;
            var actor=game.NextAttacker;
            if(game.Executing) {
                ResolveContact();
                impact=game.Health==0 ? "中军阵亡" : game.Revived ? "不屈 · 复活至 1" : "家酿 · 复活至 "+game.Health;
                return;
            }
            if(actor.Diverted) {
                string target=actor.Capturing?"朱祁镇":CampNames[game.ThreatenedCamp];
                int life=game.ZhangLife, hit=actor.HitDamage;
                ResolveContact();
                impact=game.ZhangLife<life ? (game.ZhangLife==0?"张辅战死":"张辅断后 −"+hit) : target+" −"+hit;
                return;
            }
            if(actor.TargetsXiang) {
                int life=game.XiangLife;
                ResolveContact();
                impact=game.XiangPresent?"项羽 −"+(life-game.XiangLife):"项羽重伤离阵";
                return;
            }
            if(actor.TargetsHuan) {
                int life=game.HuanLife;
                ResolveContact();
                allyHit=new HitBar(life,game.HuanLife,false);
                impact=game.HuanLife>0 ? "桓齮 −"+(life-game.HuanLife) : "桓齮战死";
                return;
            }
            if(actor.SpreadingRumor) {
                impact="士气 −1";
                ResolveContact();
                return;
            }
            if(actor.Supporting) {
                impact=actor.Intent;
                ResolveContact();
                return;
            }
            if(actor.Preparing) {
                impact=actor.IsScout ? $"防御 +{game.Scale}" : "距离 +2";
                ResolveContact();
                return;
            }
            if(actor.Buffing || actor.Summoning) {
                impact=actor.Summoning ? (actor.IsMarauder ? "流寇增援 · 本轮待命" : "小狼加入战斗") :
                    actor.Fortifying ? $"防御 +{game.FortGuard}" : $"士气 +{Enemy.RallyMorale}";
                if(actor.Summoning && actor.IsMarauder) order=impact;
                ResolveContact();
                return;
            }
            bool biting=actor.Biting;
            int damage=actor.HitDamage;
            bool revived=game.Revived, immune=game.RevivalProtection, wine=game.WineReady;
            int blocked=game.Blockable(actor);
            int trenches=game.Trenches;
            bool mirror=game.MirrorReady;
            int shields=game.ShieldCount;
            int riders=0;
            foreach(var rider in game.Riders) riders+=rider.Life;
            ResolveContact();
            if(game.LastDodged) {
                field.Dodge();
                impact=game.WanderingActive ? $"闪避 · 下回合多抽 {game.DodgeDraw} 张" : "闪避";
                return;
            }
            int loss=previous-game.Health;
            foreach(var rider in game.Riders) riders-=rider.Life;
            impact=blocked>0?"抵消 "+blocked:"";
            if(trenches>game.Trenches) impact+="  破险抵消 "+(damage-blocked);
            if(mirror && !game.MirrorReady) impact+="  护心镜免疫 "+(damage-blocked);
            if(riders>0) impact+=(game.Shield?"  援军 −":"  骑兵 −")+riders;
            if(!revived && game.Revived) impact+="  不屈复活至 1 生命";
            else if(wine && game.WineUsed) impact+=$"  家酿救命后消失 · 生命 {game.Health}";
            else if(immune && damage>0) impact="不屈免伤";
            else if(loss>0) impact+="  生命 −"+loss;
            if(shields>game.ShieldCount && game.ShieldMoraleOnDeath>0)
                impact+="  士气 +"+((shields-game.ShieldCount)*game.ShieldMoraleOnDeath);
            if(game.Countered) field.CounterPush();
            if(game.LastRetaliation>0) impact+=(game.Countered?"  反击 ":"  反伤 ")+game.LastRetaliation;
            if(game.LastBlockDraw) impact+="  抽牌 +1";
            if(game.LastIntimidated) impact+="  震慑";
            if(game.LastBlockMorale>0) impact+="  士气 +"+game.LastBlockMorale;
            if(biting && loss>0 && game.Health>0) impact+="  受伤 ×2";
            if(actor.IsBear && game.Stunned) impact+="  击晕";
            if(actor.IsThief && game.StolenCard.HasValue) impact+="  偷走「"+game.StolenName+"」";
            impact=impact.Length==0?"防住了！":impact.Trim();
        }

        // Source rectangles in the original illustration. Only artwork is
        // sampled; every number, cost, effect and hit target follows game state.
        // Source sheets count cells from the top left. UVs start at the bottom.
        static Rect CellUV(int index,int columns,int rows,float inset)
        {
            return new Rect((index%columns+inset)/columns,1-(index/columns+1-inset)/rows,
                (1-2*inset)/columns,(1-2*inset)/rows);
        }

        void Tile(Rect rect,Texture2D sheet,int index,int rows=4)
        {
            var uv=CellUV(index,4,rows,rows==3 ? .012f : .006f);
            // The first row of map badges extends a little below the nominal grid.
            if(index<8 && sheet.name=="Marks") {
                if(index<4) uv.yMin=1-326f/1247;
                else uv.yMax=1-326f/1247;
            }
            GUI.DrawTextureWithTexCoords(rect,sheet,uv);
        }

        void PanelBand(float y,float h) => Box(0,y,Width,h,Ink);

        void Header()
        {
            PanelBand(0,68);
            if(Button(8,6,110,56,"军略",false,Active)) OpenHelp();
            if(InReview) {
                if(Button(602,6,110,56,"战报",true,!Busy)) { BackToReport(); GUIUtility.ExitGUI(); }
            } else if(Replaying) {
                if(Button(602,6,110,56,WatchOnly?"返回":"接管",true)) StopReplay();
            } else if(Button(602,6,110,56,"重开",false,Active)) OpenRestart();
            if(game.FinalBoss) {
                string score=$"第 {FinalRound} 轮    累计伤害  {game.FinalDamage:N0}";
                bool tip=Time.unscaledTime<until && !Modal && !Busy && !PreviewClock;
                Text(121,0,478,tip?36:68,score,FitLabel(score,470,tip?25:29,true),Gold,true,true);
                if(tip) Text(121,36,478,30,notice,FitLabel(notice,470,21),Paper,true);
                return;
            }
            string battleName=campaign==null?"街亭":RoomName(campaign.Current);
            if(game.Tongguan) battleName=game.GuardingPass?"潼关":"灵宝 · 崔乾祐";
            if(game.Bitiguan) battleName="碧蹄馆";
            if(game.Tumu) battleName="土木堡 · 也先";
            if(game.Mobei) battleName="漠北 · 左贤王";
            if(game.LiMu) battleName=game.DefendingCamp?"宜安 · 守营":"宜安 · 李牧";
            if(game.ZhangHe) battleName=game.CutOff ? "张郃 · 断水绝道" : "街亭守城 · 张郃";
            if(ground==TerrainKind.JinCamp) battleName="北伐 · 金兀术";
            if(campaign?.Xiangfan==true && campaign.Current==Room.Boss) battleName="襄樊 · "+game.Boss.Name;
            if(ChangpingBoss) battleName="长平 · "+game.Boss.Name;
            if(game.Wujiang) battleName=game.PursuersHere?"乌江 · 击退灌婴":"乌江 · 争夺渡船";
            if(game.ScriptedEncounter) battleName=(campaign.Current==Room.Skirmish?"小型遭遇 · ":"大型遭遇 · ")+game.EncounterName;
            if(game.Yiling) battleName="夷陵 · 马鞍山";
            if(game.Yongwang) battleName="永王东征";
            if(game.ZhaoTroops) battleName="长平 · 赵军"+game.Center.Name;
            if(game.Boss.IsTiger) battleName="大型遭遇 · 凶虎";
            if(game.Boss.IsBear) battleName="大型遭遇 · 巨熊";
            if(game.Routed) battleName="小型遭遇 · 溃兵";
            if(game.Marauders) battleName="小型遭遇 · 流寇";
            if(game.ThiefEncounter) battleName="小型遭遇 · 飞贼";
            if(game.Bandits) battleName=game.Leaderless?"小型遭遇 · 山贼":"大型遭遇 · 山贼";
            if(game.WolfPack) battleName=game.Leaderless?"小型遭遇 · 野狼":"大型遭遇 · 狼王";
            string label=$"{battleName}  ·  第 {game.Round} 轮";
            if(game.GuardingPass) label=$"潼关 · 坚守 {game.Round}/6 轮";
            if(game.DefendingCamp) label=$"宜安 · 守营 {game.Round}/8 轮";
            if(game.CutOff) label=$"断水绝道  ·  坚守 {game.Round}/{HoldRounds} 轮";
            if(game.FuryStacks>0) label+="   怒发冲冠 "+game.FuryStacks+" 层";
            if(game.ScoutRounds>0) label+="   斥候 "+game.ScoutRounds;
            if(game.ExtraTurns>0 || game.IsExtraTurn)
                label+=game.ExtraTurns>0?"   追加 × "+game.ExtraTurns:"   额外回合";
            if(Targeting) {
                var card=game.Hand[selected];
                label=Cards[(int)card].Name+" · 选择目标";
                if(IsAttack(card) && game.Center.Alive && game.Boss.Alive)
                    label+=game.CanTarget(card,game.Boss) ? " · 可直攻"+game.Boss.Name : "  先破"+game.Center.Name+"可攻"+game.Boss.Name;
            }
            if(!Targeting && !game.Stunned && game.State==Phase.Command) {
                if(game.RetainHand) label+=" · 留牌";
                if(game.BypassCenter && game.Center.Alive && game.Boss.Alive) label+=" · 可攻主将";
            }
            if(game.Stunned) label=StunNotice;
            if(ChoosingKit) label=KitNames[(int)game.Bag[selectedKit]]+" · 选择使用或取消";
            if(FieldDrag) label="拖到战场松开，移出战场取消";
            if(field.Moving) {
                label=order;
                if(field.MultiStrike) {
                    int blade=field.BladeIndex+1;
                    label+=" · 第"+(blade<=9 ? "一二三四五六七八九"[blade-1].ToString() : blade.ToString())+(field.EnemyTurn?(game.Bandits?"刀":"击"):field.Shooting?"箭":"剑");
                }
            }
            else if(chargeTime>0) label=chargeTime>LastCharge*.5f?"项羽 · 死亡冲锋":$"项羽战死 · 灌婴剩 {game.ChargeRemainder} 血";
            else if(xiangStrike>0) label="霸王出击";
            else if(Riding) label=(game.Shield?"援军出击 · 伤害 ":"骑兵突击 · 伤害 ")+game.LastRiderDamage;
            else if(field.ShowingStronghold) label=notice;
            else if(field.ShowingFlood) label=$"水淹七军 · 全体敌军 {game.FloodDamage} 点伤害";
            else if(Time.unscaledTime<until && !Modal) label=notice;
            if(Targeting && hoverEnemy!=null && game.TriggersPursuit(game.Hand[selected],hoverEnemy))
                label=PursuitWarning();
            if(game.Bitiguan && Targeting && hoverEnemy!=null && IsAttack(game.Hand[selected]) && game.CanTarget(game.Hand[selected],hoverEnemy)) {
                int loss=game.BitiLoss(game.Hand[selected],hoverEnemy);
                label=game.WineReady ? $"出牌后结束回合 · 预计剩余生命 {game.Health-loss}" : $"出牌后结束回合 · 预计失血 {loss}";
            }
            if(HuoCharging) label=$"霍去病 · 直击左贤王 {game.HuoImpact}";
            if(allyTime>0) label=$"桓齮突袭 · 直击李牧 {game.HuanDamage}";
            if(raidTime>0) label="黑鸦哨 · 黑骑奇袭";
            if(InReview && !field.Moving) label=(watchingReview?"回看 · ":"试打 · ")+label;
            if(label.Length>20) Paragraph(120,0,464,68,label,21,Gold);
            else Text(120,0,464,68,label,label.Length>16?22:label.Length<=14?30:27,Hex(0xffd57c),true,true);
        }

        float EnemyPlateHeight(Slot slot) => slot==Slot.Center && field.CompactCenterPlate ? 48 : Battlefield.PlateHeight;

        internal Vector2 EnemyBarPosition(Slot slot)
        {
            if(slot==Slot.Boss && field.HasLianPo)
                return new Vector2(field.EnemyFeet(slot).x,Battlefield.FortPlateTop+Battlefield.PlateBorder);
            Vector2 p=field.EnemyPosition(slot);
            float offset;
            if(!field.HumanEnemy(slot)) {
                float clearance=game.Boss.IsTiger ? 192 : game.Boss.IsBear ? 205 : slot==Slot.Boss ? 164 : 115;
                offset=clearance*field.UnitScale;
            } else {
                bool wing=slot==Slot.Left || slot==Slot.Right;
                float stagger=game.ZhaoTroops ? 21 : wing && game.ZhangHe ? 17 :
                    wing && (game.Bitiguan || game.Special==Encounter.Samurai) ? 8 : 0;
                offset=field.EnemyHeight(slot)+(stagger+7)*field.UnitScale;
            }
            p.y=Mathf.Max(6,p.y-offset-EnemyPlateHeight(slot)+2);
            return p;
        }

        // The same overhead plate and soldiers accept taps and card drops.
        internal Rect EnemyHitArea(Enemy enemy)
        {
            if(game.FinalBoss && enemy==game.Boss) return FinalTarget;
            Vector2 p=EnemyBarPosition(enemy.Slot);
            float bottom=field.EnemyPosition(enemy.Slot).y+4;
            if((game.Wujiang || game.ScriptedEncounter) && enemy==game.Boss && game.Center.Alive && !field.Moving)
                bottom=Mathf.Min(bottom,EnemyBarPosition(Slot.Center).y-3);
            return Rect.MinMaxRect(p.x-99,p.y-3,p.x+99,bottom);
        }

        static string StatusLabel(DamageStatus status)
        {
            string label=status.WeakenedRounds>0 ? $"力竭{status.WeakenedRounds}轮" : "";
            if(status.ExposedRounds>0) label+=(label.Length>0?"  ":"")+$"破绽{status.ExposedRounds}轮";
            return label;
        }

        void EnemyPanel(Enemy enemy,float top)
        {
            var pulse=EnemyHit(enemy.Slot);
            Vector2 plate=EnemyBarPosition(enemy.Slot)+(journal.hideShake?Vector2.zero:pulse.Shake);
            float x=plate.x, y=top+plate.y;
            int life=chargeTime>0 && enemy==game.Boss ? game.ChargeRemainder : enemy.Health;
            int hp=pulse.Shown(life);
            bool rain=FieldDrag && !kitSource && sourceIndex>=0 && sourceIndex<game.Hand.Count &&
                IsAreaAttack(game.Hand[sourceIndex]) && Arena.Contains(aimPoint) &&
                (game.Hand[sourceIndex]!=Card.SweepCharge || enemy!=game.Boss);
            bool allowed=rain || (Targeting && game.CanTarget(game.Hand[selected],enemy));
            bool protectedBoss=enemy==game.Boss && !game.BypassCenter && !(Targeting && BypassesProtection(game.Hand[selected])) &&
                EnemyHit(Slot.Center).Shown(game.Center.Health)>0;
            bool locked=Targeting && !allowed;
            Rect hit=TargetRect(enemy);
            const float w=178;
            float left=x-w/2;
            if(allowed) {
                Color shine=Hex(0xffdc76);
                for(int side=-1;side<=1;side+=2) {
                    float edge=x+side*94;
                    Box(edge-2,hit.y,4,23,shine);
                    Box(edge-(side>0?23:0),hit.y,23,4,shine);
                }
            }
            const float border=Battlefield.PlateBorder;
            float plateHeight=EnemyPlateHeight(enemy.Slot);
            bool compact=plateHeight<Battlefield.PlateHeight;
            float row=compact?20:30;
            PixelPanel(new Rect(left-border,y-border,w+2*border,plateHeight),allowed?Gold:Grey,Hex(0x10182c));
            int guard=VisibleGuard(enemy);
            bool armored=guard>0 && hp>0;
            var strip=new Rect(left+4,y+row-(armored?1:0),w-8,armored?6:4);
            Fill(strip,armored?Panel:Hex(0x482824));
            HealthFill(strip,life,enemy.MaxHealth,pulse,true,armored);
            if(locked) Box(left,y,w,row,new Color(0,0,0,.46f));
            float nameY=y+(row-30)/2, intentY=y+row+(compact?3:0);
            bool longName=game.Wujiang || game.ScriptedEncounter || game.Tongguan || game.Mobei || game.Tumu;
            float lifeLeft=armored ? 66 : game.Bitiguan ? 105 : longName ? 88 : 72;
            float lifeWidth=armored ? 62 : game.Bitiguan ? 71 : longName ? 88 : 102;
            BarLabel(left+5,nameY,lifeLeft-6,enemy.Name,compact?17:game.Bitiguan || longName ? 19 : 23,pulse.Visible);
            BarLabel(left+lifeLeft,nameY,lifeWidth,$"{hp}/{enemy.MaxHealth}",compact?17:armored || game.Bitiguan ? 20 : 22,pulse.Visible);
            if(armored) {
                Box(left+129,y+1,47,row-2,Ink);
                Tile(new Rect(left+130,y+(compact?1:5),18,compact?18:21),marks,12);
                string armor=guard.ToString();
                Text(left+148,y,28,row,armor,FitLabel(armor,28,compact?17:21,true),Gold,true,true);
            }
            if(hp==0) {
                Text(left,intentY,w,row+1,"击破",compact?17:22,Gold,true,true);
                return;
            }
            if(enemy.ScorchedEarth) {
                Rect icon=new Rect(left-57,y-1,48,48);
                FortIcon(icon);
                if(Active && Click(icon)) OpenFort();
            }
            string intent=locked && !enemy.Buffing && !enemy.Summoning && !enemy.IsBandit ? "受护 · "+enemy.Intent : enemy.Intent;
            if(enemy.IsThief && game.StolenCard.HasValue) {
                intent=enemy.Intent;
                Box(x+101,y+12,200,42,Gold);
                Box(x+103,y+14,196,38,Ink);
                Text(x+103,y+14,196,38,"偷走「"+game.StolenName+"」",22,Gold,true,true);
            }
            if(game.ScoutRounds>0 && !enemy.BorderRider && !locked && !enemy.IsBarricade && !enemy.IsThief) {
                if(enemy.HasOrders) intent+=" 下轮"+enemy.ForecastText;
                else if(enemy.IsRouted) {
                    string now=enemy.Doubt ? "狐疑" : enemy.SpreadingRumor ? "流言" : "攻击 "+enemy.Damage;
                    intent=now+"  下轮"+(enemy.Forecast==0 ? "流言" : "攻击");
                } else if(enemy.IsScout && game.ScoutPursuit) {
                    if(enemy.Doubt) intent="狐疑 下轮"+(enemy.ScoutTurnsLeft==1 ? "逃脱" : enemy.Defended ? "整队" : "防御");
                    else if(!enemy.Fleeing) intent+=enemy.Defended ? " 下轮逃脱" : " 下轮整队";
                } else if(enemy.IsScout) intent=enemy.Doubt ? "狐疑 下轮"+(enemy.Defended?"逃跑":"防御") :
                    enemy.Defended ? "本轮逃跑" : "防御 下轮逃跑";
                else if(enemy.Staggered) intent=enemy.ChargeIntent;
                else if(enemy.IsVanguard) intent=enemy.Doubt ? "狐疑 下轮"+(enemy.Power>0?"冲锋":"增距") :
                    enemy.Power>0 ? "冲锋 "+enemy.Damage+" 下轮增距" : enemy.Forecast>0 ? "增距 下轮冲锋" : "增距 下轮增距";
                else if(enemy.Fortifying) intent=(enemy.Doubt?"狐疑":"加防")+"  下轮加防";
                else if(enemy.IsMarauder) intent+=" 下轮待定";
                else if(enemy.Summoning) intent="召唤  下轮"+enemy.Forecast;
                else if(enemy.IsBandit) {
                    string now=enemy.Doubt?"狐疑":enemy.Inspiring?"鼓舞":$"{enemy.PredictedHit}×2";
                    intent=now+"  下轮"+(enemy.Inspiring?"鼓舞":$"{game.Scale}×2");
                } else intent+="  下轮"+enemy.Forecast;
            }
            bool preview=rain || (allowed && (campaign?.CavalryArts==true || SwordAction(game.Hand[selected]) || IsBowAttack(game.Hand[selected]) || game.Bitiguan || enemy.Status.ExposedRounds>0) && IsAttack(game.Hand[selected]));
            if(game.HasIronArmor(enemy) && !preview) intent=$"限伤 {IronArmorLimit} · "+intent;
            if(preview) intent=$"预计伤害 {game.PreviewAttack(game.Hand[rain ? sourceIndex : selected],enemy)}";
            if(game.Recipient(enemy)!=enemy) intent="左军代受 · "+intent;
            if(enemy.Evading) intent=preview ? "首击闪避" : "闪避1 · "+intent;
            if(game.Trenches>0 && enemy.Attacking && !Busy && game.State==Phase.Command &&
                game.StopsAtTrench(enemy,DraggedGuard()))
                TrenchIcon(new Rect(left-17,intentY-6,45,37));
            if(protectedBoss) Tile(new Rect(left+4,y+32,24,27),marks,12);
            else if(!preview && !enemy.Staggered && enemy.Attacking && game.ScoutRounds==0 && game.Trenches==0)
                Tile(new Rect(left+12,intentY+(compact?1:3),compact?17:23,compact?18:24),marks,13);
            float inset=protectedBoss ? 25 : 0;
            Text(left+inset,intentY,w-inset,row+1,intent,FitLabel(intent,w-inset,compact?17:game.ScoutRounds>0 || locked?19:22,intent.Length<=7),
                preview?Gold:enemy.Diverted || enemy.TargetsHuan || (enemy.BorderRider && game.AmbushNext)?Coral:locked?Grey:enemy.SpreadingRumor?Coral:enemy.Attacking?Paper:Jade,true,intent.Length<=7);
            string status=StatusLabel(enemy.Status);
            if(status.Length>0) {
                // Keep the fort's raised axe clear even with a debuff active.
                bool beside=(field.HasLianPo || game.Wujiang) && enemy==game.Boss;
                float sx=beside ? left+w+10 : left, sy=beside ? y+16 : y+plateHeight-2*border;
                if(game.Wujiang && (enemy.Slot==Slot.Left || enemy.Slot==Slot.Right)) sy=y-32;
                Box(sx,sy,w,29,Ink);
                Text(sx,sy,w,29,status,status.Length>10?17:20,Coral,true,true);
            }
            if(Active && Click(hit)) {
                if(game.Sortie) Notify(enemy.Slot==Slot.Boss ? "第四轮起 · 偶数轮火攻，奇数轮进击" :
                    enemy.Slot==Slot.Center ? "诱兵佯退 · 前三轮冲锋追击主将会引伏" :
                    enemy.Slot==Slot.Left ? $"山伏 · 偶数轮落石 {4*game.Scale}" : $"同罗骑 · 第三轮起奇数轮绕后 {5*game.Scale}");
                else if(game.Bitiguan && !game.LegacyBiti && (enemy.Slot==Slot.Left || enemy.Slot==Slot.Right))
                    Notify(enemy.Slot==Slot.Left?$"左铁炮 · 奇数轮开火 {4*game.Scale}，偶数轮装填":$"右铁炮 · 偶数轮开火 {5*game.Scale}，奇数轮装填");
                else if(enemy.Piercing) Notify($"弓骑每次攻击有 {game.Scale} 点伤害穿透防御");
                else if(enemy.Harassing) Notify("游骑出击时我方距离 −1");
                else if(game.Mobei && enemy==game.Boss) Notify("远遁每轮 +2，我方冲锋 −2，满 16 逃离");
                else if(enemy.BorderRider) Notify("每三轮围杀桓齮 · 可用狐疑、力竭或舍身相护");
                else if(enemy.ScorchedEarth) OpenFort();
                else if(enemy.IsRouted) Notify("流言使我方士气 −1，本战内可叠加");
                else if(enemy.IsScout && game.ScoutPursuit) Notify("每逃走一队，后续多一战开局阵势 −1");
                else if(enemy.IsScout) Notify("次轮逃脱则无奖励，后三战阵势 −1");
                else if(enemy.Staggered) Notify($"距离 {enemy.ChargeDistance} · {enemy.ChargeIntent}");
                else if(enemy.IsVanguard) Notify($"距离 {enemy.ChargeDistance} · 每轮 +2，第三轮冲锋 ×{2*game.Scale}");
                else if(enemy.HasOrders && enemy.IsTiger) Notify("扑咬会加入受伤，利爪连击两次，潜伏闪避下一击");
                else if(enemy.HasOrders && enemy.IsBear) Notify("熊掌可击晕，蓄力后重击不击晕，随后喘息一轮");
                else if(game.TutorialWolf) Notify("野狼每轮攻击一次，造成 10 点伤害");
                else if(enemy.HasOrders && enemy.IsWolf) Notify(enemy==game.Boss ? "首轮召唤，每三轮群猎使小狼多攻击一次" : "同伴阵亡后下一击翻倍，每只限一次");
                else if(enemy.HasOrders && enemy.IsBandit) Notify("招架时受击存活则反击 10 点，每轮最多两次");
                else if(enemy.Order==EnemyOrder.Cover) Notify("本轮替中军承伤，击破左军即可解除");
                else if(enemy.Order==EnemyOrder.Heal) Notify("为生命比例最低的其他友军恢复至多 20 点生命");
                else if(enemy.Order==EnemyOrder.WindUp) Notify("本轮不攻击，下轮造成两倍基础伤害");
                else if(enemy.IsTiger) Notify("击伤我方主将时，抽牌堆加入两张受伤");
                else if(enemy.IsBear) Notify(game.Stunned ? "本轮再次受伤也不会延长击晕" : "熊掌击伤我方主将后，下回合无法出牌");
                else if(enemy.IsBarricade) Notify("路障不会行动，击破后可攻击飞贼");
                else if(enemy.IsThief) Notify(game.StolenCard.HasValue ?
                    $"还剩 {enemy.EscapeRounds} 轮，击败飞贼可追回「{game.StolenName}」" : "击伤我方主将后从抽牌堆或弃牌堆偷一张牌");
                else if(enemy.Inspiring) Notify($"头领士气 {enemy.Morale} · 鼓舞使全体士气 +{Enemy.RallyMorale}");
                else if(enemy.IsBandit && enemy.Attacking) Notify($"{enemy.Name}士气 {enemy.Morale} · 每刀 {enemy.PredictedHit}，共 {enemy.Damage} 伤害");
                else if(enemy.IsMarauder) Notify("不足三人时召唤，补满后其余流寇进攻");
                else if(enemy.Summoning) Notify("狼王召唤一只小狼，下轮开始进攻");
                else Notify($"{enemy.Name} · 士气 {enemy.Morale} · "+(protectedBoss?"中军保护":enemy.Intent));
            }
        }

        void DrawTerrain(Rect arena)
        {
            bool fort=ground==TerrainKind.LianPoFort;
            int tile=(int)ground-(ground>TerrainKind.LianPoFort?1:0);
            var uv=fort || ground==TerrainKind.Bitiguan || ground==TerrainKind.Tongguan || ground==TerrainKind.Mobei ? new Rect(0,0,1,1) : CellUV(tile,3,3,.012f);
            // Split below the scenery in each cropped tile. Only stretch open
            // ground on tall phones, never trees, cliffs or the base of a gate.
            float edge=Mathf.Lerp(arena.width,arena.height,.25f)*.25f;
            float horizon=field.GroundStart;
            float skyline=ground==TerrainKind.Bitiguan ? .22f : ground==TerrainKind.Tongguan ? .25f : ground==TerrainKind.Mobei ? .28f : fort ? .37f : ground==TerrainKind.ZhaoKuoSortie ? .425f :
                ground==TerrainKind.JinCamp || ground==TerrainKind.NorthernPlain || ground==TerrainKind.Xiangfan
                    ? .36f : .41f;
            // Draw the middle under both edges. IMGUI can round adjacent
            // rectangles apart by a screen pixel at fractional UI scales.
            float overlap=1f/GUI.matrix.m11;
            GUI.DrawTextureWithTexCoords(new Rect(0,arena.y+horizon-overlap,arena.width,arena.height-horizon-edge+2*overlap),terrain,
                new Rect(uv.x,uv.y+uv.height*.25f,uv.width,uv.height*(.75f-skyline)),false);
            GUI.DrawTextureWithTexCoords(new Rect(0,arena.y,arena.width,horizon),terrain,
                new Rect(uv.x,uv.yMax-uv.height*skyline,uv.width,uv.height*skyline),false);
            GUI.DrawTextureWithTexCoords(new Rect(0,arena.yMax-edge,arena.width,edge),terrain,
                new Rect(uv.x,uv.y,uv.width,uv.height*.25f),false);
        }

        void Ground(float y,float h)
        {
            Rect arena=new Rect(0,y,Width,h);
            if(game.Yiling || campaign?.Yiling==true && game.ScriptedEncounter) GUI.DrawTexture(arena,PixelSheet("YilingCamp"));
            else if(game.Yongwang || campaign?.Yongwang==true && game.ScriptedEncounter) DrawMoonRiver(arena);
            else if(game.Wujiang) RiverArt(arena,2);
            else if(game.FinalBoss) DrawFinalRealm(arena);
            else DrawTerrain(arena);
            if(game.Trenches>0) DrawTrenches(y);
            GUI.DrawTexture(arena,field.Image);
            if(field.ShowingStronghold || (field.ShowingFlood && field.FloodTime<1.12f)) {
                bool flood=field.ShowingFlood;
                float t=flood?field.FloodTime:field.StrongholdTime;
                float a=Mathf.SmoothStep(0,1,(t-.08f)/.23f)*Mathf.SmoothStep(1,0,(t-(flood?.76f:1.04f))/.36f);
                float top=y+h*.13f+22*(1-a);
                Box(610,top,68,224,new Color(.04f,.09f,.16f,.83f*a));
                Box(674,top,4,224,new Color(1,.82f,.48f,a));
                Text(610,top,66,224,flood?"水\n淹\n七\n军":"坚\n壁\n清\n野",38,new Color(1,.87f,.55f,a),true,true);
                Box(613,top+230,62,36,new Color(.73f,.18f,.10f,a));
                Text(613,top+230,62,36,flood?"关羽":"廉颇",24,new Color(1,.94f,.76f,a),true,true);
                if(flood) DrawAreaDamage(arena,field.FloodTime-Battlefield.FloodContact);
                return;
            }
            if(!game.FinalBoss && !field.Shooting && !field.Forest && !field.FiringGun && field.Moving && !field.Stationary && field.ImpactAge<0) Dust(y,h);
            bool lunging=field.Moving && field.EnemyTurn && !field.Stationary;
            foreach(var enemy in game.Enemies)
                if(!game.FinalBoss && !enemy.Escaped && ShowEnemy(enemy) && !(lunging && field.Attacker==enemy.Slot)) EnemyPanel(enemy,y);
            if(game.ScriptedEncounter && !field.Moving && !Riding && game.State==Phase.Command) {
                string warning=game.EncounterHint;
                if(warning!=null) {
                    float x=game.Leaderless?360:128;
                    Box(x-117,y+7,234,36,Ink);
                    Text(x-114,y+7,228,36,warning,FitLabel(warning,228,20,true),Gold,true,true);
                }
            }
            if(game.ZhaoTroops && !field.Moving && !field.Falling && !Riding && game.State==Phase.Command) {
                if(game.ScoutPursuit) {
                    string timer=game.ScoutFlightPending ? "本轮末逃脱" : $"还剩 {game.ScoutTurnsLeft} 轮";
                    string progress=$"拦下 {game.ScoutKills}/{game.ScoutTeams} 队";
                    if(game.ScoutEscapes>0) progress+=$" · 逃走 {game.ScoutEscapes}";
                    Box(236,y+12,248,76,Ink);
                    Text(236,y+14,248,36,timer,23,game.ScoutFlightPending?Coral:Gold,true,true);
                    Text(236,y+48,248,36,progress,FitLabel(progress,240,22,true),Paper,true,true);
                } else if(game.ZhaoScouts) {
                    Box(236,y+12,248,76,Ink);
                    Text(236,y+14,248,36,game.ScoutFlightPending ? "本轮逃脱则无奖励" : "次轮逃脱则无奖励",23,Gold,true,true);
                    Text(236,y+48,248,36,"后三战阵势 −1",22,Coral,true,true);
                } else {
                    int incoming=game.Incoming;
                    string warning=game.StaggeredCharges ?
                        (incoming>0 ? $"本轮冲锋 {incoming} 伤害" : "每轮至多一队冲锋") :
                        incoming>0 ? $"冲锋合计 {incoming} 伤害" : $"每三轮冲锋 ×{2*game.Scale}";
                    Box(236,y+12,248,44,Ink);
                    Text(236,y+12,248,44,warning,23,Gold,true,true);
                }
            }
            DrawRiders(y);
            if(game.FinalBoss) DrawFinalCast(arena);
            if(game.Mobei) DrawMobei(y);
            if(game.Tumu) DrawTumu(y);
            if(game.Wujiang) DrawXiang(y);
            DrawBattleAlly(game.LeftAlly,y);
            DrawBattleAlly(game.RightAlly,y);
            if(game.LiMu && !game.HasAlly(BattleAlly.Huan)) DrawHuan(y);
            if(game.Bitiguan) DrawBitiStatus(y);
            if(raidTime>0) DrawRaid(y);
            // The full HP strip remains visible below the field during melee.
            if(!field.Moving && game.Riders.Count==0 && game.Trenches==0) {
                Vector2 hero=HeroBarPosition+(journal.hideShake?Vector2.zero:HeroHit.Shake);
                float barY=y+hero.y;
                PixelPanel(new Rect(hero.x-43,barY-3,86,18),Gold,Ink,3);
                Box(hero.x-40,barY,80,12,Ink);
                HealthFill(new Rect(hero.x-38,barY+2,76,8),game.Health,game.HealthLimit,HeroHit,false,game.Guard>0);
            }
            if(field.ShowingFlood) DrawAreaDamage(arena,field.FloodTime-Battlefield.FloodContact);
            if(field.AreaAttack) {
                DrawAreaDamage(arena,field.ImpactAge);
                return;
            }
            if(field.Riding) DrawRiderImpacts(y);
            if(field.Moving && field.ImpactAge>=0 && field.ImpactAge<.86f) {
                float age=field.ImpactAge;
                if(field.Summoning && game.Marauders) return;
                if(field.Preparing) {
                    var p=field.EnemyPosition(field.Attacker.Value);
                    Text(p.x-90,y+p.y+5-age*20,180,42,impact,28,Ink,true,true);
                    Text(p.x-90,y+p.y+3-age*20,180,42,impact,28,Gold,true,true);
                    return;
                }
                if(field.Buffing) {
                    foreach(var ally in game.Enemies) if(ally.Alive) {
                        Vector2 p=field.EnemyFeet(ally.Slot);
                        float baseline=y+p.y-65-age*38;
                        Text(p.x-90,baseline+2,180,42,impact,28,Ink,true,true);
                        Text(p.x-90,baseline,180,42,impact,28,Hex(0xffee8d),true,true);
                    }
                    return;
                }
                float contact=y+h*field.TargetY;

                float x=field.TargetX, top;
                if(field.EnemyTurn) {
                    // The centre may stay home while the flanks attack.
                    // Float beside the hero, clear of all returning plates.
                    x=field.MultiStrike && !field.ReverseBlade?166:554;
                    top=y+h-62-age*15;
                } else if(x==360) {
                    x=551;
                    top=y+field.EnemyFeet(Slot.Left).y+64-age*45;
                } else {
                    x=x<360?140:580;
                    top=contact+116-age*45;
                }
                float size=age<.15f?1+age:1.15f-.15f*Mathf.Clamp01((age-.15f)*4);
                int px=Mathf.Min(Mathf.RoundToInt(33*size),282/Mathf.Max(1,impact.Length));
                float left=x-215;
                for(int i=-2;i<=2;i+=4) for(int j=-2;j<=2;j+=4)
                    Text(left+i,top+j,430,60,impact,px,Ink,true,true);
                Text(left,top,430,60,impact,px,field.Rumor?Coral:Hex(0xffee8d),true,true);
            }
        }

        void Dust(float y,float h)
        {
            float progress=field.AdvanceFraction;
            float dir=field.EnemyTurn?1:-1;
            Vector2 source=field.EnemyTurn ? field.EnemyPosition(field.Attacker.Value) : field.PlayerFeet;
            float pos=y+source.y;
            for(int i=0;i<18;i++) {
                float phase=Mathf.Repeat(i*.37f+field.TimeInAction*3,1);
                float x=source.x+(i%2==0?1:-1)*(50+phase*(i%5)*10);
                float radius=3+phase*10;
                Box(x,pos-dir*(50+phase*36),radius,radius*.74f,
                    new Color(.98f,.83f,.58f,(1-phase)*.50f*4*progress*(1-progress)));
            }
        }

        void Player(float y)
        {
            PanelBand(y,132);
            float portraitBottom=y+(game.Stunned?85:132);
            Box(0,y,Width,3,Rule);
            string penalties=StatusLabel(game.Status);
            if(penalties.Length>0 && !game.AllyPresent) {
                Box(0,y-36,230,36,Ink);
                Text(0,y-36,230,36,penalties,22,Coral,true,true);
            }
            if(game.Shield) {
                string effects="";
                int lines=0;
                void Add(string label) { effects+=label+"\n"; lines++; }
                if(game.RevivalProtection) Add("不屈免伤");
                else if(game.UnyieldingReady) Add("不屈待命");
                else if(game.Revived) Add("不屈已用");
                if(game.WineReady) Add("家酿【消失】");
                if(game.MoralePerLoss>0) Add($"失血士气 +{game.MoralePerLoss}");
                if(game.GuardPerLife>0) Add($"每血防御 +{game.GuardPerLife}");
                if(game.StandFirmActive) Add("死战不退");
                if(game.DesperateCounters>0) Add($"反击 {game.DesperatePower} ×{game.DesperateCounters}");
                if(game.ImmovableActive) Add("不动如山");
                if(game.BulwarkActive) Add($"每队防御 +{3*game.Scale}");
                if(game.ShieldMoraleOnDeath>0) Add($"同袍士气 +{game.ShieldMoraleOnDeath}");
                if(game.MoralePerBlock>0) Add($"全挡士气 +{game.MoralePerBlock}");
                if(game.ParryStacks>0) Add($"全挡反击 ×{game.ParryStacks}");
                if(game.ReadMovesActive) Add("全挡下轮抽牌");
                if(game.IntimidateActive) Add("全挡震慑");
                if(game.RedirectActive) Add("全挡反弹一半");
                if(game.Spikes>0) Add($"盾刺反伤 {game.Spikes}");
                if(lines>0) {
                    float height=Mathf.Min(lines*34,game.Stunned?82:126);
                    float top=y+(game.Stunned?85:129)-height;
                    portraitBottom=top;
                    Box(3,top,148,height,Ink);
                    Text(3,top,148,height,effects.TrimEnd(),Mathf.Min(22,(int)(height/lines*.75f)),Gold,true,true);
                }
            }
            if(game.Archer) {
                bool meter=campaign?.BowPowerEnabled==true || game.BowPower>0;
                float bottom=y+(game.Stunned?85:129);
                if(meter) {
                    float top=bottom-44;
                    bool full=game.AtFullTension;
                    Box(3,top,148,44,Ink);
                    Text(3,top,148,30,(full?"满弦 ":"弓力 ")+game.BowPower+"/"+game.BowLimit,21,full?Gold:Paper,true,true);
                    int ticks=Mathf.Min(25,game.BowLimit);
                    float step=138f/ticks;
                    for(int i=0;i<ticks;i++) {
                        float left=8+i*step;
                        Box(left,top+31,step-1,8,Rule);
                        float fill=Mathf.Clamp01((float)game.BowPower/game.BowLimit*ticks-i);
                        if(fill>0) Box(left,top+31,(step-1)*fill,8,full?Gold:Jade);
                    }
                    bottom=top;
                }
                string buffs="";
                int lines=0;
                void Add(string label) { buffs+=label+"\n"; lines++; }
                if(game.SustainedDrawActive) Add("回合初弓力 +2");
                if(game.CarvedBowActive) Add("蓄力翻倍");
                if(game.HalfDrawReady) Add("首攻耗一半");
                if(game.QuietPower+game.SavedGrainPower>0)
                    Add($"回合末蓄力 +{game.PowerAfterGain(game.QuietPower+game.SavedGrainPower)-game.BowPower}");
                if(game.RoamDrawsLeft>0) Add($"游弋 · 余 {game.RoamDrawsLeft}");
                if(game.SwiftWindActive) Add(game.GainedDistance ? "疾风 · 已用" : "首增距 +2");
                if(game.FlowActive) Add(game.MovedBothWays ? "行云 · 已用" : "增减距抽 2 张");
                if(game.PerfectAimActive) Add(game.KilledThisTurn ? "首杀 · 已用" : "首杀抽 2 粮 +1");
                if(game.MeteorDrawsLeft>0) Add($"流星 · 余 {game.MeteorDrawsLeft}");
                if(game.MomentumActive) Add($"箭势如虹 +{game.MomentumBonus}");
                if(game.Stockpiling) Add($"蓄势粮草 +{game.ReserveGrain}");
                if(game.FieryAssaultActive) Add($"侵略如火 +{game.FieryAssaultBonus}");
                if(game.FlyingGeneralActive) Add(game.KeepAttackDistance ? "飞将 · 留距" : "飞将 · 已用");
                if(game.MasterArcherActive) Add("神射 2 至 6");
                if(game.LightningRideActive) Add(game.GainedDistance ? "风驰 · 已用" : "增距粮草 +1");
                if(game.UnerringActive) Add(game.EnteredRangeThisTurn ? "入射程已用" : "入射程抽 2 张");
                if(game.MountedArcheryActive) Add("骑射生效中");
                if(game.WindDrawsLeft>0) Add($"追风 · 余 {game.WindDrawsLeft}");
                if(game.PrecisionReady) Add("精准 ×1.5");
                if(game.FullDrawReady) Add("满弓 ×2");
                if(game.AmbushDistance>0) Add($"埋伏 +{game.AmbushDistance}");
                if(game.RetreatGuardStacks>0) Add($"增距防御 +{game.RetreatGuardStacks}");
                if(game.PursuitStacks>0) Add($"减距追击 {game.PursuitStacks}");
                if(lines>0) {
                    float height=Mathf.Min(lines*32,bottom-y-3);
                    float top=bottom-height;
                    bottom=top;
                    Box(3,top,148,height,Ink);
                    Text(3,top,148,height,buffs.TrimEnd(),Mathf.Min(21,(int)(height/lines*.77f)),Gold,true,true);
                }
                portraitBottom=bottom;
            }
            if(campaign?.CavalryArts==true && !game.Stunned) {
                string status=game.Lone ? "孤骑" : $"骑兵 {game.CavalryCount} 队";
                if(game.ChargeCount>0) status+=$"  冲锋{game.ChargeCount}";
                if(game.WindRiderActive) status+=game.WindRewards>=3 ? "\n机动已满" : $"\n机动 {game.WindProgress}/3";
                float h=game.WindRiderActive ? 58 : 31;
                portraitBottom=y+129-h;
                Box(3,y+129-h,148,h,Ink);
                Lines(3,y+129-h,148,h,status,20,Jade,true);
            } else if(game.Infantry) portraitBottom=SwordStatus(y,portraitBottom);
            else if(!game.Archer && game.NextMoraleBonus>0) {
                portraitBottom=Mathf.Min(portraitBottom,y+91);
                Box(3,y+91,148,38,Ink);
                Text(3,y+91,148,38,$"下回合 +{game.NextMoraleBonus} 士气",19,Gold,true,true);
            }
            if(game.Stunned) {
                Box(5,y+85,142,42,Gold);
                Box(7,y+87,138,38,Hex(0x61251d));
                Text(7,y+87,138,38,"击晕",26,Paper,true,true);
            }
            float portraitHeight=portraitBottom-y-3;
            if(portraitHeight>0) {
                float width=Mathf.Min(154,portraitHeight*1.18f);
                DrawPlayerPortrait(new Rect(77-width/2,y+3,width,portraitHeight),campaign?.Profession ?? StarterSet.Cavalry);
            }
            bool hasStatus=campaign?.CavalryArts==true || game.Archer || game.Morale!=0 || game.FormationBonus!=0 || game.Distance!=0;
            float healthY=y+(hasStatus?35:66);
            // Keep the player's debuffs off the ally standing beside the portrait.
            if(penalties.Length>0 && game.AllyPresent)
                Text(365,healthY+18,242,21,penalties,18,Coral,true,true);
            DrawPlayerName(new Rect(162,healthY-33,184,34),24);
            Text(162,healthY,184,32,$"{game.Health} / {game.HealthLimit}",22,Paper,true,true);
            // Leave room for the shield so gaining guard never shortens the health bar.
            Vector2 hp=new Vector2(365,healthY-13)+(journal.hideShake?Vector2.zero:HeroHit.Shake);
            float release=game.Guard>0?0:Mathf.Clamp01(HeroHit.BreakProgress*2);
            if(release>=1) PixelPanel(new Rect(hp.x-3,hp.y-3,248,33),Gold,Ink,4);
            Box(hp.x,hp.y,242,27,Color.Lerp(Hex(0xc8edff),Gold,release));
            Box(hp.x+2,hp.y+2,238,23,Ink);
            HealthFill(new Rect(hp.x+3,hp.y+3,236,21),game.Health,game.HealthLimit,HeroHit,false,game.Guard>0);
            if(release<1) {
                float kick=Mathf.Round(12*release);
                SteelCap(hp.x-8-kick,hp.y+kick,1-release);
                SteelCap(hp.x+239+kick,hp.y+kick,1-release);
            }
            if(game.Guard>0) {
                Tile(new Rect(616,healthY-23,42,46),marks,12);
                Text(662,healthY-28,55,56,game.Guard.ToString(),game.Guard>=100?24:29,Gold,false,true);
            }
            if(hasStatus) {
                float x=174;
                if(game.Morale!=0) {
                    Status(x,y+70,0,"士气",game.Morale);
                    x+=186;
                }
                if(game.FormationBonus!=0) {
                    Status(x,y+70,1,FormationLabel,game.FormationBonus);
                    x+=186;
                }
                if(campaign?.CavalryArts==true || game.Archer || game.Distance!=0) Text(x,y+70,152,52,"距离  "+game.Distance,26,Gold,false,true);
            }
            if(Active && Click(new Rect(0,y,720,132))) OpenHandDetails();

        }

        void Status(float x,float y,int icon,string label,int value)
        {
            Tile(new Rect(x,y,52,52),marks,8+icon);
            Text(x+60,y,58,52,label,25,Paper,false,true);
            Text(x+118,y,66,52,value.ToString("+0;-0;0"),27,value>0?Jade:Coral,false,true);
        }

        internal void SwitchTab(Tab tab)
        {
            if(!Ready || pointing) return;
            CancelSelection();
            CurrentTab=tab;
            if(tab==Tab.Treasures) selectedTreasure=0;
        }

        internal Rect TabRect(Tab tab) => new Rect(12+234*(int)tab,PanelTop-70,228,63);

        void Tabs(float y)
        {
            Box(0,y,720,76,Ink);
            Box(0,y,Width,3,Rule);
            Box(0,y+73,Width,3,Rule);
            for(int i=0;i<3;i++) {
                Tab tab=(Tab)i;
                bool active=tab==CurrentTab;
                Rect r=TabRect(tab);
                if(dragging && ((Discarding && tab==Tab.Kits) || (Targeting && tab==Tab.Action))) continue;
                if(active) Box(r.x+39,r.yMax-5,r.width-78,4,Gold);
                string label=tab==Tab.Action?"行动":tab==Tab.Kits?"锦囊":"宝物";
                if(tab==Tab.Action && game.Stunned && !Discarding) label="无法出牌";
                else if(tab==Tab.Action && game.BloodFree && !Discarding) label="下张免费";
                else if(tab==Tab.Action && game.TokenFree && !Discarding) label="首牌免费";
                else if(tab==Tab.Action && game.FifthCardFree && !Discarding) label="第 5 张免费";
                Text(r.x,r.y-(RaisedCard>=0?9:0),r.width,r.height,label,31,active?Gold:Grey,true,true);
                if(Ready && Click(r)) SwitchTab(tab);
            }
        }

        internal Rect KitSlot(int i) => new Rect(17+i*232,PanelTop+13,222,253);

        void DrawKit(Kit kit,Rect r)
        {
            Tile(r,items,(int)kit);
        }

        string KitSummary(Kit kit)
        {
            switch(kit) {
                case Kit.BrickForJade: return "弃 1 张，抽 3 张";
                case Kit.LastStand: return "抽 3 张，粮草、士气 +3\n下回合粮草 −1";
                case Kit.Retain: return "回合末保留手牌";
                case Kit.Feint: return "本回合可直攻主将";
                default: return KitEffect(kit,DisplayVersion);
            }
        }

        string KitPrompt(Kit kit)
        {
            if(kit==Kit.Windfall && game.Bag.Count==BagCapacity) return "锦上添花 · 袋满只能收下 1 个";
            if(kit==Kit.LastStand) return "抽 3 张，粮草 +3，本回合士气 +3\n下回合粮草 −1";
            return KitDescription(kit,game.RulesVersion);
        }

        void Kits()
        {
            for(int i=0;i<BagCapacity;i++) {
                Rect r=KitSlot(i);
                bool filled=i<game.Bag.Count;
                bool focus=i==selectedKit || (pointing && kitSource && sourceIndex==i);
                Fill(r,focus?Paper:filled?Gold:Rule);
                float inset=focus?5:2;
                Box(r.x+inset,r.y+inset,r.width-2*inset,r.height-2*inset,focus?Panel:Ink);
                if(filled) {
                    var kit=game.Bag[i];
                    DrawKit(kit,new Rect(r.x+37,r.y+4,148,148));
                    if(campaign!=null && i<campaign.Supplies.Count) {
                        Box(r.x+5,r.y+6,64,34,Panel);
                        Text(r.x+5,r.y+6,64,34,game.LegacyLoot?"军需":"携带",21,Gold,true,true);
                    }
                    Box(r.x+9,r.y+152,204,45,Gold);
                    Text(r.x,r.y+152,r.width,45,KitNames[(int)kit],28,Ink,true,true);
                    string effect=KitSummary(kit);
                    if(kit==Kit.Windfall && game.Bag.Count==BagCapacity) effect="袋满只能收下 1 个";
                    Text(r.x,r.y+198,r.width,52,effect,effect.Length>9?19:23,Paper,true);
                } else {
                    GUI.color=new Color(1,1,1,.15f);
                    DrawKit(Kit.Rations,new Rect(r.x+48,r.y+28,126,126));
                    GUI.color=Color.white;
                    Text(r.x,r.y+154,r.width,55,"空位",26,Grey,true);
                }
            }
        }

        // Reserve a full card width so a raised card never hides its neighbour.
        float HandStep => game.Hand.Count<=HandSize ? 144 :
            RaisedCard>=0 && RaisedCard<game.Hand.Count-1 ? (576f-144)/(game.Hand.Count-2) : 576f/(game.Hand.Count-1);

        internal Rect HandRect(int index,float top)
        {
            int count=game.Hand.Count;
            float relative=index-(count-1)*.5f;
            float x=count<=HandSize ? 290+relative*HandStep : 2+index*HandStep;
            if(count>HandSize && RaisedCard>=0 && index>RaisedCard) x+=144-HandStep;
            return new Rect(x,top+5,140,244);
        }

        float Lift => RaisedCard>=0 ? Mathf.SmoothStep(5,40,raiseTime/.12f) :
            game.Hand.Count>HandSize && (dragging || Targeting) ? 50 : 5;
        int FocusedCard => selected>=0 ? selected : RaisedCard;

        internal int HandHit(Vector2 point,float top)
        {
            int focus=FocusedCard;
            if(focus>=0 && HandRect(focus,top-Lift).Contains(point)) return focus;
            for(int i=game.Hand.Count-1;i>=0;i--)
                if(i!=focus && HandRect(i,top).Contains(point)) return i;
            return -1;
        }

        void Hand(float top)
        {
            bool compact=game.Hand.Count>HandSize;
            int focus=dragging && kitSource ? hoverCard : pointing && !kitSource ? sourceIndex : FocusedCard;
            for(int i=0;i<game.Hand.Count;i++) {
                if(i!=focus) PaintHandCard(i,top,compact,false);
            }
            if(focus>=0 && focus<game.Hand.Count) PaintHandCard(focus,top,compact,true);
            if(game.Hand.Count==0 && Active) Text(0,top,720,240,"手牌已用尽，结束回合以补充。",27,Grey,true);
        }

        void Footer()
        {
            float bar=height-85;
            PanelBand(bar,85);
            Box(0,bar,Width,3,Rule);
            if(FieldDrag && kitSource) {
                Paragraph(0,bar,720,85,KitPrompt(game.Bag[selectedKit]),24,Gold);
                return;
            }
            if(ChoosingKit) {
                if(Discarding) {
                    string hint=dragging?"松开弃牌，移出手牌区取消":"点选 1 张手牌弃掉，抽 3 张";
                    Text(8,bar,524,85,hint,26,Gold,true,true);

                } else {
                    Paragraph(4,bar,370,85,KitPrompt(game.Bag[selectedKit]),21,Gold);
                    if(Button(379,bar+9,158,67,"确认使用",true)) UseSelectedKit();
                }
                if(Button(548,bar+9,158,67,"取消")) CancelSelection();
                return;
            }
            int slots=Mathf.Max(game.CutOff?1:MaxGrain,game.TurnGrain);
            float step=123f/slots;
            for(int i=0;i<slots;i++) {
                float x=9+i*step+(slots==1?42:0);
                GUI.color=i<game.Grain ? Color.white : new Color(.45f,.5f,.48f,.55f);
                float size=Mathf.Min(step-2,39);
                Tile(new Rect(x,bar+42-size/2,size,size),items,15);
                GUI.color=Color.white;
            }
            bool ferry=game.FerryTurns>0;
            Text(139,bar,124,ferry?52:85,$"粮草 {game.Grain}/{slots}",25,game.Grain>0?Paper:Coral,false,true);
            if(ferry) Text(139,bar+45,124,34,"渡甲余 1 次",20,Gold,false,true);
            if(Targeting) {
                Text(304,bar+6,405,73,"拖至目标松开，移开取消",25,Gold,true,true);
                return;
            }
            PileButton(Inspection.Draw);
            PileButton(Inspection.Discard);
            Rect button=new Rect(478,bar+6,231,73);
            ButtonFace(button,Hex(0xc93524),true,Active);
            Text(button.x,button.y,button.width,button.height,"结束回合",30,Paper,true,true);
            if(!Active) Box(button.x,button.y,button.width,button.height,new Color(.07f,.10f,.10f,.53f));
            if(Active && Click(button)) EndTurn();
        }

        void PaintHandCard(int i,float top,bool compact,bool focus)
        {
            Rect r=HandRect(i,top);
            if(focus) r.y-=Lift;
            float exposed=compact && i<game.Hand.Count-1 && !focus ? HandStep : r.width;
            bool showPlayState=Ready && !Discarding;
            bool dim=(showPlayState && game.Blocked(i)!=null) ||
                (!focus && (Targeting || FieldDrag || (dragging && Discarding && hoverCard>=0)));
            bool bonus=showPlayState && !dim && game.BonusActive(game.Hand[i]);
            PaintCardFace(game.Hand[i],r,exposed,focus,true,bonus,i);
            if(dim) Fill(r,new Color(.07f,.12f,.14f,.40f));
            if(Discarding && (!dragging || focus)) {
                Box(r.x+4,r.y+82,54,35,Red);
                Text(r.x+4,r.y+82,54,35,"弃牌",21,Color.white,true,true);
            }
            // Outline only the visible strip so the next card cannot hide the right edge.
            if(bonus) {
                r.width=exposed;
                BonusFrame(r);
            } else if(focus) HandFrame(r,4,Jade);
        }

        void DrawAreaDamage(Rect arena,float age)
        {
            if(age<0 || age>.68f) return;
            foreach(var enemy in game.Enemies) {
                int before=beforeEnemy[(int)enemy.Slot];
                if(before<=0) continue;
                var p=field.EnemyFeet(enemy.Slot);
                float y=arena.y+p.y-56-58*age;
                string amount=game.FinalBoss ? "+"+(game.FinalDamage-areaScore) : "−"+(before-enemy.Health);
                Text(p.x-65,y+3,130,48,amount,38,Ink,true,true);
                Text(p.x-65,y,130,48,amount,38,Color.white,true,true);
            }
        }

        void YianIcon(Rect rect,int index) =>
            GUI.DrawTextureWithTexCoords(rect,yianSheet,CellUV(index,4,4,.008f));

        enum AllyPose { Emperor, ZhangFu, HuoCharge, HuoStrike }
        Texture2D alliesRear => PixelSheet("AlliesRear");

        // Top and sole rows in a 627px atlas cell, excluding transparent padding.
        // Scale both axes together and anchor each animation frame to its feet.
        static void DrawAllyCell(Rect rect,Texture2D sheet,int index,int top,int sole)
        {
            float scale=rect.height/(sole-top);
            Rect uv=CellUV(index,2,2,.008f);
            float side=1254*uv.width*scale;
            GUI.DrawTextureWithTexCoords(new Rect(rect.center.x-side/2,rect.yMin-(top-.008f*627)*scale,
                side,side),sheet,uv);
        }

        void DrawRearAlly(Rect rect,AllyPose pose)
        {
            int top=pose==AllyPose.Emperor?21:pose==AllyPose.ZhangFu?26:33;
            int sole=pose==AllyPose.HuoCharge?585:pose==AllyPose.HuoStrike?580:591;
            DrawAllyCell(rect,alliesRear,(int)pose,top,sole);
        }

        void DrawBattleAlly(BattleAlly ally,float top)
        {
            switch(ally) {
                case BattleAlly.LiBai: DrawLiBai(top); break;
                case BattleAlly.Huan: DrawHuan(top); break;
                case BattleAlly.Huo: DrawHuo(top); break;
                case BattleAlly.Emperor:
                case BattleAlly.ZhangFu: DrawTumuAlly(ally,top); break;
            }
        }

        void DrawHuan(float top)
        {
            bool present=game.HasAlly(BattleAlly.Huan);
            if(!present && !allyHit.Visible) {
                string note=game.DefendingCamp && game.Round<6 ?
                    (game.Round==5 && game.Riders.Count==3?"回援将替换首队":"第六轮回援") : "桓齮战死";
                Box(30,top+field.AllyLine-48,188,38,Ink);
                Text(30,top+field.AllyLine-48,188,38,note,21,Gold,true,true);
                return;
            }
            float t=1-allyTime;
            float move=Mathf.SmoothStep(0,1,t/.49f)-Mathf.SmoothStep(0,1,(t-.57f)/.43f);
            Vector2 home=field.AllyFeet(BattleAlly.Huan);
            Vector2 at=Vector2.Lerp(home,field.EnemyFeet(Slot.Boss)+new Vector2(-65,35),move)+allyHit.Shake;
            float size=field.AllySize;
            int pose=!present?3:allyTime<=0?0:t>.38f && t<.67f?2:1;
            var rect=new Rect(at.x-size*.5f,top+at.y-size,size,size);
            if(pose==3) GUI.DrawTextureWithTexCoords(rect,huanRear,CellUV(pose,2,2,.008f));
            else DrawAllyCell(rect,huanRear,pose,pose==0?21:pose==1?35:22,pose==2?606:590);
            if(move>.05f || !present) return;
            float y=top+at.y-size-43;
            Box(at.x-87,y,174,43,Ink);
            Text(at.x-87,y,174,30,$"桓齮 {game.HuanLife} · 攻 {game.HuanDamage}",22,Gold,true,true);
            Fill(new Rect(at.x-82,y+30,164,8),Rule);
            HealthFill(new Rect(at.x-82,y+30,164,8),game.HuanLife,6*game.Scale,allyHit,false,false);
            if(game.CanAmbush && (game.AmbushNow || game.AmbushNext)) {
                string alert=game.Rescuing?"舍身相护":game.AmbushNow?"本轮围杀":"下轮围杀";
                Box(at.x-83,y-36,166,36,game.Rescuing?Ink:Red);
                Text(at.x-83,y-36,166,36,alert,23,Paper,true,true);
            }
            if(Active && Click(new Rect(at.x-91,y,182,size+43))) Notify("桓齮 · 生命越低，突袭越强");
        }

        void DrawRaid(float top)
        {
            float t=1-raidTime;
            Box(0,top,Width,56,Ink);
            Text(0,top,Width,56,"桓齮「喂，小子。这就撑不住了？」",26,Gold,true,true);
            for(int i=0;i<2;i++) {
                float x=Mathf.LerpUnclamped(870,-150,t*1.2f-i*.15f);
                YianIcon(new Rect(x-75,top+114+i*58,150,150),14);
            }
        }

        void DrawSwordsman(Rect rect,int pose) => DrawUnit(rect,TroopMesh.Swordsman(pose),infantrySheet);
        void DrawArcher(Rect rect,int pose) => DrawUnit(rect,TroopMesh.Archer(pose),archerSheet);
        void DrawShieldman(Rect rect,int pose) => DrawUnit(rect,TroopMesh.Shieldman(pose),shieldSheet);
        void DrawShieldBearer(Rect rect,int pose) => DrawUnit(rect,TroopMesh.ShieldBearer(pose),shieldSheet);

        static void DrawUnit(Rect rect,TroopMesh.Frame frame,Texture2D sheet)
        {
            float scale=Mathf.Min(rect.width/frame.Width,rect.height/frame.Height);
            var center=rect.center;
            rect.size=new Vector2(frame.Width,frame.Height)*scale;
            rect.center=center;
            GUI.DrawTextureWithTexCoords(rect,sheet,frame.UV);
        }

        // Each page has twelve illustrations in reading order. Only load pages a run uses.
        static readonly string[] cavalryCards={"CavalryCards1","CavalryCards2","CavalryCards3"};
        static readonly string[] swordCards={"SwordCards1","SwordCards2","SwordCards3"};
        static readonly string[] fieldCards={"FieldCards1","FieldCards2"};

        static void DrawIllustration(Rect rect,string[] pages,int index)
        {
            GUI.DrawTextureWithTexCoords(rect,PixelSheet(pages[index/12]),CellUV(index%12,4,3,.014f));
        }

        // These cards predate the class-specific pages and have non-contiguous replay IDs.
        static int FieldCardTile(Card card)
        {
            switch(card) {
                case Card.SwordStrike: return 0;
                case Card.SwordGuard: return 1;
                case Card.InsightStrike: return 2;
                case Card.Fervor: return 3;
                case Card.ForestStrike: return 4;
                case Card.FreeForestStrike: return 5;
                case Card.Lamplight: return 6;
                case Card.Relentless: return 7;
                case Card.SwordWave: return 8;
                case Card.BambooBreak: return 9;
                case Card.Dismantle: return 10;
                case Card.Rescue: return 11;

                case Card.BowStrike: return 12;
                case Card.BowGuard: return 13;
                case Card.Conceal: return 14;
                case Card.Precision: return 15;
                case Card.ArrowRain: return 16;
                case Card.Snipe: return 17;
                case Card.ShieldStrike: return 18;
                case Card.ShieldGuard: return 19;
                case Card.ShieldWall: return 20;
                case Card.ShieldSummon: return 21;
                case Card.BridgeThree: case Card.BridgeTwo: case Card.BridgeOne: return 22;
                case Card.Recall: return 23;
                default: return -1;
            }
        }

        float SwordStatus(float y,float portraitBottom)
        {
            string lines="";
            int count=0;
            void Add(string text) { lines+=text+"\n"; count++; }
            if(game.SwordIntent>0) Add("剑意 "+game.SwordIntent);
            if(game.DodgeAll) Add("全部闪避");
            else if(game.Dodges>0) Add("闪避 "+game.Dodges);
            if(game.DodgeDraw>0) Add($"下轮抽牌 +{game.DodgeDraw}");
            if(game.TenBladesActive) Add($"星沉 {game.BladeCount}/10");
            if(game.SwordChimeActive) Add($"剑鸣 {game.ChimeCount}/3");
            if(game.RelentlessStacks>0) Add(game.ComboPlayedThisTurn ? "连击已用" : $"连击 +{game.RelentlessStacks} 剑");
            if(game.NextMoraleBonus>0) Add($"下轮士气 +{game.NextMoraleBonus}");
            if(game.SwordUnityActive) Add("人剑合一");
            if(game.SwordControlActive) Add("以气御剑");
            if(game.WanderingActive) Add("逍遥游");
            if(count==0) return portraitBottom;
            float bottom=y+(game.Stunned ? 84 : 129);
            float h=Mathf.Min(32*count,game.Stunned ? 80 : 124);
            Box(3,bottom-h,148,h,Ink);
            Text(3,bottom-h,148,h,lines.TrimEnd(),Mathf.Min(21,(int)(h/count*.76f)),Jade,true,true);
            return bottom-h;
        }

        void DrawCardArt(Card card,Rect rect,bool boosted=false)
        {
            if(card==Card.BoatExit || card==Card.MountainExit) { YilingArt(rect,card==Card.BoatExit?1:0); return; }
            if(card==Card.CartShield) { DrawCardIcon(Card.Guard,rect); return; }
            if(card==Card.FieldRations) { DrawCardIcon(Card.Supply,rect); return; }
            if(card==Card.Ferry) { FerryArt(rect,1); return; }
            if(card==Card.Overlord) { RiverArt(rect,1); return; }
            if(card==Card.Straggler || card==Card.Nightmare || card==Card.United) {
                // Combine the existing landscape strips with a distinct emblem for each road card.
                var scene=card==Card.United ? SceneStrip.Fortress : card==Card.Straggler ? SceneStrip.Rain : SceneStrip.Camp;
                GUI.DrawTextureWithTexCoords(rect,landscapes,new Rect(.35f,.753f-.25f*(int)scene,.26f,.244f));
                Fill(rect,card==Card.Nightmare ? new Color(.16f,.02f,.26f,.68f) : new Color(.04f,.08f,.14f,.32f));
                if(card==Card.Nightmare) {
                    float side=rect.width*.43f;
                    Disc(rect.center,side*.75f,Hex(0xd66a51));
                    Disc(rect.center+new Vector2(-.11f,-.07f)*rect.width,side*.64f,Hex(0x201536));
                } else Icon(card==Card.United ? Symbol.Flag : Symbol.Defeat,rect.center.x,rect.center.y,rect.width*.82f);
                return;
            }
            if(IsCavalrySchool(card)) { DrawIllustration(rect,cavalryCards,card-Card.Whip); return; }
            if(card==Card.LeaveNoTrace || IsSwordSchool(card)) { DrawIllustration(rect,swordCards,card-Card.Swallow); return; }
            int fieldTile=FieldCardTile(card);
            if(fieldTile>=0) { DrawIllustration(rect,fieldCards,fieldTile); return; }
            // Keep the serialized card IDs independent of atlas boundaries.
            if(card>=Card.DrawString && card<=Card.SunShot)
                GUI.DrawTextureWithTexCoords(rect,archerPower,CellUV(card-Card.DrawString,6,5,.015f));
            else if(card>=Card.Tumble && card<=Card.FillQuiver)
                GUI.DrawTextureWithTexCoords(rect,archerFlow,CellUV(card-Card.Tumble,4,4,.012f));
            else if(card>=Card.DrawBow && card<=Card.Stockpile)
                GUI.DrawTextureWithTexCoords(rect,archerManeuvers,CellUV(card-Card.DrawBow,4,3,.012f));
            else if(card>=Card.FlyingGeneral && card<=Card.HalberdShot)
                GUI.DrawTextureWithTexCoords(rect,archerTian,CellUV(card-Card.FlyingGeneral,3,2,.012f));
            else if(card>=Card.Lure && card<=Card.Restock)
                GUI.DrawTextureWithTexCoords(rect,archerArts,CellUV(card-Card.Lure,5,4,.016f));
            else if(card>=Card.PartingShot && card<=Card.ChaseWind) {
                int tile=card==Card.CloseShot && boosted ? 5 : (int)card-(int)Card.PartingShot;
                GUI.DrawTextureWithTexCoords(rect,archerTactics,CellUV(tile,3,2,.012f));
            } else if(card==Card.Immovable) GUI.DrawTexture(rect,immovableArt);
            else if(card==Card.FieryAssault) GUI.DrawTexture(rect,fieryAssaultArt);
            else if(card==Card.MountedArchery) GUI.DrawTexture(rect,mountedArcheryArt);
            else if(card>=Card.ShieldBash && card<=Card.ShieldAdvance) {
                GUI.DrawTextureWithTexCoords(rect,shieldTactics,CellUV((int)card-(int)Card.ShieldBash,3,2,.01f));
            } else if(card>=Card.HiddenBlade && card<=Card.Bulwark) {
                GUI.DrawTextureWithTexCoords(rect,shieldArts,CellUV((int)card-(int)Card.HiddenBlade,3,2,.01f));
            } else if(card>=Card.BitterRuse && card<=Card.StandFirm) {
                GUI.DrawTextureWithTexCoords(rect,shieldResolve,CellUV((int)card-(int)Card.BitterRuse,5,2,.015f));
            } else if(card>=Card.ReadMoves && card<=Card.BreakRanks) {
                GUI.DrawTextureWithTexCoords(rect,shieldManeuvers,CellUV((int)card-(int)Card.ReadMoves,3,2,.01f));
            } else if(card>=Card.Parry && card<=Card.PatientDefense) {
                GUI.DrawTextureWithTexCoords(rect,shieldCounters,CellUV((int)card-(int)Card.Parry,3,1,.01f));
            }
            else if(card<=Card.Charge)
                GUI.DrawTextureWithTexCoords(rect,chibiCards,CellUV((int)card,3,2,.013f));
            else if(card<Card.Thunder) Tile(rect,cardsA,(int)card-(int)Card.Wind,3);
            else if(card==Card.LeadCharge) GUI.DrawTexture(rect,leadChargeArt);
            else if(card==Card.LongRaid) GUI.DrawTexture(rect,longRaidArt);
            else if(card>=Card.CavalryCover && card<=Card.Courier)
                GUI.DrawTextureWithTexCoords(rect,cavalrySupportArt,CellUV((int)card-(int)Card.CavalryCover,3,1,.006f));
            else if(card>=Card.ReformRanks && card<=Card.Regroup)
                GUI.DrawTextureWithTexCoords(rect,chargeSupportArt,CellUV((int)card-(int)Card.ReformRanks,3,1,.006f));
            else if(card>=Card.ReinIn && card<=Card.SpurOn)
                GUI.DrawTextureWithTexCoords(rect,distanceToolsArt,CellUV((int)card-(int)Card.ReinIn,3,1,.006f));
            else if(card>=Card.MountedGuard && card<=Card.Recruit)
                GUI.DrawTextureWithTexCoords(rect,riderSupportArt,CellUV((int)card-(int)Card.MountedGuard,3,1,.006f));
            else Tile(rect,cardsB,(int)card-(int)Card.Thunder,3);
        }

        Tactic DisplayedCard(Card card) =>
            card==Card.ShieldSummon && campaign?.LegacyShieldAttack==true ? Battle.LegacyShieldSummon :
            campaign?.CardDetails(card) ?? CardInfo(card,DisplayVersion);
        string DisplayVersion => campaign?.RulesVersion ?? game?.RulesVersion ?? Battle.Version;
        int DisplayScale => Battle.ExpandedStats(DisplayVersion) ? Battle.Unit : 1;

        void InnateBadge(float x,float y)
        {
            Box(x,y,56,29,Gold);
            Box(x+1,y+1,54,27,Hex(0x075d52));
            Text(x,y-1,56,29,Tactic.InnateLabel,20,Paper,true,true);
        }

        void PaintCardFace(Card card,Rect r,float exposed,bool focus,bool inHand,bool bonus=false,int handIndex=-1,bool innate=false)
        {
            var c=DisplayedCard(card);
            float x=r.x, y=r.y, w=r.width, h=r.height;
            var frame=FrameFor(card);
            bool compact=inHand && !focus && exposed<w;
            // Reserve space for the tallest crest while keeping adjacent titles aligned.
            float art=h-112-Mathf.Max(0,h*10/136-10);
            Fill(r,frame.Paper);
            DrawCardArt(card,new Rect(x+3,y+3,w-6,art-3),inHand && bonus);
            DrawNameplate(card,new Rect(x,y+art,compact?exposed:w,compact?h-art:44),bonus);
            DrawRankBorder(card,r);
            float badge=Mathf.Max(48,w*.35f);
            Rect coin=new Rect(x+5,y+6,badge,badge);
            Color badgeColor=c.Unplayable?Hex(0x802c20):Ink;
            // Two steps around the number keep the four corners clear.
            CutBox(coin,Ink,6);
            PixelPanel(new Rect(coin.x+2,coin.y+2,badge-4,badge-4),Hex(0xffdb7b),badgeColor,6);
            Text(coin.x,coin.y-1,badge,badge,c.Unplayable?"×":(inHand?game.CostAt(handIndex):game?.BaseCost(card)??c.Cost).ToString(),Mathf.RoundToInt(badge*.62f),Paper,true,true);
            if(c.Temporary || c.Exhaust) {
                // Keep the seal visible on the exposed strip of an overlapping hand.
                bool narrow=exposed<badge+68;
                float left=narrow?x+4:x+exposed-60, top=narrow?coin.yMax+2:y+5;
                Box(left,top,56,29,Gold);
                Box(left+1,top+1,54,27,c.Temporary?Hex(0x802c20):Ink);
                Text(left,top-1,56,29,c.Temporary?Tactic.TemporaryLabel:Tactic.ExhaustLabel,20,Paper,true,true);
            }
            if(innate || (inHand && game.IsInnate(game.Hand,handIndex))) {
                bool narrow=exposed<badge+68;
                InnateBadge(narrow?x+4:x+exposed-60,(narrow?coin.yMax+2:y+5)+(c.Temporary || c.Exhaust?31:0));
            }
            Color title=bonus?Hex(0xffe244):frame.Title;
            if(compact) {
                float step=HandStep;
                string name=c.Name;
                if(card==Card.MassCharge) name="骑兵队\n冲锋！";
                else if(name.Length==3 && step<75) name=name.Insert(2,"\n").Insert(1,"\n");
                else if(name.Length>2 && (step<90 || name.Length*22>exposed-9)) name=name.Insert(2,"\n");
                int size=step<75?19:22;
                if(card==Card.MassCharge) size=Mathf.Min(size,(int)(exposed-9)/3);
                Text(x+5,y+art+6,exposed-9,h-art-16,name,size,title,true,true);
            } else {
                Text(x+8,y+art+1,w-16,42,c.Name,Mathf.Min(30,(int)(w-20)/c.Name.Length),title,true,true);
                string effect=c.Text;
                if(inHand) {
                    if(card==Card.Strike || card==Card.ShieldStrike) effect=$"造成 {game.Damage(card==Card.ShieldStrike ? game.ShieldPower : game.StrikePower+game.SoloBonus)} 点\n伤害";
                    if(IsSwordAttack(card)) {
                        game.SwordHits(card,null,out int first,out int second);
                        int hits=game.SwordHitsFor(card);
                        string damage=hits==2 && card!=Card.SwordWave ? $"{first}＋{second}" : first==second ? $"{first}×{hits}" : $"{first}＋{second}×{hits-1}";
                        effect="伤害 "+damage+"\n"+(card==Card.SwordWave ? (game.ComboPlayedThisTurn ? "本回合免费" : "连击后免费") :
                            card==Card.BambooBreak ? (game.ComboPlayedThisTurn ? $"已追加 {game.CombosThisTurn} 剑" : "每张连击＋1") :
                            card==Card.ChaseMoon ? (game.ComboPlayedThisTurn ? "抽 1 张牌" : "连击后抽 1") :
                            card==Card.LotusSong ? "击杀转移" :
                            IsForestStrike(card) ? ForestEffect :
                            card==Card.InsightStrike ? "再破绽 2 轮" : hits==2 ? "连续两剑" : $"连击 {hits} 次");
                    }
                    if(SingleSword(card)) {
                        string hint=c.Text.Substring(c.Text.IndexOf('\n')+1);
                        effect="伤害 "+game.SingleSwordDamage(card)+"\n"+hint;
                    }
                    if(card==Card.SwordStorm) effect=$"随机 {game.DiscardAttacks} 剑\n首剑伤害 {game.SingleSwordDamage(card)}";
                    if(card==Card.SwordChime) effect="每 3 张连击\n抽 1 张";
                    if(card==Card.SwordCourage) effect=game.BonusActive(card)?"本回合\n士气＋4":c.Text;
                    if(card==Card.Breeze && game.NoAttacksInHand) effect="无攻击牌\n抽 2 张";
                    if(card>=Card.DrawString && card<=Card.SunShot) {
                        if(IsBowAttack(card)) {
                            string note=card==Card.FeintShot?"保留弓力":card==Card.TwinEagles?"再中一敌":
                                card==Card.OpportunityShot?"击杀返弓力":game.PiercesGuard(card)?"无视防御":"弓力加倍";
                            effect=$"伤害 {game.ArrowDamage(card)}\n"+note;
                        } else if(card==Card.AwaitOpening) effect=$"防御 +{game.PowerGuard}\n保留弓力";
                        else if(card==Card.RelaxString) effect=$"消耗 {game.BowPower} 弓力\n抽 {game.BowPower/2} 张";
                        else if(card==Card.SteadyBreath) effect=$"弓力 +{game.PowerAfterGain(2)-game.BowPower}\n防御 +{game.SkirmishGuard}";
                        else if(card==Card.FallBackDraw) effect=$"距离 +{game.DistanceAfterGain(1)-game.Distance}\n弓力 +{game.PowerAfterGain(2)-game.BowPower}";
                        else if(card==Card.DrawString || card==Card.MoonBow || card==Card.PullString || card==Card.Nock || card==Card.HoldBreath) {
                            int gain=card==Card.MoonBow?6:card==Card.Nock?1:card==Card.HoldBreath?2:3;
                            int next=game.PowerAfterGain(gain);
                            string note=card==Card.PullString?"消耗 1 距离":card==Card.Nock?"抽 1 张":card==Card.HoldBreath?"未攻再加 2":
                                next==game.BowLimit?"满弦":$"蓄至 {next}/{game.BowLimit}";
                            effect=$"弓力 +{next-game.BowPower}\n"+note;
                        }
                    }
                    string clearDistance=game.KeepAttackDistance ? "保留距离" : "距离清零";
                    if(card==Card.HalberdShot) effect=$"直击 {game.ArrowDamage(card)}\n"+clearDistance;
                    if(card==Card.SunShot) effect=game.AtFullTension?$"全敌 {game.VolleyDamage(card)}\n无视防御":"需要满弦\n消耗全弓力";
                    else if(IsVolley(card)) {
                        string extra=card==Card.HighVolley ? clearDistance : card==Card.Hunt ? "每杀距离 +2" : "敌军全体";
                        effect=$"全敌伤害 {game.VolleyDamage(card)}\n"+(card==Card.ArrowRain ? "不消耗距离" : extra);
                    }
                    if(card==Card.RetreatingShot) effect=$"伤害 {game.ArrowDamage(card)}\n"+(game.Distance<3 ? $"距离 +{game.DistanceAfterGain(2)-game.Distance}" : "近身增距");
                    if(card==Card.ShedGuard) effect=$"清空 {game.Guard} 防御\n距离 +{game.DistanceAfterGain(game.DistanceFromGuard)-game.Distance}";
                    if(card==Card.Barrage) effect=game.Distance==0 ? "需要距离 1\n才可打出" : $"随机 {game.Distance} 箭\n首箭伤害 {game.ArrowDamage(card)}";
                    if(card==Card.RangeGuard) effect=$"防御 +{game.RangeGuardValue}\n距离 −{Mathf.Min(2,game.Distance)}";
                    if(card==Card.Roam && game.Roaming) effect=$"已生效\n还可抽 {game.RoamDrawsLeft} 张";
                    if(card==Card.TrialShot) effect=$"伤害 {game.ArrowDamage(card)}\n抽 1 张";
                    if(card==Card.Meteor && game.MeteorActive) effect=$"已生效\n还可抽 {game.MeteorDrawsLeft} 张";
                    if(card==Card.DoubleBack && game.MovedBothWays) effect="已增减距离\n抽 3 张";
                    if(card==Card.Bide && game.Distance==0) effect="距离为 0\n抽 2 张";
                    if(card==Card.Tumble || card==Card.QuickStep || card==Card.Hare) {
                        int gain=card==Card.Tumble?1:card==Card.QuickStep?2:3;
                        effect=$"距离 +{game.DistanceAfterGain(gain)-game.Distance}\n"+(card==Card.Tumble?"抽 1 张":card==Card.Hare?"抽 2 张":"抽 1 弃 1");
                    }
                    if(card==Card.Stockpile) effect=$"按结束距离\n粮草 +{game.ReserveGrain}";
                    if(card==Card.Skirmish) effect=$"防御 +{game.SkirmishGuard}\n距离 +{game.DistanceAfterGain(1)-game.Distance}";
                    if(card==Card.CoverShot) effect=$"获得 {game.CoverGuard} 点\n防御";
                    if(card==Card.DoubleShot) {
                        game.DoubleShotHits(null,out int arrow1,out int arrow2);
                        effect=(arrow1==arrow2 ? $"伤害 {arrow1} ×2" : $"伤害 {arrow1}＋{arrow2}")+(game.KeepAttackDistance ? "\n保留距离" : "\n每箭距离 −1");
                    }
                    if(card==Card.ArmorPiercer || card==Card.LastShot || card==Card.TurningShot) {
                        string detail=card==Card.ArmorPiercer ? (game.Distance>=6 ? "无视防御" : "距离 6 穿甲") :
                            card==Card.LastShot ? (game.Distance==0 ? "距离 +3" : "需距离为 0") : game.LostDistance ? "减距增强" : "减距后增强";
                        effect=$"伤害 {game.ArrowDamage(card)}\n"+detail;
                    }
                    if(card==Card.Sidestep) effect=(game.Distance%2==1 ? "距离 +1" : game.Distance>0 ? "距离 −1" : "距离不变")+"\n抽 1 张牌";
                    if(card==Card.PartingShot) effect=$"伤害 {game.ArrowDamage(card)}\n距离 +{game.DistanceAfterGain(1)-game.Distance}";
                    if(card==Card.QuickRetreat) effect=$"距离 +{game.DistanceAfterGain(2)-game.Distance}\n"+(game.BonusActive(card) ? "抽 1 张牌" : "近身抽牌");
                    if(card==Card.CloseShot) effect=$"伤害 {game.ArrowDamage(card)}\n"+(game.BonusActive(card) ? "近身增强" : "近身更强");
                    if(card==Card.LongShot) effect=game.Distance<game.DistanceCost(card) ? "需要距离 3\n才可打出" : $"伤害 {game.ArrowDamage(card)}\n"+(game.KeepAttackDistance ? "保留距离" : "距离 −3");
                    if(card==Card.ChaseWind && game.ChasingWind) effect=$"已生效\n还可抽 {game.WindDrawsLeft} 张";
                    if(card==Card.Snipe) effect=$"直击 {game.ArrowDamage(card)}\n距离 +{game.DistanceAfterGain(1)-game.Distance}";
                    if(card==Card.BowStrike) effect=$"伤害 {game.ArrowDamage(card)}\n"+(game.KeepAttackDistance ? "保留距离" : game.Distance>0 ? "距离 −1" : "距离 −0");
                    if(card==Card.BowGuard || card==Card.Guard || card==Card.SwordGuard) effect=$"获得 {game.GuardValue} 点\n防御";
                    if(card==Card.United) effect=$"防御 +{game.ShieldGuardValue}\n阵势 +2";
                    if(card==Card.ShieldGuard) effect=$"获得 {game.ShieldGuardValue} 点\n防御";
                    if(card==Card.HiddenBlade && game.Guard<2*game.Scale) effect=$"需要 {2*game.Scale} 防御\n抽 2 张牌";
                    if(card==Card.CoveredStrike) effect=$"伤害 {game.Damage(game.CoveredStrikeBase)}\n"+(game.ShieldCount>0?"盾兵掩护":"有盾兵增强");
                    if(card==Card.ReformShields && !game.BonusActive(card)) effect="抽 1 张牌\n无防御可取";
                    if(card==Card.GuardAssault) effect=game.Guard==0 ? "需要防御\n保留防御" : $"伤害 {game.Guard}\n保留防御";
                    if(card==Card.ShieldSummon && game.BulwarkActive) effect=$"召唤 {game.ShieldLife} 血\n回合初防 +{3*game.Scale}";
                    if(card==Card.ShieldBash) effect=game.Guard==0 ? "需要防御\n防御转伤害" : $"伤害 {game.Guard}\n清空防御";
                    if(card==Card.BloodShield) effect=$"失去 {game.Scale} 生命\n防御 +{game.BloodShieldGuard}";
                    if(card==Card.BackToWater) effect=$"防御 +{game.BackToWaterGuard}\n"+(game.Health<=game.HealthLimit/2 ? "背水生效" : "半血时增强");
                    if(card==Card.DesperateCounter) effect=$"全挡反击 {game.DesperatePower}\n"+(game.Health<=game.HealthLimit/4 ? "绝境生效" : $"{game.HealthLimit/4} 血时增强");
                    if(card==Card.DefyDeath) effect=$"伤害 {game.MissingLife}\n已损生命";
                    if(game.LifeCost(card)>0 && game.Health<=game.LifeCost(card)) effect=game.UnyieldingReady ?
                        "触发不屈\n"+effect.Split('\n')[1] : "生命不足\n需要不屈";
                    if(card==Card.ReadMoves) effect=$"防御 +{game.ShieldGuardValue}\n全挡下轮抽牌";
                    if(card==Card.Intimidate && game.IntimidateActive) effect="本回合\n已生效";
                    if(card==Card.ShieldReinforcements) effect=game.RiderCapacity==0 ? "三险占位\n暂无空位" :
                        $"召唤 {Mathf.Min(2,game.RiderCapacity)} 队\n回合初防 +{(game.BulwarkActive?3:1)*game.Scale}";
                    if(card==Card.ShieldCrash) effect=game.ShieldCount==0 ? "需要盾兵\n才可打出" :
                        $"盾兵 {game.ShieldCount} 队\n全敌伤害 {game.ShieldCrashPower}×{game.ShieldCount}";
                    if(card==Card.ShedArmor && game.Guard<3*game.Scale) effect=$"需要 {3*game.Scale} 防御\n粮草 +1";
                    if(card==Card.BreakRanks) effect=game.Guard<2*game.Scale ? $"需要 {2*game.Scale} 防御\n才可打出" : $"全敌伤害 {game.Guard/2}\n清空防御";
                    if(card==Card.Parry) effect=$"防御 +{game.ShieldGuardValue}\n全挡反击 {2*game.Scale}";
                    if(card==Card.Redirect && game.RedirectActive) effect="本回合\n已生效";
                    if(card==Card.ShieldSpikes) effect=$"防御 +{game.SpikeGuard}\n每击反伤 {game.Scale}";
                    if(card==Card.SideBySide) effect=$"盾兵 {game.ShieldCount} 队\n防御 +{game.SideBySideGuard}";
                    if(card==Card.Replenish) effect=game.CanReplenishBySummoning ? $"召唤一队\n{game.ShieldLife} 血盾兵" :
                        game.ShieldCount==0 ? "三险占位\n暂无空位" : game.ReplenishLife>0 ? $"盾兵合计\n恢复 {game.ReplenishLife} 血" : "盾兵生命\n已满";
                    if(card==Card.ShieldAdvance) effect=$"盾兵 {game.ShieldCount} 队\n各攻击一次";
                    if(card==Card.CavalryCover) effect=$"防御 +{game.CoverGuard}\n距离不变";
                    if(card==Card.GrainRaid) effect=$"粮草 +{game.RaidGrain}\n增距后增强";
                    if(card==Card.Courier) effect=$"抽 {game.CourierDraw} 张牌\n有骑兵增强";
                    if(card==Card.ReformRanks) effect=$"防御 +{game.ReformGuard}\n"+
                        (game.ChargedThisTurn ? $"距离 +{game.ReformDistance}" : "冲锋后增距");
                    if(card==Card.Plunder) effect=game.PlunderedThisTurn ? "本回合\n已夺粮" :
                        game.SpentDistanceThisTurn ? "粮草 +2\n每回合一次" : "先冲锋耗距\n粮草 +2";
                    if(card==Card.Regroup && !game.BonusActive(card)) effect="抽 2 张牌\n无后撤可取";
                    if(card==Card.ReinIn) effect=$"距离 −{game.DistanceCost(card)}\n防御 +{game.ReinGuard}";
                    if(card==Card.MountedGuard) effect=$"防御 +{game.MountedGuardValue}\n骑兵 {game.CavalryCount} 队";
                    if(card==Card.Forage) effect=game.ForagedThisTurn ? "本回合\n已使用" :
                        game.CavalryCount==0 ? "需要骑兵\n每队粮草 +1" : $"粮草 +{game.CavalryCount}\n每回合一次";
                    if(card==Card.Recruit) effect=game.RiderCapacity==0?"抽 2 张牌\n三险占位":game.BonusActive(card) ? "抽 2 张牌\n招 1 队骑兵" : "抽 2 张牌\n已有骑兵";
                    if(card==Card.Stronghold) effect=$"防御 +{game.StrongholdGuard}\n敌军力竭 1 轮";
                    if(IsCharge(card) && card!=Card.MassCharge)
                        effect=$"冲锋 {game.Damage(game.ChargePower(card))}"+(card==Card.SweepCharge ? "\n全体前排" : card==Card.Decapitate ? "\n孤骑越阵" : "\n距离清零");
                    if(IsCharge(card) && !game.ChampionUsed && game.Treasures.Contains(Treasure.ChampionSeal))
                        effect=(card==Card.MassCharge?"全军冲锋":$"冲锋 {game.Damage(game.ChargePower(card))}")+"\n留距抽一";
                    if(card==Card.Cavalry && (game.RiderArmor>0 || game.ParasolLevel==3))
                        effect=$"召唤 {game.NewRiderLife} 血\n回合初攻击";
                    if(card==Card.LoneGuard) effect=$"防御 +{(game.CavalryDefense(game.Lone ? 5 : 2))}\n孤骑时增强";
                    if(card==Card.LoneStrike) effect=$"伤害 {game.Damage((game.Lone?6:3)*game.Scale+game.SoloBonus)}\n孤骑时增强";
                    if(card==Card.Counter) effect=$"伤害 {game.Damage(game.CounterBase+game.SoloBonus)}\n增距后增强";
                    if(card==Card.DrawBow || card==Card.Conceal || card==Card.Retreat || card==Card.Whip || card==Card.Dust)
                        effect="距离 +"+(game.DistanceAfterGain(card==Card.Dust?3:1)-game.Distance);
                }
                int effectSize=w>=180 ? 24 : IsForestStrike(card) ? 18 : 21;
                Text(x+5,y+art+43,w-10,62,effect,FitLabel(effect,w-10,effectSize),Ink,true);
            }
        }

        void Paragraph(float x,float y,float w,float h,string message,int size,Color color)
        {
            style.wordWrap=true;
            Text(x,y,w,h,message,size,color,true);
            style.wordWrap=false;
        }

        internal static Rect TreasureSlot(int i,float top)
        {
            const float side=104, step=114;
            return new Rect(23+i%TreasureColumns*step,top+5+i/TreasureColumns*step,side,side);
        }

        internal void SelectTreasure(int i)
        {
            if(!Active || CurrentTab!=Tab.Treasures || i<0 || i>=game.Treasures.Count) return;
            selectedTreasure=i;
            inspection=Inspection.Treasure;
        }

        internal string TreasureDescription => game.Treasures.Count==0
            ? (game.LegacyLoot ? "第 2 轮结束时获得第一件宝物。" : "大型遭遇战胜利后有机会获得，也可向军需官兑换。")
            : game.TreasureLabel(game.Treasures[selectedTreasure]);

        void TreasureGrid(float top)
        {
            int count=game.Treasures.Count;
            bool wide=count>TreasureSlots;
            int cols=Mathf.Max(7,(count+1)/2);
            for(int i=0;i<(wide?cols*2:TreasureSlots);i++) {
                Rect cell=wide?new Rect(16+i%cols*(688/cols),top+12+i/cols*114,688/cols-4,104):TreasureSlot(i,top+7);
                bool filled=i<count, selected=filled && i==selectedTreasure;
                Color rim=selected?Hex(0xffdf83):filled?Gold:Rule;
                Fill(cell,rim);
                float inset=selected?4:2;
                Box(cell.x+inset,cell.y+inset,cell.width-2*inset,cell.height-2*inset,selected?Panel:Ink);
                if(!filled) {
                    Text(cell.x,cell.y,cell.width,cell.height,"◇",26,rim,true);
                    continue;
                }
                var item=game.Treasures[i];
                float size=Mathf.Min(66,cell.width-6);
                DrawTreasure(item,new Rect(cell.center.x-size/2,cell.y+39-size/2,size,size));
                Text(cell.x,cell.yMax-33,cell.width,30,TreasureTitles[(int)item],Mathf.Min(21,(int)(cell.width-4)/TreasureTitles[(int)item].Length),selected?Gold:Paper,true,true);
                if(Ready && Click(cell)) SelectTreasure(i);
            }
            Lines(36,top+241,648,38,TreasureDescription,24,count==0?Grey:Paper,true);
        }

        internal void PreviewReward(int index)
        {
            if(!Replaying && !Busy && campaign!=null && index>=0 && index<campaign.CardRewards.Count)
                selectedReward=index;
        }

        internal void ClaimReward()
        {
            if(Replaying || Busy || campaign==null || campaign.CardRewards.Count==0) return;
            string name=Cards[(int)campaign.CardRewards[selectedReward]].Name;
            ContinueRoute(selectedReward+1);
            if(campaign.OnMap) Notify("「"+name+"」已加入牌库");
        }

        bool HasDrops => campaign!=null && (campaign.DroppedTreasures.Count>0 || campaign.DroppedKit.HasValue);

        void DrawDrops(float top)
        {
            int treasures=campaign.DroppedTreasures.Count;
            int count=treasures+(campaign.DroppedKit.HasValue?1:0);
            float width=Mathf.Min(244,656f/count);
            for(int i=0;i<count;i++) {
                float x=360+(i-count*.5f)*width;
                Box(x+3,top,width-6,82,Panel);
                var icon=new Rect(x+9,top+5,72,72);
                string title,detail;
                if(i<treasures) {
                    var item=campaign.DroppedTreasures[i];
                    DrawTreasure(item,icon);
                    title=Battle.TreasureTitles[(int)item];
                    detail="宝物 · 已装备";
                } else {
                    var kit=campaign.DroppedKit.Value;
                    DrawKit(kit,icon);
                    title=Battle.KitNames[(int)kit];
                    detail=campaign.KitOverflow?"袋满未带走":"锦囊 · 已入袋";
                }
                Text(x+80,top+3,width-89,42,title,26,Gold,true,true);
                Text(x+80,top+42,width-89,34,detail,20,Paper,true);
            }
        }

        void Overlay()
        {
            if(Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.Escape) {
                CloseDialog();
                return;
            }
            Box(0,0,720,height,new Color(.025f,.06f,.07f,.85f));
            if(Inspecting) { InspectionPanel(); return; }
            if(rewardTools) { ReplayPanel(); return; }
            if(InReview && game.State!=Phase.Command) { ReviewResult(); return; }
            if(restart) { RestartPanel(); return; }
            if(!Replaying && campaign!=null && game?.State==Phase.Overrun) { DefeatReport(); return; }
            if(details) HandDetails();
            else if(help) {
                string[] tips={
                    game.Bitiguan && !game.LegacyBiti ? "奇数轮左翼开火，偶数轮右翼开火。缺阵不补射。\n三轮内破金甲救李有声。破阵下轮粮草 +2。\n小早川逢偶数轮进击，击败他即可过关。" :
                    game.LegacyBiti ? "距离 0～1 右翼射击，2 以上左翼射击。\n三轮内破金甲救李有声。破阵下轮距离 +2。\n小早川逢偶数轮进击，击败他即可过关。" :
                    game.GuardingPass ? $"守住六轮或击败崔乾祐。防御先挡伤害，\n每道险再挡一次余伤。破险后空出召唤格。\n崔乾祐逢偶数轮冲阵，基础伤害 {6*game.Scale}。" :
                    game.Sortie ? "前三轮首次冲锋追击崔乾祐，两翼齐攻。\n架桥依次消耗 3、2、1 粮草，续牌随机入堆。\n击败主将或打出鸣金归关，立即过关。" :
                    game.Tumu ? (game.DefendingArmy?$"点旗驰援，每轮一次，花 1 粮草和 2 距离。\n下轮起每轮五军加防 {3*game.Scale}，三千增距 2，神机\n全敌伤害 {3*game.Scale}。张辅挡致命一击。击败也先。":$"击败也先。天子在场，每轮士气 +2。\n每逢偶数轮两翼各围捕 {2*game.Scale} 点，先击破敌翼\n或用狐疑、力竭掩护天子。") :
                    game.Mobei ? $"霍去病每轮增距 3，满 6 直击左贤王 {game.HuoStrike} 点。\n第六轮后先行。同行获胜可得冠军侯印。\n远遁每轮 +2，冲锋 −2。满 16 过关无奖励。" :
                    game.LiMu ? (game.DefendingCamp?"坚守八轮，击败李牧另得 50 军功":"击败李牧")+"。救桓齮得黑鸦哨。\n本战洗入一张舍身相护，仅围杀时可用。\n每三轮补一翼。桓齮越伤越勇，直击李牧。" :
                    game.CutOff ? "断水绝道 · 每回合粮草 −2，整场士气 −5。\n坚守八轮可撤退，无奖励，随机失去一件宝物\n和一张非初始牌。击败张郃也能过关。" :
                    game.ScriptedEncounter ? game.Objective+"。\n"+game.EncounterRule :
                    game.Routed ? RumorRule+"击败全部溃兵即可获胜。" :
                    game.ScoutPursuit ? game.ScoutRule+"\n拦下 1 队得 10 军功，2 队得 20。全歼两队得 25，三队得 30。拦下至少一队可选牌，两队起有机会获得锦囊。" :
                    game.ZhaoScouts ? ScoutWarning+"两轮内全歼可获 20 军功。" :
                    game.ZhaoVanguard ? game.VanguardRule+"击败所有先锋即可获胜。" :
                    game.Boss.HasOrders && game.Boss.IsTiger ?
                        "扑咬击伤我方主将时，抽牌堆加入两张受伤。\n利爪每击 10 点，连击两次，不加受伤。\n潜伏后闪避下一击，至下次敌方行动前。" :
                    game.Boss.HasOrders && game.Boss.IsBear ?
                        "熊掌击伤我方主将后，下回合无法出牌。\n蓄力后重击造成两倍基础伤害，不会击晕。\n重击后喘息一轮，再次使用熊掌。" :
                    game.TutorialWolf ? "击败野狼即可获胜。野狼每轮攻击一次，造成 10 点伤害。" :
                    game.Center.HasOrders && game.WolfPack ?
                        game.Objective+"。同伴阵亡后，小狼下一击翻倍。\n每只小狼只会扑击一次。"+(game.Leaderless?"":"狼王首轮召唤。\n每三轮群猎，存活小狼各多攻击一次。") :
                    game.Center.HasOrders && game.Bandits ?
                        game.Objective+"。山贼双刀连击两次。\n招架时停攻，受击存活则反击 10 点，最多两次。"+(game.Leaderless?"":"\n有部下时头领先鼓舞，反击不受士气影响。") :
                    game.Boss.HasOrders && game.Center.HasOrders ?
                        "击败先锋。中军架盾获得 20 防御。\n左军可掩护中军，右军可治疗其他友军。\n先锋蓄力后下一击基础伤害翻倍。" :
                    game.Boss.HasOrders ?
                        "击败斥候。蓄力当轮不攻击，\n下轮造成两倍基础伤害。" :
                    game.Boss.IsTiger ?
                        "凶虎扑咬击伤我方主将时，抽牌堆随机加入两张受伤。\n受伤无法打出，每张在手时士气 −1，离手即恢复。\n击败凶虎即可获胜，战后移除所有受伤。" :
                    game.Boss.IsBear ?
                        "击败巨熊。熊掌击伤我方主将后，下回合无法出牌。\n击晕时仍可用锦囊，需手动结束回合。\n击晕期间再次受伤不会延长击晕。" :
                    game.Marauders ?
                        "击败全部流寇。每人行动前清点人数，少于三人就\n召唤一名同伴，满三人则攻击。新援本轮待命。" :
                    game.ThiefEncounter ?
                        "先破路障。飞贼击伤我方主将后，从抽牌堆或弃牌堆\n随机偷一张牌，停手三轮后逃走。击败他可在战后\n追回这张牌，若他逃走则永久失去这张牌。" :
                    game.Objective+"即可获胜。"+(game.BossProtected && !game.Leaderless ? "中军存活时保护主将。" : "")+
                    (game.Bandits ? (game.Leaderless ? "\n山贼每次连砍两刀，每刀单独结算。" : "\n有部下时头领先鼓舞，士气加成每刀生效。") :
                        "\n攻击牌拖至敌军，防御等牌拖至战场即可。"),
                    $"每回合恢复 {(game.CutOff?1:3)} 粮草，抽 5 张牌。粮草不足时\n无法出牌。额外回合也会恢复粮草并抽牌。",
                    "回合末弃掉手牌，抽牌堆空时洗回弃牌。\n"+
                    "「"+Tactic.ExhaustLabel+"」"+Tactic.ExhaustRule+"\n"+
                    "「"+Tactic.TemporaryLabel+"」"+Tactic.TemporaryRule,
                    (game.LegacyMorale ? "旧版每点正士气使每次伤害 +1，每点负士气\n减伤 20%，向下取整。阵势按点增减防御。" :
                        $"士气每增减 1 点，每次伤害随之增减 {game.Scale} 点。\n阵势同样影响防御，伤害和防御最低为 0。")+
                    "\n敌军从左到右依次出击，主将最后进攻。",
                    (game.AllyCount==2 ? "友军占据两翼，只有中路可召唤。\n再次召唤只替换中路部队。" :
                        game.AllyPresent ? $"友军占左翼，可召唤 {game.RiderCapacity} 队。\n满员仅替换最早入场的部队。" :
                        $"最多三队骑兵，先到先承伤，满员替换最早一队。\n回合开始各攻击一次，普通伤害为距离 ×{game.Scale}。")+
                    (Campaign.CanCommandRecruits(game.RulesVersion) ? "\n主动出牌时，刚召唤的骑兵也可出击。" :
                        Campaign.HasMarauders(game.RulesVersion) ? "\n刚召唤的单位本回合不行动，骑兵仍可承伤。" : ""),
                    $"虎豹骑伤害为距离 ×{2*game.Scale}。后撤拉开距离，\n冲锋按距离 ×{3*game.Scale} 进攻，然后清空距离。",
                    "手牌最多 10 张，长按不动放大查看效果。\n拖至指定目标松开，无需目标时拖至战场即可。\n锦囊可拖至弃牌目标，宝物自动生效。"
                };
                if(game.Infantry) {
                    tips[3]="士气先计入基础两剑。阵势影响防御。\n伤害和防御最低为 0。\n敌军从左到右依次出击，主将最后进攻。";
                    tips[4]="连击每剑分别扣防和生命。青莲剑歌击杀转移。\n连绵不绝追加与第二剑等伤的攻击。\n剑意跨回合保留，下次攻击首剑用尽。";
                    tips[5]="士气作用于基础两剑，奇数时第一剑多 1 点。\n怒发冲冠只强化第一剑。每层闪避避开一次\n来袭，连击逐段计算，敌方行动结束后清空。";
                }
                if(game.Shield) {
                    tips[4]=$"盾阵使本回合阵势 +3。先打盾阵，\n再打防御，每张可从 {3*game.Scale} 防提升到 {6*game.Scale} 防。\n此前获得的防御不变。";
                    tips[5]=game.LegacyShieldAttack ? $"每队 {game.ShieldLife} 血，防御耗尽后按入场顺序承伤。\n下回合起每回合初攻击，基础伤害 {2*game.Scale}，\n受士气影响。满员替换最早一队。" :
                        $"每队 {game.ShieldLife} 血，防御耗尽后按入场顺序承伤。\n下回合起每队回合初防御 +{game.Scale}，不自动攻击。\n"+
                        (campaign.HasShieldArts ? "首次击败精英获得「万夫莫开」。" : "可用「盾墙推进」出击。");
                }
                if(game.Archer) {
                    tips[4]=$"每战开始距离 +3。攻击伤害 {game.Scale}，距离大于 2 时\n改为 {3*game.Scale}。攻击后距离 −1，最低为 0。\n打出骑射后，下回合起每回合初距离重置为 3。";
                    tips[5]="隐蔽消耗 1 粮草，距离 +1。精准消耗 2 粮草，\n本回合下一张攻击牌造成 1.5 倍伤害，\n向下取整。防御和隐蔽保留精准。";
                }
                if(game.FinalBoss) {
                    tips[0]="此敌不可击败。伤害计入终战伤害榜。\n首击 100，此后每轮翻倍。\n第八轮无视防御，免死仅一次。第九轮必死。";
                    tips[3]="攻击、部队出击和反伤都计入累计伤害。\n中军阵亡后回到主菜单，保留三关战绩。";
                }
                if(game.RiverFight) tips[0]=game.RiverRules;
                if(game.Yongwang) tips[0]=game.FerryObjective+"\n李白占左翼，只可召两队。\n"+game.FerryLoot;
                HelpPanel(tips);
            } else {
                bool won=game?.State==Phase.Held;
                bool escaped=game?.State==Phase.Escaped;
                bool next=campaign!=null && !restart && (won || escaped) && !campaign.Complete;
                string headline=restart?"重新出发？":won?"街亭告捷":"街亭失守";
                string reason=restart?"重开后将舍弃当前进度。":won?
                    "张郃败退，蜀军守住了山口。":
                    "我方溃退，山道失守。\n试试让骑兵替主将承伤。";
                if(campaign!=null && !restart) {
                    headline=!won?"行军受挫":campaign.Complete?"三关告捷":
                        campaign.Current!=Room.Boss?"遭遇战胜利":game.LiMu?(game.Boss.Alive?"秦营守住了":"宜安之战告捷"):campaign.Changping?"长平之战告捷":$"第 {campaign.Act} 关告捷";
                    reason=!won?"我方溃退，本次行军结束。":campaign.Complete?"张郃败退，粮车已穿过关口。":
                        campaign.Current==Room.Elite?"击退精英，下一战阵势 +1。":
                        campaign.Current==Room.Boss?"敌军退去，前路已开。":"敌军败退，可以继续行军。";
                }
                if(!restart && game?.Yiling==true) {
                    headline=YilingHeadline;
                    reason=YilingReport;
                } else if(!restart && game?.Yongwang==true) {
                    headline=game.FerryEnding;
                    reason=FerryReport;
                } else if(!restart && game?.Wujiang==true) {
                    headline=!won?"江岸失守":game.XiangFell?"乌江 · 空席":"霸王东渡";
                    reason=RiverSummary;
                    if(!riverDismissed && !Replaying && !InReview) { DrawRiverEnding(won); return; }
                } else if(!restart && campaign?.Recalled==true) {
                    headline="奉旨班师 · 通关";
                    reason="北伐军奉旨撤回，未与金兀术交锋。\n保留全部军功和宝物。";
                } else if(!restart && won && campaign?.Xiangfan==true && campaign.Current==Room.Boss) {
                    headline=campaign.FightingXuHuang?"徐晃败退":"襄樊之战告捷";
                    reason=campaign.FightingXuHuang ? "魏军已退，吕蒙却率兵袭来！\n重整军阵，迎战吕蒙。" :
                        campaign.EarnsFlood ? $"击败吕蒙，获得「水淹七军」！\n已加入牌库，对所有敌人造成 {game.FloodDamage} 点伤害。" :
                        "吕蒙败退，江岸的战事已平。";
                } else if(!restart && game?.Bitiguan==true) {
                    headline=!won?"退守开城":game.LiSaved?"应名归队":"碧蹄破阵";
                    reason=!won?"收旗，接伤兵过岭！":game.LiSaved?"军吏「李有声！」\n白马身后，有人应了一声「到！」":
                        "军吏又念了一遍李有声的名字。\n这回，无人回答。";
                } else if(!restart && game?.Tongguan==true) {
                    headline=PassTitle;
                    reason=PassEnding;
                } else if(!restart && won && game.HeldSummit) {
                    headline=campaign.Complete?"三关告捷":"街亭 · 坚守八轮";
                    reason=campaign.EventText;
                } else if(!restart && won && game.ZhangHe) {
                    headline=campaign.Complete?"三关告捷":"街亭告捷";
                    reason="张郃败退，街亭守住了。";
                } else if(!restart && won && campaign?.NorthernExpedition==true && campaign.Complete) {
                    reason="金兀术败退，北伐告捷。";
                } else if(!restart && won && game.Tumu) {
                    if(!tumuDismissed && !Replaying) { DrawTumuResult(); return; }
                    headline=TumuHeadline;
                    reason=TumuSummary+"\n"+TumuNote;
                } else if(!restart && game.Mobei && (won || escaped)) {
                    headline=escaped?"无功而返":game.SealedSummit?"封狼居胥":"大破匈奴";
                    reason="左贤王趁夜脱身。汉军收兵，继续行军。";
                    if(game.SealedSummit && !summitDismissed && !Replaying) { DrawSummit(); return; }
                } else if(!restart && escaped && game.ScriptedEncounter) {
                    headline=game.EncounterName+"撤离";
                    reason=game.Report;
                } else if(!restart && game.ScoutPursuit && (won || escaped)) {
                    headline=won ? "全歼赵军斥候" : game.ScoutKills>0 ? "拦截部分斥候" : "斥候全部逃脱";
                    reason=game.ScoutResult+"。本战无奖励。";
                } else if(!restart && escaped && game.ZhaoScouts) {
                    headline="赵军斥候逃脱";
                    reason="斥候已向赵军报信，本战无奖励。\n接下来三场战斗，开局阵势 −1。";
                } else if(!restart && escaped) {
                    headline="飞贼逃走";
                    reason=$"永久失去「{game.StolenName}」，本战未获军功。\n可以继续行军。";
                } else if(!restart && won && game.StolenCard.HasValue) {
                    reason=$"已追回「{game.StolenName}」，下场战斗可用。";
                }
                if(campaign!=null && campaign.Reward>0)
                    reason+=$"\n军功 +{campaign.Reward}";
                if(campaign!=null && campaign.CardRewards.Count>0) RewardPanel(headline);
                else ResultPanel(headline,reason,next);
            }
        }
    }
}
