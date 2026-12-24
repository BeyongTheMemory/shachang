using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        const string DefaultName="小将军";
        const int NameLimit=4;
        string PlayerName => string.IsNullOrEmpty(journal.playerName)?DefaultName:journal.playerName;
        string nameDraft;
#if !UNITY_WEBGL || UNITY_EDITOR
        GUIStyle nameStyle;
#endif

        // Expand once, only at display time. A player's input is never a template.
        const string PlayerToken="{玩家}";
        static bool HasName(string text) => text!=null && text.IndexOf('{')>=0 && text.Contains(PlayerToken);
        string Dialogue(string text) => HasName(text)?text.Replace(PlayerToken,PlayerName):text;

        // Unity's TextField maxLength counts UTF-16 code units and can split a name.
        static string LimitName(string value)
        {
            if(value.Length<=NameLimit) return value;
            int[] starts=StringInfo.ParseCombiningCharacters(value);
            return starts.Length>NameLimit?value.Substring(0,starts[NameLimit]):value;
        }

        static bool ValidName(string value)
        {
            if(string.IsNullOrWhiteSpace(value) || value!=LimitName(value)) return false;
            for(int i=0;i<value.Length;i++) {
                if(char.IsSurrogatePair(value,i)) { i++; continue; }
                if(char.IsControl(value[i]) || char.IsSurrogate(value[i]) || value[i]=='\u2028' || value[i]=='\u2029') return false;
            }
            return true;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        Font LabelFont(string text) => body;

        [DllImport("__Internal")] static extern int ShachangPaintLabel(string text,int width,int height,
            int size,int center,int bold,int wrap,[Out] byte[] pixels);

        // Only labels that include a player name use the host canvas. Keep a small
        // cache so the HUD does not allocate a canvas or upload pixels each frame.
        sealed class NameLabel
        {
            public string text;
            public int size;
            public bool center,bold,wrap;
            public Texture2D texture;
        }
        readonly NameLabel[] nameLabels=new NameLabel[6];
        int nextLabel;
        bool DrawSystemLabel(Rect rect,string text,int size,Color color,bool center,bool bold,bool wrap)
        {
            if(Event.current.type!=EventType.Repaint || string.IsNullOrEmpty(text)) return true;
            int w=Mathf.CeilToInt(rect.width), h=Mathf.CeilToInt(rect.height);
            Texture2D texture=null;
            foreach(var item in nameLabels) {
                if(item!=null && item.text==text && item.size==size && item.center==center &&
                   item.bold==bold && item.wrap==wrap && item.texture.width==w && item.texture.height==h) {
                    texture=item.texture;
                    break;
                }
            }
            if(!texture) {
                var pixels=new byte[w*h*4];
                if(ShachangPaintLabel(text,w,h,size,center?1:0,bold?1:0,wrap?1:0,pixels)==0) return false;
                texture=new Texture2D(w,h,TextureFormat.RGBA32,false);
                texture.LoadRawTextureData(pixels);
                texture.Apply(false,true);
                if(nameLabels[nextLabel]!=null) Destroy(nameLabels[nextLabel].texture);
                nameLabels[nextLabel]=new NameLabel{text=text,size=size,center=center,bold=bold,wrap=wrap,texture=texture};
                nextLabel=(nextLabel+1)%nameLabels.Length;
            }
            var tint=GUI.color;
            GUI.color=tint*color;
            DrawProfileTexture(rect,texture);
            GUI.color=tint;
            return true;
        }

        void ReleaseNameResources()
        {
            foreach(var item in nameLabels) if(item!=null) Destroy(item.texture);
        }
#else
        Font systemFont;
        Font NameFont {
            get {
                if(!systemFont) systemFont=Font.CreateDynamicFontFromOSFont(new[]{
                    "PingFang SC","Microsoft YaHei","Noto Sans CJK SC","Hiragino Sans GB",
                    "Noto Sans","Arial","Apple Symbols","Apple Color Emoji","Segoe UI Emoji"},32);
                return systemFont?systemFont:body;
            }
        }
        Font LabelFont(string text) => HasName(text)?NameFont:body;
        void ReleaseNameResources() { if(systemFont) Destroy(systemFont); }
#endif

        void NameSetting(float y)
        {
            var fieldRect=new Rect(224,y+19,265,76);
            PixelPanel(fieldRect,Rule,Ink,4);
#if UNITY_WEBGL && !UNITY_EDITOR
            DrawSystemLabel(fieldRect,nameDraft,32,Paper,true,false,false);
            if(Click(fieldRect)) ShachangEditName(nameDraft,NameLimit);
#else
            if(nameStyle==null) {
                nameStyle=new GUIStyle { font=NameFont,fontSize=32,alignment=TextAnchor.MiddleCenter,
                    clipping=TextClipping.Clip,richText=false };
                nameStyle.normal.textColor=nameStyle.focused.textColor=Paper;
            }
            nameDraft=LimitName(GUI.TextField(fieldRect,nameDraft,nameStyle));
#endif
            string value=nameDraft.Trim();
            bool valid=ValidName(value);
            Text(55,y+9,160,52,"玩家名字",30,Paper,false,true);
            Text(55,y+59,160,42,valid?"最多 4 个字":"请输入名字",22,valid?Grey:Coral);
            if(Button(516,y+24,135,66,"保存",true,valid && value!=PlayerName)) {
                journal.playerName=nameDraft=value;
                SaveJournal();
            }
            Box(48,y+114,624,2,Rule);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void ShachangEditName(string value,int limit);
        [DllImport("__Internal")] static extern int ShachangReadName([Out] byte[] data,int size);
        [DllImport("__Internal")] static extern void ShachangCloseName();
        readonly byte[] nameBytes=new byte[512];
#endif
        Texture2D playerAvatar;
        Rect profileButton;
        bool showProfileButton;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void ShachangStartProfile();
        [DllImport("__Internal")] static extern int ShachangProfileReady();
        [DllImport("__Internal")] static extern int ShachangReadProfile([Out] byte[] data,int size);
        [DllImport("__Internal")] static extern int ShachangProfileButton(float x,float y,float w,float h);

        void ReadAvatar()
        {
            const int side=160;
            var data=new byte[side*side*4];
            if(ShachangReadProfile(data,data.Length)==0) return;
            playerAvatar=new Texture2D(side,side,TextureFormat.RGBA32,false);
            playerAvatar.LoadRawTextureData(data);
            playerAvatar.Apply(false,true);
        }
#endif

        void UpdateProfile()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if(journalPage==JournalPage.Settings) {
                int n=ShachangReadName(nameBytes,nameBytes.Length);
                if(n>=0) nameDraft=LimitName(System.Text.Encoding.UTF8.GetString(nameBytes,0,n));
            }
            if(playerAvatar) return;
            if(ShachangProfileReady()!=0) ReadAvatar();
            if(playerAvatar || !(mainMenu && journalPage==JournalPage.Closed ||
                journalPage==JournalPage.Profession || journalPage==JournalPage.Scores))
                SetProfileButton(default);
#endif
        }

        void SetProfileButton(Rect rect)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if(rect==profileButton) return;
            profileButton=rect;
            showProfileButton=ShachangProfileButton(rect.x/Screen.width,rect.y/Screen.height,
                rect.width/Screen.width,rect.height/Screen.height)!=0;
#endif
        }

        // Canvas pixels start at the top left, Unity texture data at the bottom left.
        static void DrawProfileTexture(Rect rect,Texture2D texture)
        {
            GUI.DrawTextureWithTexCoords(rect,texture,new Rect(0,1,1,-1));
        }

        void DrawPlayerName(Rect rect,int size)
        {
            Text(rect.x,rect.y,rect.width,rect.height,PlayerToken,size,Linen,true,true);
        }

        void DrawPlayerPortrait(Rect rect,StarterSet role)
        {
            if(playerAvatar) {
                float side=Mathf.Min(rect.width,rect.height);
                DrawProfileTexture(new Rect(rect.center.x-side/2,rect.center.y-side/2,side,side),playerAvatar);
            } else if(role==StarterSet.Archer) DrawHeadshot(rect,archerSheet,1261,698,206,1024);
            else if(role==StarterSet.Shield) DrawHeadshot(rect,shieldSheet,1286,696,216,2048);
            else if(role==StarterSet.Infantry) DrawHeadshot(rect,infantrySheet,1306,700,220,1024);
            else GUI.DrawTextureWithTexCoords(rect,chibiCards,CellUV(5,3,2,.013f));
        }

        // Center the face in pose 5, keeping the same proportions in both UI slots.
        static void DrawHeadshot(Rect rect,Texture2D sheet,float cx,float cy,float height,float sheetHeight)
        {
            float width=height*rect.width/rect.height;
            var uv=new Rect((cx-width/2)/1536,1-(cy+height/2)/sheetHeight,width/1536,height/sheetHeight);
            GUI.DrawTextureWithTexCoords(rect,sheet,uv);
        }

        void DrawProfile(float x,float y)
        {
            if(Event.current.type!=EventType.Repaint) return;
            if(!playerAvatar) {
                var pos=GUI.matrix.MultiplyPoint3x4(new Vector3(x+112,y+50,0));
                SetProfileButton(new Rect(pos.x,pos.y,208*GUI.matrix.m00,54*GUI.matrix.m11));
            }
            PixelPanel(new Rect(x,y,104,104),Gold,Ink);
            DrawPlayerPortrait(new Rect(x+5,y+5,94,94),journalPage==JournalPage.Profession
                ? profession : campaign?.Profession ?? StarterSet.Cavalry);
            bool rename=mainMenu && journalPage==JournalPage.Closed;
            float nameY=y+(showProfileButton?2:31);
            DrawPlayerName(new Rect(x+112,nameY,rename?132:208,42),28);
            if(rename) Text(x+244,nameY,76,42,"改名",24,Gold,true,true);
        }
    }
}
