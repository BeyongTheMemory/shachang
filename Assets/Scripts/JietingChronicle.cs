using UnityEngine;
using System.Collections.Generic;
using static Shachang.ChronicleText;
using Entry=Shachang.Chronicle.Entry;

namespace Shachang
{
    public sealed partial class Jieting
    {
        Chronicle Book => journal.book;
        int bookNumber,bookLength,bookAct;
        Campaign bookObserved;
        Phase bookPhase;
        Entry newPage;
        AudioSource bookSound;
        void BookSound(bool seal=false)
        {
            if(PreviewClock) return;
            if(!bookSound) {
                if(!GetComponent<AudioListener>()) gameObject.AddComponent<AudioListener>();
                bookSound=gameObject.AddComponent<AudioSource>();
                bookSound.playOnAwake=false;
                bookSound.volume=.52f;
            }
            var clip=Resources.Load<AudioClip>(seal?"Jieting/ChronicleSeal":"Jieting/ChronicleTurn");
            if(clip) bookSound.PlayOneShot(clip);
        }

        void RestoreChronicle()
        {
            journal.book=new Chronicle{version=1};
            // The current row can lag the live checkpoint. Replay only the more complete one.
            for(int i=journal.runs.Count-1;i>=0;i--) {
                var row=journal.runs[i];
                if(i==0 && journal.resumeHasRow && HasCheckpoint) continue;
                if(RunAction.TryRead(row.replayCode,out int seed,out _,out _,out _,out var run) &&
                    run!=null && seed==row.seed && run.Profession==row.Profession && run.ReplayCode==row.replayCode)
                    Book.Observe(run,Book.Begin(),true);
            }
            // Some early defeats ended before a score row was earned.
            if(BattleReview.TryOpen(journal.lastDefeat,out var loss) &&
                !journal.runs.Exists(row=>row.seed==loss.Seed && row.Profession==loss.Profession) &&
                loss.ReplayCode!=journal.resumeCode) Book.Observe(loss,Book.Begin(),true);
            Book.legacy=Book.serial;
            if(HasCheckpoint && RunAction.TryRead(journal.resumeCode,out _,out _,out _,out _,out var live,CheckpointLimit) &&
                live!=null && live.ReplayCode==journal.resumeCode) {
                journal.resumeNumber=Book.Begin();
                Book.Observe(live,journal.resumeNumber,true);
            }
            // Aggregate honours cannot prove a specific retreat, profession or round.
            if(journal.northernVictory) Book.Prove(91);
            if(journal.sealedSummit) Book.Prove(32);
            if(journal.bitiOrders!=0) Book.Prove(110);
            if((journal.tumuHonors&TumuHonor.Perfect)!=0) Book.Prove(103);
            for(int i=0;i<3;i++) if((journal.passHonors&(1<<i))!=0) Book.Prove(70+i);
            bool CardWon(Card id) => (journal.tianUnlocks&Campaign.TianBit(id))!=0;
            if((journal.yilingHonors&2)!=0 || CardWon(Card.SevenCharges)) Book.Prove(54);
            else if((journal.yilingHonors&1)!=0) Book.Prove(52);
            if(CardWon(Card.Stronghold)) Book.Prove(1);
            if(CardWon(Card.PaperStrategy)) Book.Prove(0);
            if(CardWon(Card.Flood)) Book.Prove(41);
            if(CardWon(Card.Decapitate)) Book.Prove(21);
            if(CardWon(Card.ThousandRide)) Book.Prove(32);
            if(CardWon(Card.Overrun)) Book.Prove(71);
            SaveJournal();
        }

        void SyncChronicle()
        {
            if(!LiveCampaign || !checkpointEnabled || bookNumber<=0) return;
            var phase=campaign.Fight?.State??Phase.Command;
            if(bookObserved==campaign && bookLength==campaign.HistoryLength && phase==bookPhase && bookAct==campaign.Act) return;
            bookObserved=campaign;
            bookPhase=phase;
            bookLength=campaign.HistoryLength;
            bookAct=campaign.Act;
            if(newPage!=null && (newPage.page.act!=bookAct || campaign.FinalStarted)) newPage=null;
            int before=Book.counts.Count;
            Book.Observe(campaign,bookNumber);
            if(Book.counts.Count>before) {
                var r=Book.pages[Book.pages.Count-1];
                if(r.Won && r.page.act==bookAct && !campaign.FinalStarted) {
                    newPage=r;
                    pendingSeal=true;
                }
            }
        }
        bool CanSeal => newPage!=null && LiveCampaign && newPage.run==bookNumber && campaign.Act==newPage.page.act && !campaign.FinalStarted;
        bool pendingSeal;
        bool ShowSeal => pendingSeal && CanSeal && !Busy && !CardsInFlight && !InReview &&
            !FerryStory && !YilingStory && journalPage==JournalPage.Closed && dialog==GameDialog.None;
        Entry lastSealSound;
        void DrawSeal()
        {
            var r=newPage;
            if(lastSealSound!=r) { lastSealSound=r; BookSound(true); }
            float y=(height-934)*.5f;
            Box(0,0,Width,height,Ink);
            DialogFrame(new Rect(14,y,692,934));
            Text(BX,y+14,BW,76,Chapters[r.page.chapter].Name,43,Gold,true,true);
            Text(BX,y+89,BW,50,Signature(r),25,Grey,true);
            BookHero(y+158,327,BookImage(r),BookName(r),OutcomeLine(r),true);
            if(r.page.chapter==5) BookFlags(r,y+500);
            else BookWords(y+506,160,EndOf(r).Story,27,true);
            BookHeading(y+695,"个人战史新增一篇",Completeness(r.page.chapter));
            string note=r.page.prize!=0?"解锁天阶牌 · "+Campaign.TianNames(r.page.prize):OrderLine(r);
            if(campaign.NewGroup is CardGroup group) {
                string unlock=Campaign.HasItemProgress(campaign.RulesVersion) ?
                    $"解锁「{group.Name}」及宝物、锦囊" : $"解锁「{group.Name}」{group.Cards.Length} 张";
                note=r.page.prize==0 ? unlock : unlock+"  ·  "+note;
            }
            Text(BX,y+750,BW,60,note,FitLabel(note,618,26),Gold,true);
            if(Button(BX,y+829,292,78,"翻阅战史")) OpenChronicle(r.page.chapter,r);
            else if(Button(350,y+829,328,78,"继续",true)) pendingSeal=false;
        }
        void BookBanner(float y)
        {
            if(!CanSeal) return;
            Seal(568,y+31,94,"初次\n入史");
            if(Click(new Rect(548,y+8,130,144))) OpenChronicle(newPage.page.chapter,newPage);
        }
        bool ReadingMemory => LiveCampaign && bookNumber>0 && campaign.BookChapter>=0 &&
            (Book.Recent(campaign.BookChapter)!=null || (Book.tracked>=0 && Book.tracked/10==campaign.BookChapter));
        bool OpenMemory(float y)
        {
            if(!LiveCampaign || bookNumber<=0 || campaign.BookChapter<0 || actTime<.45f || actTime>1.83f) return false;
            var r=Book.Recent(campaign.BookChapter);
            if(r==null) return false;
            var area=new Rect(32,y,656,82);
            if(Click(area)) OpenChronicle(r.page.chapter,r);
            return Event.current.type==EventType.Used;
        }
        void BookMemory(float y,float fade)
        {
            if(!LiveCampaign || bookNumber<=0 || campaign.BookChapter<0) return;
            int c=campaign.BookChapter;
            var r=Book.Recent(c);
            int k=Book.tracked;
            string hint=k>=0 && k/10==c && k%10<Chapters[c].Ends.Length ? Chapters[c].Ends[k%10].Clue : "";
            if(r==null && hint=="") return;
            string text=r==null?"":!r.Won?"上回行军，在第 "+r.page.step+" 步受挫。":
                c==5 && !HasFu(r) && r.run!=0?"上一世，"+CountFlags(r)+" 队归营，傅肜没有回来。":
                "上一世，"+EndOf(r).Memory;
            Color ink=Night,linen=Paper,gold=Gold;
            ink.a=.85f*fade; linen.a=gold.a=fade;
            CutBox(new Rect(32,y,656,hint!="" && text!=""?134:82),ink,8);
            if(text!="") {
                Text(48,y+5,480,70,text,FitLabel(text,472,27),linen,true);
                Text(526,y+5,156,70,"翻阅前世 >",24,gold,true,true);
            }
            if(hint!="") Text(44,y+(text==""?6:64),632,65,hint,FitLabel(hint,624,26),gold,true);
        }
        static bool HasFu(Entry r) => (r.page.flags&(1<<(int)YilingTeam.Fu))!=0;
        static int CountFlags(Entry r) {
            int total=0;
            for(int i=1;i<=6;i++) if((r.page.flags&(1<<i))!=0) total++;
            return total;
        }
        static Ending EndOf(Entry r) => Chapters[r.page.chapter].Ends[r.page.ending];
        static string BookName(Entry r) => r.Won?EndOf(r).Name:r.page.chapter==5 && r.page.step==15?"火断归途":
            r.page.chapter==2 && r.page.step==15?"江岸失守":r.page.chapter==8 && r.page.step==15?"江口失守":"行军受挫";
        static int BookImage(Entry r) => !r.Won?Chapters[r.page.chapter].Art:
            r.page.chapter==1 && r.page.ending==1 && !r.page.survived?35:EndOf(r).Art;
        string Signature(Entry r) => Book.When(r)+(r.run==0?"":"  ·  "+ProfessionNames[r.page.job]+"  ·  第 "+r.page.act+" 关");

        enum Leaf { Home,Chapter,Story,Hint,Compare,Person }
        struct PageState
        {
            public Leaf leaf;
            public int chapter,tab,number,index;
            public Entry entry;
            public bool reveal;
        }
        PageState view;
        readonly Stack<PageState> bookStack=new Stack<PageState>();
        void OpenChronicle(int chapter=-1,Entry r=null)
        {
            ReplaceDialog(page:JournalPage.Chronicle);
            bookStack.Clear();
            view=new PageState{number=chapter>=0?chapter/4:0};
            if(chapter>=0) view=new PageState{leaf=Leaf.Chapter,chapter=chapter};
            if(r!=null) ReadPage(r); else BookSound();
        }
        void ReleaseChronicle()
        {
            bookStack.Clear();
            view=default;
            PixelSheets.Release("ChronicleIndex");
            PixelSheets.Release("ChronicleFaces");
            foreach(string name in BookSheets) if(name.StartsWith("Chronicle")) PixelSheets.Release(name);
        }
        void Push(PageState p)
        {
            if(bookStack.Count<12) bookStack.Push(view);
            else bookStack.Clear();
            view=p; BookSound();
        }
        void BackPage()
        {
            if(bookStack.Count==0) CloseJournal();
            else { view=bookStack.Pop(); BookSound(); }
        }
        void ReadPage(Entry e,int tab=0)
        {
            Push(new PageState{leaf=Leaf.Story,chapter=e.page.chapter,entry=e,tab=tab});
            var stat=Book.Stat(e.Key);
            if(stat!=null && stat.unread) { stat.unread=false; SaveJournal(); }
        }
        void GoChapter(int c)
        {
            if(view.leaf==Leaf.Home) Push(new PageState{leaf=Leaf.Chapter,chapter=c});
            else {
                bookStack.Clear();
                if(mainMenu) bookStack.Push(new PageState{number=c/4});
                view=new PageState{leaf=Leaf.Chapter,chapter=c}; BookSound();
            }
        }
        void BookHome(int tab=0,int number=0)
        {
            view=new PageState{tab=tab,number=number}; bookStack.Clear(); BookSound();
        }
        static readonly string[] BookSheets={"ChronicleA","ChronicleB","ChronicleC","YilingStory","RiverDawn","YongwangStory","MobeiStory","QStories","YianStory","QLandscapes"};
        static void BookArt(Rect r,int id,bool small=false,bool muted=false,bool face=false)
        {
            int group=id<24?id/4:id<26?6:id<35?7:id==35?8:9;
            int cell=group<6?id%4:id-(group==6?24:group==7?26:group==8?35:36);
            int nx=group<6?2:group==7?3:1, ny=group<7?2:group==7?3:group==8?1:4;
            string name=BookSheets[group];
            if(face) { name="ChronicleFaces"; cell=id; nx=ny=4; }
            else if(small) { name="ChronicleIndex"; cell=id; nx=5; ny=8; }
            var sheet=PixelSheet(name);
            if(!sheet) return;
            float w=1f/nx, h=1f/ny, x=cell%nx*w,y=1-cell/nx*h;
            if(name=="YianStory") h*=.625f;
            float ratio=r.width/r.height/(sheet.width*w/(sheet.height*h));
            float dw=w*.982f*Mathf.Min(1,ratio),dh=h*.982f*Mathf.Min(1,1/ratio);
            if(muted) GUI.color=new Color(.43f,.47f,.54f);
            GUI.DrawTextureWithTexCoords(r,sheet,new Rect(x+(w-dw)*.5f,y-h+(h-dh)*.57f,dw,dh));
            GUI.color=Color.white;
        }
        static void BookIcon(float x,float y,float size)
        {
            float u=size/32;
            void Bar(int a,int b,int w,int h,Color c) => Box(x+a*u,y+b*u,w*u,h*u,c);
            Bar(0,6,32,22,Ink); Bar(2,7,28,19,Red); Bar(12,24,8,5,Red);
            for(int i=0;i<2;i++) {
                int a=3+14*i;
                Bar(a,6,12,18,Gold); Bar(a+1,4,10,18,Paper);
                for(int j=0;j<3;j++) Bar(a+3,8+4*j,7,1,Hex(0xb36e3e));
            }
            Bar(21,16,4,13,Red); Bar(21,16,1,11,Coral);
        }
        void Seal(float x,float y,float size,string label)
        {
            if(Event.current.type!=EventType.Repaint) return;
            var old=GUI.matrix;
            Vector3 pivot=new Vector3(x+size/2,y+size/2,0);
            GUI.matrix=old*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,7))*Matrix4x4.Translate(-pivot);
            Box(x,y,size,size,Gold); Box(x+2,y+2,size-4,size-4,Red);
            Box(x+5,y+5,size-10,size-10,Gold); Box(x+7,y+7,size-14,size-14,Hex(0x962e22));
            Text(x,y-2,size,size,label,Mathf.RoundToInt(size*(label.Length>2?.30f:.54f)),Paper,true,true);
            GUI.matrix=old;
        }

        const float BX=42,BW=636;
        float bookY;
        void BookHeading(float y,string label,string detail="")
        {
            Diamond(50,y+30,13,Gold);
            Text(72,y,292,58,label,29,Gold,false,true);
            float start=82+label.Length*30;
            float end=detail==""?676:Mathf.Max(start,668-detail.Length*22);
            Box(start,y+30,end-start,2,Rule);
            if(detail!="") Text(end,y,680-end,58,detail,FitLabel(detail,674-end,22),Grey,true);
        }
        void BookWords(float y,float h,string words,int size=27,bool quote=false)
        {
            if(quote) { Box(BX,y,BW,h,Panel); Box(BX,y,5,h,Gold); }
            int pad=quote?22:3;
            style.wordWrap=true;
            style.font=LabelFont(words);
            style.fontStyle=quote?FontStyle.Bold:FontStyle.Normal;
            measureLabel.text=Dialogue(words);
            style.fontSize=size;
            while(style.fontSize>18 && style.CalcHeight(measureLabel,BW-2*pad)>h-6) style.fontSize--;
            Text(BX+pad,y,BW-2*pad,h,words,style.fontSize,quote?Linen:Paper,false,quote);
            style.wordWrap=false;
        }
        void BookHero(float y,float h,int art,string name,string sub,bool fresh=false,string tag="",bool mute=false,bool open=false)
        {
            Box(BX,y,BW,h,Hex(0xb58e53));
            BookArt(new Rect(BX+2,y+2,BW-4,h-4),art,false,mute);
            for(int i=0;i<32;i++) Box(BX+2,y+h-161+i*5,BW-4,5,new Color(.025f,.06f,.14f,.95f*i/31));
            if(tag!="") {
                Box(68,y+2,146,55,Red); Box(68,y+56,146,3,Gold);
                Text(68,y,146,56,tag,25,Paper,true,true);
            }
            if(fresh) Seal(563,y+26,88,"初次\n入史");
            Text(66,y+h-126,560,78,name,46,Paper,false,true);
            Text(66,y+h-57,484,46,sub,FitLabel(sub,478,24),Linen);
            if(open) Text(536,y+h-64,132,58,"翻阅  >",25,Gold,true,true);
        }
        bool BookRow(float y,float h,int art,string title,string sub,string status,bool dim=false,bool face=false,bool fresh=false)
        {
            Box(BX,y,BW,2,Rule);
            float mid=y+h/2;
            float s=Mathf.Min(h-18,98);
            BookArt(new Rect(BX,mid-s/2,face?s:148,s),art,true,dim,face);
            float x=face?BX+120:BX+168;
            Text(x,mid-53,500-x,58,title,FitLabel(title,498-x,30,true),dim?Grey:Paper,false,true);
            Text(x,mid+2,540-x,46,sub,FitLabel(sub,537-x,22),Grey);
            if(fresh) { Text(503,mid-35,86,70,status,22,Gold,true); Seal(590,mid-21,42,"新"); }
            else Text(510,mid-35,122,70,status,FitLabel(status,119,24),status=="全录"||status=="已录"?Jade:Gold,true);
            Text(639,mid-35,36,70,">",27,Gold,true,true);
            return Click(new Rect(BX,y,BW,h));
        }
        void BookTabs(string[] titles,float y)
        {
            float w=(BW+10)/titles.Length;
            for(int i=0;i<titles.Length;i++) if(Button(BX+i*w,y,w-10,74,titles[i],i==view.tab)) {
                view.tab=i; view.number=0; BookSound();
            }
        }
        void BookPager(int total,int per)
        {
            int n=Mathf.Max(1,(total+per-1)/per);
            float y=bookY+1148;
            Box(BX,y-14,BW,2,Rule);
            if(Button(BX,y,204,78,"上一页",false,view.number>0)) { view.number--; BookSound(); }
            Text(253,y,214,78,(view.number+1)+" / "+n,27,Gold,true);
            if(Button(474,y,204,78,"下一页",false,view.number+1<n)) { view.number++; BookSound(); }
        }
        void BookFoot(string left,System.Action back,string right,System.Action next)
        {
            float y=bookY+1148;
            Box(BX,y-15,BW,2,Rule);
            if(Button(BX,y,292,82,left)) back();
            else if(Button(350,y,328,82,right,true)) next();
        }
        static readonly string[] Sections={"战役","人物","后话","列传"};
        static readonly string[] DetailTabs={"正文","后话","战报"};
        void DrawChronicle()
        {
            var e=Event.current;
            if(e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape) { e.Use(); BackPage(); return; }
            Box(0,0,Width,height,Ink);
            // Keep one composition on short screens and centre it on taller screens.
            bookY=Mathf.Round((height-1250)/2);
            float y=bookY;
            DialogFrame(new Rect(14,y,692,1250));
            bool home=view.leaf==Leaf.Home;
            var c=Chapters[view.chapter];
            string name=home?"个人战史":view.leaf==Leaf.Chapter?"战役篇":view.leaf==Leaf.Person?Names[view.index]:
                view.leaf==Leaf.Compare?"对照前世":c.Name;
            int seen=0;
            for(int i=0;i<12;i++) if(Book.visits[i]>0 || Book.Collected(i)>0) seen++;
            string caption=home?(noStorage?"仅本次可见  ·  ":"")+"已历 "+seen+" 场战役  ·  收录 "+Book.Collected()+" 种结局":
                view.leaf==Leaf.Person?"人物篇  ·  "+c.Name:view.leaf==Leaf.Compare?c.Name:c.Era+"  ·  "+c.Year;
            if(home) BookIcon(55,y+28,68);
            else if(Click(new Rect(32,y+12,138,100))) { BackPage(); return; }
            else Text(40,y+15,123,90,"< 返回",26,Paper,true);
            Text(167,y+10,386,64,name,42,Gold,true,true);
            Text(118,y+71,484,42,caption,FitLabel(caption,468,22),Grey,true);
            Text(553,y+14,130,94,mainMenu?"主菜单":"返回游戏",24,Paper,true);
            if(Click(new Rect(547,y+8,144,100))) { CloseJournal(); return; }
            Box(BX,y+123,BW,2,Rule);
            switch(view.leaf) {
                case Leaf.Home: BookTabs(Sections,y+143); BookIndex(y+236); break;
                case Leaf.Chapter: BookChapter(y+143); break;
                case Leaf.Person: BookPerson(y+143); break;
                case Leaf.Story: BookStory(y+143); break;
                case Leaf.Compare: BookCompare(y+143); break;
                case Leaf.Hint: BookHint(y+143); break;
            }
        }


        string Completeness(int c) => Book.Collected(c)+" / "+Chapters[c].Ends.Length;
        void BookIndex(float y)
        {
            if(view.tab==1) { BookPeople(y); return; }
            if(view.tab==2) { BookEchoes(y); return; }
            if(view.tab==3) { BookBiography(y); return; }
            var recent=Book.pages.FindLast(e=>e.Won && Book.First(e.Key)==e);
            if(recent==null) recent=Book.pages.FindLast(e=>e.Won);
            if(recent==null) {
                BookHero(y,290,36,"第一卷","从一场战役开始，写下你的故事。");
            } else {
                BookHero(y,290,BookImage(recent),BookName(recent),Chapters[recent.page.chapter].Name+"  ·  "+Book.When(recent),
                    Book.Stat(recent.Key).unread,"最近入史",false,true);
                if(Click(new Rect(BX,y,BW,290))) { ReadPage(recent); return; }
            }
            BookHeading(y+302,"战役目录",view.number==0?"战国 至 西汉":view.number==1?"三国 至 大唐":"大唐 至 大明");
            for(int j=0;j<4;j++) {
                int c=view.number*4+j;
                var chapter=Chapters[c];
                bool blank=Book.visits[c]==0 && Book.Collected(c)==0;
                string info=blank?"未亲历":Book.Collected(c)==chapter.Ends.Length?"全录":Completeness(c);
                if(BookRow(y+369+j*129,129,chapter.Art,chapter.Name,chapter.Era+"  "+chapter.Year,info,blank,false,Book.Unread(c))) {
                    GoChapter(c); return;
                }
            }
            BookPager(12,4);
        }
        List<Entry> ChapterEntries(int c)
        {
            var entries=Book.pages.FindAll(e=>e.page.chapter==c && e.Won);
            entries.Reverse();
            return entries;
        }
        void BookChapter(float y)
        {
            int c=view.chapter;
            var ch=Chapters[c];
            bool empty=Book.visits[c]==0 && Book.Collected(c)==0;
            BookHero(y,290,ch.Art,ch.Name,ch.Place,false,Book.Collected(c)==ch.Ends.Length?"全录":"",empty);
            if(empty) {
                BookIcon(318,y+410,84);
                Text(BX,y+525,BW,78,"尚未亲历",42,Gold,true,true);
                Paragraph(BX,y+628,BW,130,"第一次踏入这场战役后，\n这里会留下你的行军记录。",28,Paper);
            } else {
                BookHeading(y+302,"本役结局",(Book.visits[c]>0?"亲历 "+Book.visits[c]+" 次  ·  ":"")+"已录 "+Completeness(c));
                float h=ch.Ends.Length>4?102:121;
                for(int i=0;i<ch.Ends.Length;i++) {
                    int k=c*10+i;
                    var r=Book.Latest(k);
                    var def=ch.Ends[i];
                    float row=y+368+h*i;
                    Box(BX,row,BW,2,Rule);
                    Text(BX,row,63,h,"壹贰叁肆伍"[i].ToString(),31,Gold,true,true);
                    string name=r!=null?def.Name:Book.tracked==k?"已留意的线索":"未写的一页";
                    string desc=r!=null?Signature(r):def.Clue;
                    Text(120,row+5,380,h*.52f,name,30,r!=null?Paper:Grey,false,true);
                    Text(120,row+h*.51f,400,h*.44f,desc,FitLabel(desc,400,22),Grey);
                    if(Book.Stat(k)?.unread==true) Seal(558,row+h/2-24,48,"新");
                    else Text(528,row,96,h,r!=null?"已录":"线索",24,r!=null?Jade:Gold,true);
                    Text(640,row,36,h,">",26,Gold,true,true);
                    if(Click(new Rect(BX,row,BW,h))) {
                        if(r!=null) ReadPage(r);
                        else Push(new PageState{leaf=Leaf.Hint,chapter=c,index=i});
                        return;
                    }
                }
                float end=y+368+h*ch.Ends.Length;
                var lost=Book.Latest(c*10-1);
                if(ch.Ends.Length<5 && (lost==null || ch.Ends.Length<3)) {
                    BookHeading(end+6,"史事");
                    BookWords(end+69,119,ch.Background,25);
                }
                if(lost!=null) {
                    Text(BX,y+884,BW,86,"败战记录  ·  "+BookName(lost)+"      "+Book.Stat(lost.Key).total+" 次  >",25,Grey,true);
                    if(Click(new Rect(BX,y+884,BW,86))) { ReadPage(lost); return; }
                }
            }
            if(ChapterEntries(c).Count>=2) BookFoot("战役目录",()=>BookHome(0,c/4),"对照前世",()=>Compare(c));
            else BookFoot("战役目录",()=>BookHome(0,c/4),"返回",BackPage);
        }
        void BookHint(float y)
        {
            int k=view.chapter*10+view.index;
            var ch=Chapters[view.chapter];
            var def=ch.Ends[view.index];
            BookHero(y,290,ch.Art,"","",false,"",true);
            Text(BX,y+327,BW,80,view.reveal?def.Name:"未写的一页",40,Gold,true,true);
            Text(BX,y+412,BW,62,"卷内第 "+(view.index+1)+" 篇  ·  尚未亲历",25,Grey,true);
            BookWords(y+494,116,def.Clue,28,true);
            if(Button(BX,y+642,BW,81,view.reveal?"收起具体条件":"查看具体条件")) { view.reveal=!view.reveal; BookSound(); }
            Paragraph(BX,y+735,BW,114,view.reveal?def.Goal:"展开后会显示结局名称与达成条件。",26,view.reveal?Gold:Grey);
            Paragraph(BX,y+862,BW,98,Book.tracked==k?"已留意。再入此役时，开场会提示线索。":"可以留意一条线索，再入此役时提示。",25,Paper);
            BookFoot("本役目录",BackPage,Book.tracked==k?"取消留意":"留意此事",()=>{
                Book.tracked=Book.tracked==k?-1:k;
                SaveJournal(); BookSound();
            });
        }

        static bool Met(Entry r,int person)
        {
            if(!r.Won || r.page.chapter!=Home[person]) return false;
            if(person==0) return r.Key==1;
            if(person==1) return r.Key==0;
            if(person==13) return r.Key==103 || r.page.orders==2 || r.page.orders==3;
            return true;
        }
        string Fate(Entry r,int person)
        {
            if(person==8 && r.run!=0) return HasFu(r)?"归队":"未归";
            if(person==2 && r.run!=0) return r.page.survived?"生还":"未归";
            if(person==3) return r.page.ending==1?"东渡":"战死";
            if(person==13) return r.page.survived || r.Key==103?"生还":"阵亡";
            if(person==14) return r.page.ending==0?"归队":"未归";
            return "翻阅";
        }
        void BookPeople(float y)
        {
            var order=new List<int>();
            for(int i=0;i<Names.Length;i++) order.Add(i);
            int Last(int p) => Book.pages.FindLast(r=>Met(r,p))?.Stamp??-1;
            order.Sort((a,b)=>Last(a)==Last(b)?a.CompareTo(b):Last(b).CompareTo(Last(a)));
            BookHeading(y,"人物名录","已相逢 "+order.FindAll(i=>Last(i)>=0).Count+" / 15");
            for(int j=0;j<5;j++) {
                int p=order[view.number*5+j];
                bool met=Last(p)>=0;
                int c=Home[p];
                if(BookRow(y+78+j*156,156,p,Names[p],Chapters[c].Name,met?"亲历":"未相逢",!met,true)) {
                    if(met) Push(new PageState{leaf=Leaf.Person,index=p,chapter=c});
                    else GoChapter(c);
                    return;
                }
            }
            BookPager(15,5);
        }
        void BookPerson(float y)
        {
            int p=view.index;
            var rows=Book.pages.FindAll(r=>Met(r,p));
            rows.Reverse();
            BookArt(new Rect(246,y,228,228),p,false,false,true);
            BookHeading(y+246,"与君相逢","留存 "+rows.Count+" 段经历");
            BookWords(y+312,120,Lives[p],27,true);
            for(int j=0;j<3 && j+3*view.number<rows.Count;j++) {
                var r=rows[j+3*view.number];
                if(BookRow(y+458+140*j,140,BookImage(r),BookName(r),Signature(r),Fate(r,p))) { ReadPage(r); return; }
            }
            if(rows.Count>3) BookPager(rows.Count,3);
            else {
                var echo=rows.Find(r=>r.page.echo>0);
                BookFoot("人物名录",()=>BookHome(1),"相关"+(echo!=null?"后话":"战役"),()=>{
                    if(echo!=null) ReadPage(echo,1); else GoChapter(view.chapter);
                });
            }
        }

        // Hidden letters identify the chapter, never the outcome that unlocks them.
        static readonly int[] LetterChapters={-1,0,0,6,3,4,7,2,2,8,8,5,5,9,1};
        Entry EchoSource(int id)
        {
            if(id==13) return Book.pages.FindLast(e=>e.Key==91 && e.run<Book.memorialRun)??Book.Latest(91);
            return Book.pages.FindLast(e=>e.page.echo==id)??Book.pages.FindLast(e=>e.run>0 && Campaign.EchoOf(e.page)==id);
        }
        void BookEchoes(float y)
        {
            var ids=new List<int>();
            for(int i=1;i<EchoNames.Length;i++) ids.Add(i);
            int Rank(int i) => Book.echoCounts[i]>0?10000000+(i==13?Book.memorialRun*4:EchoSource(i)?.Stamp??0):EchoSource(i)!=null?1:0;
            ids.Sort((a,b)=>Rank(a)==Rank(b)?a.CompareTo(b):Rank(b).CompareTo(Rank(a)));
            BookHeading(y,"后世来信","亲历 "+ids.FindAll(i=>Book.echoCounts[i]>0).Count+" / "+ids.Count);
            for(int j=0;j<5 && view.number*5+j<ids.Count;j++) {
                int i=ids[view.number*5+j];
                var r=EchoSource(i);
                bool seen=Book.echoCounts[i]>0;
                int c=LetterChapters[i];
                string title=seen?EchoNames[i]:r!=null?"有缘未遇":Chapters[c].Name;
                string sub=r==null?"第 "+i+" 封  ·  前缘未录":"前缘 · "+BookName(r);
                if(BookRow(y+70+j*156,156,r==null?Chapters[c].Art:BookImage(r),title,sub,
                    seen?Book.echoCounts[i]+" 次":r==null?"未闻":"有缘",!seen)) {
                    if(r!=null) ReadPage(r,1); else GoChapter(c);
                    return;
                }
            }
            BookPager(ids.Count,5);
        }
        void BookBiography(float y)
        {
            BookHero(y,257,25,"{玩家}列传","本机战史  ·  已记 "+Book.serial+" 次轮回");
            var rows=Book.pages.FindAll(r=>r.Won);
            if(rows.Count==0) { BookWords(y+319,168,"小将初入沙场，来历不详。\n待你完成第一场战役，再续此篇。",30,true); return; }
            rows.Reverse();
            for(int i=0;i<3 && i+3*view.number<rows.Count;i++) {
                var r=rows[i+3*view.number];
                float top=y+273+i*200;
                BookHeading(top,Chapters[r.page.chapter].Name,Book.When(r)+"  >");
                string sentence=EndOf(r).Memory;
                if(r.run>0 && r.page.chapter==5 && !HasFu(r)) sentence+="点名时，独不见傅肜。";
                if(r.page.echo>0) sentence+="后来遇到「"+EchoNames[r.page.echo]+"」，你选择了「"+r.page.choice+"」。";
                BookWords(top+60,128,sentence,26);
                if(Click(new Rect(BX,top,BW,192))) { ReadPage(r); return; }
            }
            BookPager(rows.Count,3);
        }


        static string OrderLine(Entry r)
        {
            var a=r.page;
            if(!r.Won && a.step<15) return "行军至第 "+a.step+" 步";
            if(r.run==0) return "旧成就未记军议";
            switch(a.chapter) {
                case 0:return a.orders==3?"绝其粮道":a.orders==1?"采纳离间计":"迎战廉颇";
                case 1:return a.orders==1?"领命守营":a.orders==2?"合兵迎敌":"请命随征";
                case 2:return a.orders==1?"激将":"劝归";
                case 3:return MobeiOrders[Mathf.Clamp(a.orders-1,0,2)];
                case 4:return "军情应对 "+a.orders+" 次得当";
                case 5:return HasFu(r)?"接应傅肜":a.shop?"军需官  ·  傅肜未归":"未接应傅肜";
                case 6:return a.orders==1?"据守山顶":"当道扎营";
                case 7:return a.orders==1?"留关坚守":"奉命出关";
                case 8:return "护送 "+a.boats+" 船百姓渡江";
                case 9:return a.orders==3?"限日进兵":a.orders==1?"奉旨班师":"抗旨北上";
                case 10:return TumuOrders[Mathf.Clamp(a.orders-1,0,2)];
                default:return BitiOrders[Mathf.Clamp(a.orders-1,0,2)];
            }
        }
        static string OutcomeLine(Entry r)
        {
            var a=r.page;
            if(!r.Won) return "第 "+a.step+" 步  ·  中军阵亡";
            if(r.run==0) return EndOf(r).Name;
            switch(a.chapter) {
                case 1:return BookName(r)+"  ·  "+(a.survived?"桓齮生还":"桓齮阵亡");
                case 5:return CountFlags(r)+" 队归营  ·  "+(!a.withdraw?"击退陆逊":a.boat && a.round>=4?"乘舟撤离":"山路撤离");
                case 6:if(!string.IsNullOrEmpty(a.lost)) return "遗失 "+a.lost; break;
                case 8:return a.boats+" 船渡江  ·  击退永王";
                case 10:return (a.emperor?"天子脱围":"天子被俘")+"  ·  "+a.forces+" 营归来"+(a.orders>1?(a.survived?"  ·  张辅生还":"  ·  张辅战死"):"");
                case 11:return a.ending==0?"李有声归队":"李有声未归";
            }
            return BookName(r);
        }
        void Fact(float y,string what,string value)
        {
            Box(BX,y+62,BW,2,Divider);
            Text(BX,y,156,60,what,24,Grey);
            int size=FitLabel(value,465,26,true);
            Text(203,y,470,60,value,size,Linen,true,true);
        }
        void BookFlags(Entry r,float y)
        {
            BookHeading(y,"江边点名",CountFlags(r)+" / 6 队归营");
            for(int i=1;i<=6;i++) {
                bool ok=(r.page.flags&(1<<i))!=0;
                float x=BX+(i-1)*107;
                Box(x,y+65,99,50,ok?Hex(0x942e1b):Panel);
                Box(x,y+63,99,4,ok?Gold:Rule);
                for(int k=0;k<6;k++) Box(x+8*k,y+115+k*2,99-16*k,2,ok?Hex(0x942e1b):Panel);
                Text(x,y+63,99,52,Campaign.RescueNames[i],25,ok?Paper:Grey,true,true);
                Text(x,y+128,99,41,ok?"归队":i==6?"未归":"失联",23,ok?Jade:Coral,true);
            }
        }
        void BookStory(float y)
        {
            var r=view.entry;
            var ch=Chapters[r.page.chapter];
            bool first=r==Book.First(r.Key) && r.Won && r.run>0;
            float art=view.tab==2?212:294;
            BookHero(y,art,BookImage(r),BookName(r),Signature(r),first);
            BookTabs(DetailTabs,y+art+14);
            float bodyTop=y+(view.tab==2?316:398);
            if(view.tab==2) { BookReport(r,bodyTop); return; }
            if(view.tab==1) BookAfter(r,bodyTop);
            else {
                string words=r.Won?EndOf(r).Story:r.page.chapter==5 && r.page.step==15?"吴军冲破防线，赵云横枪挡在刘备身前。\n火光吞没了最后一条山道。":"此役行军受挫。\n败战另册记下，不占结局收集进度。";
                if(r.page.chapter==5 && r.Won && r.page.ending==1 && r.run>0 && CountFlags(r)==4 &&
                   (r.page.flags&96)==0) words="刘备：“还有两面旗呢？”\n赵云：“张南失联。傅肜……还没回来。”";
                BookWords(bodyTop,193,words,28,true);
                if(r.page.chapter==5 && r.run>0 && r.Won) {
                    BookFlags(r,bodyTop+202);
                    BookWords(bodyTop+382,70,OutcomeLine(r)+(HasFu(r)?"。傅肜也回来了。":"。傅肜未归。"),26);
                } else {
                    BookHeading(bodyTop+204,"史事",ch.Place);
                    BookWords(bodyTop+260,130,ch.Background,26);
                    BookWords(bodyTop+396,64,OutcomeLine(r),26);
                }
                string prize=r.page.prize!=0?"解锁天阶牌 · "+Campaign.TianNames(r.page.prize):
                    r.run==0?"旧成就补录，未推断具体轮回与军议。":OrderLine(r);
                Text(BX,bodyTop+471,BW,74,prize,FitLabel(prize,625,26),Gold,true,true);
            }
            int c=r.page.chapter;
            if(ChapterEntries(c).Count>1) BookFoot("本役目录",()=>GoChapter(c),"对照前世",()=>Compare(c));
            else BookFoot("本役目录",()=>GoChapter(c),"个人战报",()=>view.tab=2);
        }
        void BookAfter(Entry r,float y)
        {
            int echo=r.run==0?(r.Key==91?13:0):Campaign.EchoOf(r.page);
            BookHeading(y,BookName(r),"前缘  ·  "+Chapters[r.page.chapter].Name);
            if(echo==0 || (echo==13?Book.memorialRun==0:r.page.echo==0)) {
                string note=echo==0?"这页战报尚无可追溯的后话。":
                    echo==13?"这次北伐的消息，或会传到别的轮回。":"有缘未遇。\n这一战留下了前缘，后续关卡的问号中才有机会与它相逢。";
                BookWords(y+117,193,note,28,true);
                var other=echo>0?EchoSource(echo):null;
                if(other!=null && other.page.echo>0 && other!=r && Button(BX,y+368,BW,82,"翻看另一次相逢")) ReadPage(other,1);
                return;
            }
            for(int i=0;i<4;i++) Box(49,y+56+i*10,2,6,Gold);
            BookHeading(y+97,EchoNames[echo],echo==13?"跨轮回  ·  第 "+Book.memorialRun+" 次":"同一轮回  ·  亲历");
            BookWords(y+166,153,EchoWords[echo],27,true);
            BookHeading(y+324,"彼时抉择",echo==13?Book.memorialChoice:r.page.choice);
            BookWords(y+384,178,echo==13?Book.memorialResult:r.page.result,25);
        }
        void BookReport(Entry r,float y)
        {
            int key=r.Key;
            var first=Book.First(key);
            var best=Book.Best(key);
            var latest=Book.Latest(key);
            string tag=r.run==0?"旧成就补录":r==first?"首次战报":r==best?"最佳战报":"行军战报";
            BookHeading(y,tag,r.run==0?"":Book.Stat(key).total+" 次记录");
            if(r.run==0) BookWords(y+130,220,"旧存档可确认这一结局，但没有留下可核对的战报。",28,true);
            else {
                Fact(y+62,"出征职业",ProfessionNames[r.page.job]+"  ·  "+WorldLabel(r.seed));
                Fact(y+126,"战果",OutcomeLine(r));
                Fact(y+190,!r.Won && r.page.chapter==5?"战前接应":"军议与行军",!r.Won && r.page.chapter==5?CountFlags(r)+" / 6 队":OrderLine(r));
                Fact(y+254,"战斗轮次",r.page.round>0?r.page.round+" 轮":"未交战");
                Fact(y+318,"中军余血",r.page.hp+" / "+r.page.limit);
                Fact(y+382,"军功",r.page.merit.ToString());
                if(first!=latest) {
                    if(Button(BX,y+470,203,75,"首次",r==first)) view.entry=first;
                    if(Button(258,y+470,203,75,"最佳",r==best)) view.entry=best;
                    if(Button(475,y+470,203,75,"最近",r==latest)) view.entry=latest;
                    Text(BX,y+551,BW,64,"按中军余血选最佳，余血相同取轮次较少的一战。",22,Grey,true);
                } else if(string.IsNullOrEmpty(r.replay)) Text(BX,y+470,BW,68,"回放已不在本机，战报仍然留存。",25,Grey,true);
            }
            if(mainMenu && !string.IsNullOrEmpty(r.replay)) BookFoot("本役目录",()=>GoChapter(r.page.chapter),"回放至此",()=>{
                if(!LoadCode(r.replay)) { r.replay=null; }
            });
            else BookFoot("本役目录",()=>GoChapter(r.page.chapter),"查看正文",()=>view.tab=0);
        }
        void Compare(int c)
        {
            Push(new PageState{leaf=Leaf.Compare,chapter=c,index=ChapterEntries(c).Count-1});
        }
        void BookCompare(float y)
        {
            var list=ChapterEntries(view.chapter);
            var old=list[view.index];
            var now=list[0];
            bool Row(Entry e,float top,string tag) {
                BookHero(top,211,BookImage(e),BookName(e),Signature(e),false,tag,false,true);
                Fact(top+216,"战果",OutcomeLine(e));
                Fact(top+279,"行军抉择",OrderLine(e));
                Fact(top+342,"后话",e.page.echo>0?EchoNames[e.page.echo]:"未记");
                return Click(new Rect(BX,top,BW,211));
            }
            if(Row(old,y,"昔日")) { ReadPage(old); return; }
            if(Row(now,y+434,"最近")) { ReadPage(now); return; }
            string words=now.page.chapter==5 && !HasFu(old) && HasFu(now) && old.run>0?"这一次，点到傅肜的名字，有人应了。":
                now.Key==54 && old.Key==52?"同样是六面旗，这一次是吴军撤退。":
                now.page.chapter==8 && old.page.boats<now.page.boats && now.Key==82?"第三只酒杯，终于等到了它的主人。":
                now.page.chapter==2 && old.Key==20 && now.Key==21?"这一次，船头的位子有人坐了。":EndOf(now).Memory;
            Paragraph(BX,y+864,BW,101,words,27,Gold);
            BookFoot(list.Count>2?"换一世":"再读昔日",()=>{
                if(list.Count==2) ReadPage(old); else { if(--view.index<1) view.index=list.Count-1; BookSound(); }
            },"本役目录",()=>GoChapter(view.chapter));
        }
    }
}
