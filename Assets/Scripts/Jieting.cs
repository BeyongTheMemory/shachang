using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting : MonoBehaviour
    {
        static readonly Color Ink = Hex(0x152427), Panel = Hex(0x203437), Paper = Hex(0xf1e3c5),
            Gold = Hex(0xe6bd74), Grey = Hex(0xa9b9b2), Jade = Hex(0x73c2aa),
            Red = Hex(0xb34530), Coral = Hex(0xff9577), Rule = Hex(0x51615a);
        static Color Hex(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        Battle game;
        Font body;
        Rect pressed;
        GUIStyle style;
        Texture2D atlas, terrain, illustrations, guardCard, statusIcons, treasureIcons, kitIcons, pileIcons;

        bool awaitingReturn;
        RunAction[] replay;
        int cursor;
        float wait;
        string code="", codeHint="";
        GUIStyle inputStyle;
        internal bool Replaying => replay!=null;
        bool Busy => field.Moving || Riding || field.Withdrawing || field.Falling || awaitingReturn;
        internal enum Tab { Action, Kits, Treasures }
        internal Tab CurrentTab { get; private set; }
        internal float PanelTop => height-364;
        internal float HandTop => PanelTop+12;
        const float FieldTop=68;
        internal Rect Arena => new Rect(0,FieldTop,Width,PanelTop-208-FieldTop);
        const int TreasureColumns=5, TreasureSlots=2*TreasureColumns;
        int selectedTreasure;
        bool Riding => field.Riding;
        Battlefield field;
        internal Battle Game => game;
        internal Battlefield Field => field;
        internal bool PreviewClock;
        bool details;
        string impact, order;
        bool Modal => help || restart || details || Inspecting || game.State!=Phase.Command;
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
            Application.targetFrameRate = 60;
#if UNITY_STANDALONE && !UNITY_EDITOR
            // Unity can restore the last window size from the old landscape build.
            if (Screen.width > Screen.height)
                Screen.SetResolution(405, 720, FullScreenMode.Windowed);
#endif
            body = Resources.Load<Font>("JietingSC");
            atlas=Resources.Load<Texture2D>("Jieting/Atlas");
            terrain=Resources.Load<Texture2D>("Jieting/Field");
            illustrations=Resources.Load<Texture2D>("Jieting/CavalryCards");
            guardCard=Resources.Load<Texture2D>("Jieting/GuardCard");
            statusIcons=Resources.Load<Texture2D>("Jieting/Status");
            kitIcons=Resources.Load<Texture2D>("Jieting/Kits");
            treasureIcons=Resources.Load<Texture2D>("Jieting/Treasures");
            pileIcons=Resources.Load<Texture2D>("Jieting/Piles");
            field=new GameObject("Jieting").AddComponent<Battlefield>();
            field.transform.SetParent(transform,false);
            field.Setup(GetComponent<Camera>());
            StartBattle(NextSeed());
        }

        internal void OpenRestart() => restart=true;

        internal void StartBattle(int seed,string version=Battle.Version)
        {
            game = new Battle(seed,version);
            field.ResetFormation(game);
            ResetBars();
            selected=selectedKit=-1;
            help = restart = details = false;
            CurrentTab=Tab.Action;
            selectedTreasure=0;
            CloseInspection();
            ClearPointer();
            replay=null;
            cursor=0;
            code=codeHint="";
            awaitingReturn=false;
            pressed=default;
            until = 0;
        }

        static void Fill(Rect r, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        static void Box(float x,float y,float w,float h,Color color) => Fill(new Rect(x,y,w,h),color);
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
            Fill(r,strong ? (hover ? Hex(0xcc583d) : Red) : (hover ? Rule : Panel));
            Text(x,y,w,h,label,27,strong ? Color.white : Paper,true);
            return enabled && Click(r);
        }

        const float Width = 720, MinHeight = 1280;
        float height;

        void OnGUI()
        {
            if (style == null) style = new GUIStyle { richText = false };
            Rect area = Screen.safeArea;
            if (area.width <= 0 || area.height <= 0) return;
            float scale = Mathf.Min(area.width / Width, area.height / MinHeight);
            height = Mathf.Min(1640, area.height / scale);
            var origin = new Vector3(area.center.x - Width * scale / 2,
                Screen.height - area.center.y - height * scale / 2, 0);
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one * scale);
            if (Event.current.type == EventType.MouseDown) pressed = default;
            Box(0,0,Width,height,Ink);

            Rect arena=Arena;
            float bottom=arena.yMax;
            field.Resize(arena.height);
            var e=Event.current;
            if(e.button==0 && HandlePointer(e.type,e.mousePosition)) e.Use();
            Header();
            Ground(arena.y,arena.height);
            Player(bottom);
            Tabs(bottom+132);
            Lacquer(PanelTop,279);
            switch(CurrentTab) {
                case Tab.Action: Hand(HandTop); break;
                case Tab.Kits: Kits(); break;
                case Tab.Treasures: TreasureGrid(PanelTop); break;
            }
            Footer();
            if(Modal && !Busy) Overlay();
            if(dragging && e.type==EventType.Repaint) DrawAim();
            if(e.rawType==EventType.MouseUp) pressed=default;
            if(e.type!=EventType.KeyDown) return;
            if(e.keyCode==KeyCode.Escape) {
                if(pointing) { AbortPointer(); return; }
                if(Inspecting) CloseInspection();
                else if(Modal) help=restart=details=false;
                else if(Targeting || ChoosingKit) CancelSelection();
                else SwitchTab(Tab.Action);
                return;
            }
            if(!Ready || pointing) return;
            int idx=e.keyCode-KeyCode.Alpha1;
            if(e.keyCode==KeyCode.Alpha0) idx=9;
            if(CurrentTab==Tab.Action && idx>=0 && idx<game.Hand.Count) Issue(idx);
            if(e.keyCode==KeyCode.Space) EndTurn();
        }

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
            if(NeedsTarget(game.Hand[index])) {
                selected=index;
                until=0;
                return;
            }
            if(!Targeting) PlayCard(index,null);
        }

        internal void CancelSelection()
        {
            selected=selectedKit=-1;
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
            } else Notify(KitDescription(kit));
        }

        internal void Target(Enemy enemy)
        {
            if(!Ready || !Targeting) return;
            if(!game.CanTarget(game.Hand[selected],enemy)) {
                Notify(enemy==game.Boss && game.Center.Alive ? "中军保护张郃，先击破中军" : "无法选择该目标");
                return;
            }
            PlayCard(selected,enemy);
        }

        void PlayCard(int index,Enemy target)
        {
            Card card=game.Hand[index];
            if(!game.Commit(index,target)) return;
            CancelSelection();
            if(IsAttack(card) && (card!=Card.Elite || game.Riders.Exists(r=>r.Elite))) {
                BeginAction(false,Cards[(int)card].Name);
            } else {
                int count=game.Hand.Count;
                game.Resolve();
                var move=Cards[(int)card];
                if(card==Card.Guard) {
                    if(game.Guard>0) field.Defend();
                    Notify($"防御 +{game.GuardValue}   ·   当前防御 {game.Guard}");
                } else if(card==Card.Draw) Notify($"抽到 {game.Hand.Count-count} 张 · 手牌 {game.Hand.Count}/{HandLimit}");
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
            CurrentTab=Tab.Action;
            if(game.EnemyActs) BeginAction(true,"魏军进攻 · "+game.Incoming+" 伤害");
            else {
                ResolveRound();
                TurnBegan();
            }
        }

        void TurnBegan()
        {
            awaitingReturn=false;
            until=0;
            if(game.State!=Phase.Command && !(game.Boss.Health==0 && game.LastRiderDamage>0)) return;
            bool openingAttack=game.LastRiderDamage>0 && game.Riders.Count>0;
            field.BeginTurn(game.Guard>0,openingAttack);
            if(game.IsExtraTurn) Notify("动如雷霆 · 额外回合");
            else if(game.Loot!=null) {
                Notify(game.Loot);
                until+=openingAttack?1.5f:.6f;
            }
        }

        internal bool LoadCode(string input)
        {
            if(!RunAction.TryRead(input,out int seed,out var commands,out var version)) return false;
            StartBattle(seed,version);
            if(commands.Length>0) {
                replay=commands;
                wait=.55f;
            }
            return true;
        }

        void ReplayStep(float dt)
        {
            if(!Replaying || Busy) return;
            if(cursor>=replay.Length) {
                replay=null;
                Notify("回放结束");
                return;
            }
            wait-=dt;
            if(wait>0) return;
            wait=.65f;
            var action=replay[cursor++];
            switch(action.Kind) {
                case 'P': PlayCard(action.Index,action.Pick<0?null:game.Enemies[action.Pick]); break;
                case 'K':
                    string name=KitNames[(int)game.Bag[action.Index]];
                    game.UseKit(action.Index,action.Pick);
                    Notify("使用锦囊 · "+name);
                    break;
                case 'E': FinishTurn(); break;
            }
        }

        void BeginAction(bool enemy,string name)
        {
            until=0;
            order=name;
            impact=null;
            field.March(enemy,game.Pending);
        }

        void Update()
        {
            if(!PreviewClock) Advance(Time.unscaledDeltaTime);
        }

        internal void Advance(float dt)
        {
            TickBars(dt);
            if(!field.Step(dt)) {
                if(awaitingReturn && !field.Moving) TurnBegan();
                ReplayStep(dt);
                return;
            }
            if(field.EnemyTurn) {
                int previous=game.Health;
                int blocked=Mathf.Min(game.Guard,game.Incoming);
                int riders=game.Incoming-blocked;
                ResolveRound();
                awaitingReturn=true;
                if(!field.Moving) TurnBegan();
                int loss=previous-game.Health;
                impact=loss>0?"中军 −"+loss:riders>0?"骑兵 −"+riders:"防住了！";
                if(blocked>0) impact="抵消 "+blocked+(riders>0?"  "+impact:"");
            } else {
                Enemy foe=game.PendingTarget;
                int previous=foe.Health;
                game.Resolve();
                enemyHits[(int)foe.Slot]=new HitBar(previous,foe.Health);
                field.ShowImpact();
                impact=foe.Name+" −"+(previous-foe.Health)+(foe.Alive?"":"  击破");
            }
        }

        // Source rectangles in the original illustration. Only artwork is
        // sampled; every number, cost, effect and hit target follows game state.
        void Art(float x,float y,float w,float h,float sx,float sy,float sw,float sh)
        {
            GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),atlas,
                new Rect(sx/916,(1717-sy-sh)/1717,sw/916,sh/1717));
        }
        void Lacquer(float y,float h)
        {
            Art(0,y,720,h,404,3,328,82);
            Box(0,y,720,2,Gold);
            Box(0,y+h-2,720,2,Gold);
        }
        void Header()
        {
            Lacquer(0,68);
            if(Button(8,6,110,56,"军略",false,Active)) help=true;
            if(Replaying) {
                if(Button(602,6,110,56,"接管",true)) replay=null;
            } else if(Button(602,6,110,56,"重开",false,Active)) OpenRestart();
            string label=$"街亭  ·  第 {game.Round} / {Limit} 轮";
            if(game.ScoutRounds>0) label+="   斥候 "+game.ScoutRounds;
            if(game.ExtraTurns>0 || game.IsExtraTurn)
                label+=game.ExtraTurns>0?"   追加 × "+game.ExtraTurns:"   额外回合";
            if(Targeting) {
                var card=game.Hand[selected];
                label=Cards[(int)card].Name+" · 选择目标";
                if(IsAttack(card) && game.Center.Alive) label+="  先破中军可攻张郃";
            }
            if(ChoosingKit) label=KitDescription(game.Bag[selectedKit]);
            if(FieldDrag) label="拖到战场松开，移出战场取消";
            if(field.Moving) label=order;
            else if(Riding) label="骑兵突击 · 伤害 "+game.LastRiderDamage;
            else if(Time.unscaledTime<until && !Modal) label=notice;
            Text(120,0,464,68,label,label.Length>16?22:27,Gold,true,true);
        }

        internal Vector2 EnemyBarPosition(Slot slot)
        {
            Vector2 p=field.EnemyPosition(slot);
            float clearance=slot==Slot.Left || slot==Slot.Right ? 115 : 106;
            p.y=Mathf.Max(6,p.y-clearance*field.UnitScale-66);
            return p;
        }

        // The same overhead plate and soldiers accept taps and card drops.
        internal Rect EnemyHitArea(Enemy enemy)
        {
            Vector2 p=EnemyBarPosition(enemy.Slot);
            float bottom=field.EnemyPosition(enemy.Slot).y+4;
            return Rect.MinMaxRect(p.x-99,p.y-3,p.x+99,bottom);
        }

        void EnemyPanel(Enemy enemy,float top)
        {
            var pulse=EnemyHit(enemy.Slot);
            Vector2 plate=EnemyBarPosition(enemy.Slot)+pulse.Shake;
            float x=plate.x, y=top+plate.y;
            int hp=pulse.Shown(enemy.Health);
            bool allowed=Targeting && game.CanTarget(game.Hand[selected],enemy);
            bool protectedBoss=enemy==game.Boss && EnemyHit(Slot.Center).Shown(game.Center.Health)>0;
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
            Box(left-2,y-2,w+4,65,allowed?Hex(0xffdc76):locked?Rule:Hex(0xa17d4c));
            Box(left,y,w,61,Ink);
            Box(left+2,y+2,w-4,28,Hex(0x482824));
            HealthFill(new Rect(left+2,y+2,w-4,28),enemy.Health,enemy.MaxHealth,pulse,true);
            if(locked) Box(left,y,w,30,new Color(0,0,0,.46f));
            BarLabel(left+7,y,65,enemy.Name,23,pulse.Visible);
            BarLabel(left+72,y,102,$"{hp}/{enemy.MaxHealth}",22,pulse.Visible);
            if(hp==0) {
                Text(left,y+30,w,31,"击破",22,Gold,true,true);
                return;
            }
            string intent=locked ? "受护 · "+enemy.Intent : enemy.Intent;
            if(game.ScoutRounds>0 && !locked) intent+="  下轮"+enemy.Forecast;
            if(protectedBoss) Art(left+4,y+32,24,27,239,1191,47,52);
            else if(enemy.Attacking && game.ScoutRounds==0) Art(left+12,y+33,23,24,222,131,47,48);
            float inset=protectedBoss ? 25 : 0;
            Text(left+inset,y+30,w-inset,31,intent,game.ScoutRounds>0 || locked?19:22,
                locked?Grey:enemy.Attacking?Paper:Jade,true);
            if(Ready && !ChoosingKit && Click(hit)) {
                if(Targeting) Target(enemy);
                else Notify($"{enemy.Name} · 士气 {enemy.Morale} · "+(protectedBoss?"中军保护":enemy.Intent));
            }
        }

        void Ground(float y,float h)
        {
            Rect arena=new Rect(0,y,720,h);
            GUI.DrawTexture(arena,terrain,ScaleMode.StretchToFill,false);
            GUI.DrawTexture(arena,field.Image);
            if(field.Moving && field.ImpactAge<0) Dust(y,h);
            foreach(var enemy in game.Enemies) if(ShowEnemy(enemy)) EnemyPanel(enemy,y);
            DrawRiders(y);
            Vector2 hero=HeroBarPosition+HeroHit.Shake;
            float barY=y+hero.y;
            Box(hero.x-40,barY,80,12,Ink);
            HealthFill(new Rect(hero.x-38,barY+2,76,8),game.Health,MaxHealth,HeroHit,false,true);
            if(field.Moving && field.ImpactAge>=0 && field.ImpactAge<.86f) {
                float age=field.ImpactAge;
                float contact=y+h*field.TargetY;
                Sparks(contact-28,age);
                float x=field.TargetX, top;
                if(field.EnemyTurn) {
                    // The centre may stay home while the flanks attack.
                    // Float beside the hero, clear of all returning plates.
                    x=554;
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
                Text(left,top,430,60,impact,px,Hex(0xffee8d),true,true);
            }
        }

        void Dust(float y,float h)
        {
            float progress=field.AdvanceFraction;
            float dir=field.EnemyTurn?1:-1;
            float start=field.EnemyTurn ? field.EnemyLine : field.PlayerY;
            float pos=y+h*Mathf.Lerp(start,field.TargetY,progress);
            for(int i=0;i<18;i++) {
                float phase=Mathf.Repeat(i*.37f+field.TimeInAction*3,1);
                float x=Mathf.Lerp(360,field.TargetX,progress)+(i%2==0?1:-1)*(50+phase*(i%5)*10);
                float radius=3+phase*10;
                Box(x,pos-dir*(50+phase*36),radius,radius*.74f,
                    new Color(.98f,.83f,.58f,(1-phase)*.50f*4*progress*(1-progress)));
            }
        }

        void Sparks(float y,float age)
        {
            if(age>.35f) return;
            float t=age/.35f;
            for(int i=0;i<28;i++) {
                float angle=i*2.4f;
                float x=field.TargetX-58+(i%4)*39+Mathf.Cos(angle)*t*48;
                float top=y+Mathf.Sin(angle)*t*35-t*22;
                Box(x,top,6-4*t,8-6*t,new Color(1,.78f+.2f*(i%2),.36f,1-t));
            }
        }
        void Player(float y)
        {
            Lacquer(y,132);
            Art(0,y,154,132,0,1096,194,168);
            bool hasStatus=game.Morale!=0 || game.FormationBonus!=0 || game.Distance!=0;
            float healthY=y+(hasStatus?35:66);
            Text(174,healthY-28,190,56,$"中军  {game.Health} / {MaxHealth}",27,Paper,false,true);
            // Leave room for the shield so gaining guard never shortens the health bar.
            Vector2 hp=new Vector2(365,healthY-13)+HeroHit.Shake;
            Box(hp.x,hp.y,242,27,Gold);
            Box(hp.x+2,hp.y+2,238,23,Ink);
            HealthFill(new Rect(hp.x+3,hp.y+3,236,21),game.Health,MaxHealth,HeroHit,false);
            if(game.Guard>0) {
                Art(616,healthY-23,42,46,239,1191,47,52);
                Text(662,healthY-28,55,56,game.Guard.ToString(),29,Gold,false,true);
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
                if(game.Distance!=0) Text(x,y+70,152,52,"距离  "+game.Distance,26,Gold,false,true);
            }
            if(Active && Click(new Rect(0,y,720,132))) details=true;

        }

        void Status(float x,float y,int icon,string label,int value)
        {
            GUI.DrawTextureWithTexCoords(new Rect(x,y,52,52),statusIcons,new Rect(icon*.5f,0,.5f,1));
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
            for(int i=0;i<3;i++) {
                Tab tab=(Tab)i;
                bool active=tab==CurrentTab;
                Rect r=TabRect(tab);
                if(dragging && ((Discarding && tab==Tab.Kits) || (Targeting && tab==Tab.Action))) continue;
                Fill(r,active?Paper:Hex(0x897a5b));
                Box(r.x+2,r.y+2,r.width-4,r.height-4,active?Hex(0xf0bf65):Hex(0x103634));
                if(active) {
                    Box(r.x+5,r.y+4,r.width-10,2,Paper);
                    Box(r.x+5,r.yMax-6,r.width-10,2,Hex(0xb6792c));
                }
                string label=tab==Tab.Action?"行动":tab==Tab.Kits?"锦囊":"宝物";
                Text(r.x,r.y,r.width,r.height,label,31,active?Ink:Paper,true,true);
                if(Ready && Click(r)) SwitchTab(tab);
            }
        }

        internal Rect KitSlot(int i) => new Rect(17+i*232,PanelTop+13,222,253);

        void DrawKit(Kit kit,Rect r)
        {
            int id=(int)kit;
            GUI.DrawTextureWithTexCoords(r,kitIcons,new Rect((id%2)*.5f,id<2?.5f:0,.5f,.5f));
        }

        void Kits()
        {
            for(int i=0;i<BagCapacity;i++) {
                Rect r=KitSlot(i);
                bool filled=i<game.Bag.Count;
                bool focus=i==selectedKit || (pointing && kitSource && sourceIndex==i);
                GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                    focus?Hex(0x334336):Hex(0x092827),0,11);
                GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                    focus?Paper:filled?Gold:Rule,focus?5:2,11);
                if(filled) {
                    var kit=game.Bag[i];
                    DrawKit(kit,new Rect(r.x+37,r.y+4,148,148));
                    Box(r.x+9,r.y+152,204,45,Gold);
                    Text(r.x,r.y+152,r.width,45,KitNames[(int)kit],28,Ink,true,true);
                    string effect=kit==Kit.BrickForJade?"弃一抽三":KitEffects[(int)kit];
                    Text(r.x,r.y+198,r.width,50,effect,25,Paper,true);
                } else {
                    GUI.color=new Color(1,1,1,.15f);
                    DrawKit(Kit.Rations,new Rect(r.x+48,r.y+28,126,126));
                    GUI.color=Color.white;
                    Text(r.x,r.y+154,r.width,55,"空位",26,Grey,true);
                }
            }
        }

        // Hit each exposed strip once. Holding lifts the complete card on top.
        internal Rect HandRect(int index,float top)
        {
            int count=game.Hand.Count;
            float step=count<=HandSize?144:576f/(count-1);
            float relative=index-(count-1)*.5f;
            float arc=count>HandSize ? 11*Mathf.Pow(2*relative/(count-1),2)-8 : 0;
            return new Rect(290+relative*step,top+5+arc,140,244);
        }

        float Lift => game.Hand.Count>HandSize?50:5;

        internal int HandHit(Vector2 point,float top)
        {
            if(selected>=0 && HandRect(selected,top-Lift).Contains(point)) return selected;
            for(int i=game.Hand.Count-1;i>=0;i--)
                if(i!=selected && HandRect(i,top).Contains(point)) return i;
            return -1;
        }

        void Hand(float top)
        {
            bool compact=game.Hand.Count>HandSize;
            int focus=dragging && kitSource ? hoverCard : pointing && !kitSource ? sourceIndex : selected;
            for(int i=0;i<game.Hand.Count;i++) {
                if(i!=focus) PaintHandCard(i,top,compact,false);
            }
            if(focus>=0 && focus<game.Hand.Count) PaintHandCard(focus,top,compact,true);
            if(game.Hand.Count==0 && Active) Text(0,top,720,240,"手牌已用尽，结束回合以补充。",27,Grey,true);
        }

        void Footer()
        {
            float bar=height-85;
            Lacquer(bar,85);
            if(FieldDrag && kitSource) {
                Text(0,bar,720,85,KitDescription(game.Bag[selectedKit]),27,Gold,true,true);
                return;
            }
            if(ChoosingKit) {
                if(Discarding) {
                    string hint=dragging?"松开弃牌，移出手牌区取消":"点选 1 张手牌弃掉，抽 3 张";
                    Text(8,bar,524,85,hint,26,Gold,true,true);

                } else {
                    Text(0,bar,370,85,KitDescription(game.Bag[selectedKit]),24,Gold,true);
                    if(Button(379,bar+9,158,67,"确认使用",true)) UseSelectedKit();
                }
                if(Button(548,bar+9,158,67,"取消")) CancelSelection();
                return;
            }
            float step=123f/MaxGrain;
            for(int i=0;i<MaxGrain;i++) {
                float x=9+i*step;
                GUI.color=i<game.Grain ? Color.white : new Color(.45f,.5f,.48f,.55f);
                Art(x,bar+22,step-2,40,18,1629,63,64);
                GUI.color=Color.white;
            }
            Text(139,bar,124,85,$"粮草 {game.Grain}/{MaxGrain}",25,game.Grain>0?Paper:Coral,false,true);
            if(Targeting) {
                if(Button(304,bar+6,405,73,"取消选择",true)) CancelSelection();
                return;
            }
            PileButton(Inspection.Draw,bar);
            PileButton(Inspection.Discard,bar);
            Rect button=new Rect(478,bar+6,231,73);
            Art(button.x,button.y,button.width,button.height,625,1619,276,86);
            if(!Active) Box(button.x,button.y,button.width,button.height,new Color(.07f,.10f,.10f,.53f));
            if(Active && Click(button)) EndTurn();
        }

        void PaintHandCard(int i,float top,bool compact,bool focus)
        {
            Rect r=HandRect(i,top);
            if(focus) r.y-=Lift;
            float exposed=compact && i<game.Hand.Count-1 && !focus ? 576f/(game.Hand.Count-1) : r.width;
            PaintCardFace(game.Hand[i],r,exposed,focus,true);
            bool blocked=Ready && !Discarding && game.Blocked(i)!=null;
            if(blocked || ((Targeting || FieldDrag || (dragging && Discarding && hoverCard>=0)) && !focus)) Fill(r,new Color(.07f,.12f,.14f,.40f));
            if(Discarding && (!dragging || focus)) {
                Box(r.x+4,r.y+82,54,35,Red);
                Text(r.x+4,r.y+82,54,35,"弃牌",21,Color.white,true,true);
            }
            if(focus) {
                Box(r.x,r.y,r.width,5,Gold); Box(r.x,r.yMax-5,r.width,5,Gold);
                Box(r.x,r.y,4,r.height,Gold); Box(r.xMax-4,r.y,4,r.height,Gold);
            }
        }

        void DrawCardArt(Card card,Rect rect)
        {
            if(card==Card.Guard) {
                GUI.DrawTexture(rect,guardCard,ScaleMode.StretchToFill);
                return;
            }
            int cell=(int)card;
            GUI.DrawTextureWithTexCoords(rect,illustrations,
                new Rect((cell%5)*.2f+.005f,.75f-(cell/5)*.25f+.006f,.19f,.238f));
        }

        void PaintCardFace(Card card,Rect r,float exposed,bool focus,bool inHand)
        {
            var c=Cards[(int)card];
            float x=r.x, y=r.y, w=r.width, h=r.height;
            float art=h-112;
            Box(x,y,w,h,focus?Gold:Hex(0xaa723d));
            Art(x+2,y+2,w-4,h-4,227,1569,92,14);
            Art(x+2,y+h-10,w-4,8,7,1584,174,11);
            Art(x+2,y+art+3,6,h-art-13,5,1469,7,114);
            Art(x+w-8,y+art+3,6,h-art-13,179,1469,7,114);
            DrawCardArt(card,new Rect(x+2,y+2,w-4,art));
            float badge=Mathf.Max(48,w*.35f);
            Rect coin=new Rect(x+2,y+2,badge,badge);
            GUI.DrawTexture(coin,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Gold,0,badge/2);
            GUI.DrawTexture(new Rect(coin.x+3,coin.y+3,badge-6,badge-6),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,Hex(0x075440),0,badge/2);
            Text(coin.x,coin.y-1,badge,badge,game.Cost(card).ToString(),Mathf.RoundToInt(badge*.62f),Paper,true,true);
            Box(x+4,y+art+2,w-8,1,Gold);
            if(exposed<w) {
                string name=c.Name;
                if(name.Length>4) name="骑兵队\n冲锋！";
                else if(name.Length==3 && exposed<75) name=name.Insert(2,"\n").Insert(1,"\n");
                else if(name.Length>2 && exposed<90) name=name.Insert(2,"\n");
                Text(x+2,y+art+6,exposed-4,94,name,exposed<75?19:22,Ink,true,true);
            } else {
                Text(x+1,y+art+3,w-2,41,c.Name,Mathf.Min(27,(int)(w-8)/c.Name.Length),Ink,true,true);
                Box(x+8,y+art+44,w-16,1,Hex(0xaa723d));
                string effect=c.Text;
                if(inHand) {
                    if(card==Card.Strike) effect=$"造成 {game.Damage(2)} 点\n伤害";
                    if(card==Card.Guard) effect=$"获得 {game.GuardValue} 点\n防御";
                    if(card==Card.Charge && game.Distance>0) effect=$"伤害 {game.Damage(game.ChargeBase)}\n距离清零";
                    if(card==Card.Counter) effect=$"伤害 {game.Damage(game.CounterBase)}\n增距后增强";
                    if(card==Card.Retreat) effect="距离 +"+(1+game.Wind);
                }
                Text(x+2,y+art+45,w-4,64,effect,w>=180?24:22,Ink,true);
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
            const float side=112, step=125;
            return new Rect(54+i%TreasureColumns*step,top+i/TreasureColumns*step,side,side);
        }

        internal void SelectTreasure(int i)
        {
            if(!Active || CurrentTab!=Tab.Treasures || i<0 || i>=TreasureSlots || i>=game.Treasures.Count) return;
            selectedTreasure=i;
            inspection=Inspection.Treasure;
        }

        internal string TreasureDescription => game.Treasures.Count==0
            ? "守住第二轮可获得第一件宝物。"
            : TreasureNames[(int)game.Treasures[selectedTreasure]];

        void TreasureGrid(float top)
        {
            int count=game.Treasures.Count;
            for(int i=0;i<TreasureSlots;i++) {
                Rect cell=TreasureSlot(i,top+7);
                bool filled=i<count, selected=filled && i==selectedTreasure;
                Color rim=selected?Hex(0xffdf83):filled?Gold:Hex(0x817151);
                GUI.DrawTexture(cell,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                    selected?Hex(0x31483c):Hex(0x0b2121),0,12);
                GUI.DrawTexture(cell,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,rim,selected?5:2,12);
                if(!filled) {
                    Text(cell.x,cell.y,cell.width,cell.height,"◇",26,rim,true);
                    continue;
                }
                DrawTreasure(game.Treasures[i],new Rect(cell.x+7,cell.y+7,98,98));
                if(Ready && Click(cell)) SelectTreasure(i);
            }
            Text(36,top+241,648,38,TreasureDescription,24,count==0?Grey:Paper,true,true);
        }

        void Overlay()
        {
            Box(0,0,720,height,new Color(.025f,.06f,.07f,.85f));
            if(Inspecting) { InspectionPanel(); return; }
            float h=1080;
            float y=(height-h)/2;
            Box(10,y,700,h,Ink);
            Box(10,y,700,5,Gold);
            if(details) {
                Text(10,y+12,700,60,$"手牌 {game.Hand.Count} / {HandLimit}     种子 {game.Seed}",28,Gold,true,true);
                for(int i=0;i<game.Hand.Count;i++) {
                    var move=Cards[(int)game.Hand[i]];
                    float top=y+75+i*70;
                    Text(32,top,180,68,move.Name+" "+game.Cost(game.Hand[i]),20,Jade,true,true);
                    Paragraph(216,top,467,66,move.Detail,21,Paper);
                    Box(40,top+68,640,1,Rule);
                }
                Text(10,y+779,700,53,$"斥候 {game.ScoutRounds} 轮    疾如风 {game.Wind} 层    已消失 {game.Exhausted.Count} 张",24,Jade,true);
                Paragraph(46,y+832,628,106,game.Report,23,Paper);
                if(Button(138,y+948,444,90,"返回战场",true)) details=false;
            } else if(help) {
                Text(10,y+24,700,80,"街亭军略",42,Gold,true,true);
                string[] tips={
                    "守住八轮或击败张郃。先破中军再攻张郃。\n攻击牌拖至敌军，防御等牌拖至战场即可。",
                    "每回合恢复 3 粮草，抽 5 张牌。粮草不足时\n无法出牌。额外回合也会恢复粮草并抽牌。",
                    "回合末弃掉剩余手牌。抽牌库空时洗回弃牌。\n标有消失的牌，使用后本战不再抽到。",
                    "士气每点增减每次攻击伤害，"+FormationLabel+"影响防御。\n敌军合击先扣防御，再扣骑兵生命，最后伤人。",
                    "最多三队骑兵，先到先承伤，满员替换最早一队。\n回合开始各攻击一次，普通伤害等于距离。",
                    "虎豹骑伤害为距离的两倍。后撤拉开距离，\n冲锋按三倍距离进攻，然后清空距离。",
                    "手牌最多 10 张，按住重叠的牌可看完整牌面。\n锦囊可拖至弃牌目标，宝物自动生效。"
                };
                for(int i=0;i<tips.Length;i++) {
                    Paragraph(38,y+110+i*111,644,100,tips[i],24,Paper);
                    Box(46,y+215+i*111,628,1,Rule);
                }
                if(Button(138,y+948,444,90,"返回战场",true)) help=false;
            } else {
                bool won=game.State==Phase.Held;
                string headline=restart?"重返街亭？":won?"街亭，守住了":"街亭失守";
                string reason=restart?"重开后将舍弃当前战局。":won?
                    (game.Boss.Health==0?"张郃败退，蜀军守住了山口。":"八轮已过，粮车穿过了关口。"):
                    "中军溃退，山道失守。\n试试用骑兵掩护中军。";
                Text(10,y+48,700,102,headline,48,Gold,true,true);
                Text(10,y+159,700,110,reason,29,Paper,true);
                Text(10,y+282,700,60,$"第 {game.Round} 轮     中军 {game.Health}     张郃 {game.Boss.Health}",28,Jade,true);
                Text(20,y+342,680,55,"本局种子  "+game.Seed,26,Gold,true);
                if(Button(62,y+416,286,82,"同种子再战")) { StartBattle(game.Seed); return; }
                if(Button(372,y+416,286,82,"新的时间线",true)) { StartBattle(NextSeed()); return; }
                if(Button(62,y+523,286,72,"复制种子")) {
                    GUIUtility.systemCopyBuffer=game.Seed.ToString();
                    codeHint="已复制种子";
                }
                if(Button(372,y+523,286,72,"复制回放码")) {
                    GUIUtility.systemCopyBuffer=game.ReplayCode;
                    codeHint="已复制回放码";
                }
                Text(36,y+615,648,54,"输入种子开局，或粘贴回放码重现操作",25,Paper,true);
                if(inputStyle==null) inputStyle=new GUIStyle(GUI.skin.textField) {
                    font=body,fontSize=26,alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip
                };
                code=GUI.TextField(new Rect(62,y+683,440,76),code,4096,inputStyle);
                if(Button(518,y+683,140,76,"载入",true)) {
                    if(LoadCode(code)) return;
                    codeHint="种子或回放码无效，请检查版本和内容";
                }
                Paragraph(48,y+778,624,112,codeHint.Length>0?codeHint:game.Report,24,Jade);
                if(restart && Button(62,y+926,596,88,"继续此战")) restart=false;
            }
        }
    }
}
