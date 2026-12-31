using System;
using static Lune.Art.Draw;

namespace Lune.Play
{
    public sealed partial class Game
    {
        static readonly (string place,string title,string time)[] songs={
            ("町の昼","噴水通りの朝","1:36"),("町の夜","月明かりの窓","1:36"),
            ("冒険","石橋の向こうへ","1:20"),("戦闘","刃は踊る","1:04")};
        bool slidingVolume;
        float TrackStart=>pageX+125;
        float TrackWidth=>pageW-272;
        void ChangeLevel(float pointer)
            =>Music.SetVolume((int)Math.Round(100*Clamp((pointer-TrackStart)/TrackWidth,0,1)));
        void LeaveMusic()
        {
            slidingVolume=false;
            Music.Audition(null);
        }
        void SoundSwitch()
        {
            Music.ToggleMute();
            if(!MenuVisible)Message(Music.Silent?"音楽を消音しました　 U で解除":"音楽の音量　"+Music.Volume+"%");
        }
        void SongIcon(MusicCue cue,float x,float y,int color,int background)
        {
            void Stroke(float a,float b,float c,float d)=>Line(x+a,y+b,x+c,y+d,color,1.8f);
            switch(cue)
            {
                case MusicCue.Day:Icon(Mark.Sun,x,y,color,11);break;
                case MusicCue.Night:
                    Dot(x-1,y,9.6f,color);Dot(x+3,y-4,8.5f,background);
                    Icon(Mark.Diamond,x+6,y-5,color,4);break;
                case MusicCue.Road:
                    Stroke(-11,6,-3,-7);Stroke(-3,-7,5,6);Stroke(1,0,5,-5);
                    Stroke(5,-5,12,6);Stroke(-11,6,12,6);Stroke(-5,-3,0,-3);break;
                case MusicCue.Battle:
                    for(int i=-1;i<=1;i+=2)
                    {
                        Stroke(-9*i,9,8*i,-8);Stroke(-9*i,2,-2*i,9);
                        Stroke(5*i,-8,9*i,-9);Stroke(9*i,-9,8*i,-5);
                    }
                    break;
            }
        }
        void MusicPage()
        {
            Sheet("リュネの音楽","曲名を押すと試聴できます。画面を閉じると、今の場面の曲に戻ります。",562,475,Mark.Note);
            float x=pageX+26,y=pageY+125,w=pageW-52;
            Text("音量",x,y-17,42,34,15,Paper,0,1);
            Text(Music.Volume+"%",x+42,y-17,44,34,15,Gold,1,1);
            bool hot=Area(TrackStart-10,y-18,TrackWidth+20,36,Button.Volume);
            float lit=Music.Volume*.01f*TrackWidth;
            Rect(TrackStart,y-2.5f,TrackWidth,5,Smoke,2.5f);
            if(lit>0)Rect(TrackStart,y-2.5f,lit,5,Music.Silent?Faint:Gold,2.5f);
            Dot(TrackStart+lit,y,hot||slidingVolume?9:7.5f,Paper);
            Tag(Music.Silent?"消音を解除":"消音   U",x+w-94,y-18,94,36,Button.Mute,0,Music.Silent);

            float step=(pageH-225)/4;
            for(int i=0;i<songs.Length;i++)
            {
                var song=songs[i];
                var cue=(MusicCue)i;
                bool active=cue==(Music.Preview??Music.Scene);
                float top=pageY+165+i*step, h=step-6, cy=top+h/2;
                bool over=Area(x,top,w,h,Button.Listen,i);
                int bg=over?Smoke:active?Jade:Night;
                int accent=active?Gold:over?Paper:Mint;
                Rect(x,top,w,h,bg,8);
                SongIcon(cue,x+28,cy,accent,bg);
                Text(song.place,x+51,top,64,h,14,accent,0,1);
                Line(x+115,cy-10,x+115,cy+10,over?Pale:Smoke);
                Text(song.title,x+134,top,w-302,h,17,Paper,0,1);
                Text(song.time,x+w-164,top,50,h,14,Pale,1);
                string status=active?(Music.Silent?"消音中":Music.Preview.HasValue?"試聴中":"再生中"):"試聴";
                if(active && !Music.Silent)
                {
                    for(int j=0;j<4;j++)
                    {
                        float bar=5+5*(1+Sin((float)(songTime*7+j*2.2)));
                        Rect(x+w-92+4*j,cy-bar/2,2.5f,bar,Gold,1);
                    }
                }
                Text(status,x+w-75,top,62,h,14,active?Gold:Paper,1,1);
            }
            float bottom=pageY+pageH-56;
            Text("自動選曲　"+songs[(int)Music.Scene].place,x,bottom,w-175,36,14,Pale);
            bool sampling=Music.Preview.HasValue;
            Tag(sampling?"自動選曲に戻る":"閉じる　V",x+w-153,bottom,153,36,sampling?Button.StopListening:Button.Close,0,true);
        }
        double songTime;
    }
}
