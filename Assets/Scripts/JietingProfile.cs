using System.Runtime.InteropServices;
using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        Texture2D playerName;
        Texture2D playerAvatar;
        Rect profileButton;
        bool showProfileButton;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void ShachangStartProfile();
        [DllImport("__Internal")] static extern int ShachangProfileReady();
        [DllImport("__Internal")] static extern int ShachangReadProfile(int part,[Out] byte[] data,int size);
        [DllImport("__Internal")] static extern int ShachangProfileButton(float x,float y,float w,float h);

        static void ReadProfileTexture(ref Texture2D target,int part,int width,int height)
        {
            var data=new byte[width*height*4];
            if(ShachangReadProfile(part,data,data.Length)==0) return;
            if(target) Destroy(target);
            target=new Texture2D(width,height,TextureFormat.RGBA32,false);
            target.LoadRawTextureData(data);
            target.Apply(false,true);
        }
#endif

        void UpdateProfile()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if(playerName && playerAvatar) return;
            int ready=ShachangProfileReady();
            if((ready&1)!=0) ReadProfileTexture(ref playerName,1,384,72);
            if((ready&2)!=0) ReadProfileTexture(ref playerAvatar,2,160,160);
            if((playerName && playerAvatar) || !(mainMenu && journalPage==JournalPage.Closed ||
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
            if(playerName) DrawProfileTexture(rect,playerName);
            else Text(rect.x,rect.y,rect.width,rect.height,"神秘人",size,Linen,true,true);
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
            if(!playerName || !playerAvatar) {
                var pos=GUI.matrix.MultiplyPoint3x4(new Vector3(x+112,y+50,0));
                SetProfileButton(new Rect(pos.x,pos.y,208*GUI.matrix.m00,54*GUI.matrix.m11));
            }
            PixelPanel(new Rect(x,y,104,104),Gold,Ink);
            DrawPlayerPortrait(new Rect(x+5,y+5,94,94),journalPage==JournalPage.Profession
                ? profession : campaign?.Profession ?? StarterSet.Cavalry);
            DrawPlayerName(new Rect(x+112,y+(showProfileButton?2:31),208,42),28);
        }
    }
}
