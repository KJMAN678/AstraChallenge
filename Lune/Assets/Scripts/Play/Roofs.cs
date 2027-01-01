using System;
using System.IO;

namespace Lune.Play
{
    public sealed partial class Game
    {
        // Display preferences belong to the player, never to a world or its save slots.
        // Captures, self-tests and benchmarks construct a game without a directory.
        string roofFile;
        public bool RoofsVisible {get;private set;}=true;

        void ReadRoofSetting(string directory)
        {
            if(string.IsNullOrEmpty(directory))return;
            roofFile=Path.Combine(directory,"roofs.txt");
            try
            {
                if(File.Exists(roofFile))RoofsVisible=File.ReadAllText(roofFile).Trim()!="off";
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {
                RoofsVisible=true;
            }
        }
        void RoofButton(float x,float y,float w,float h,bool side)
        {
            bool hot=Area(x,y,w,h,Button.Roofs);
            int ink=hot?Gold:Paper;
            Rect(x+1,y+1,w-2,h-2,hot?Smoke:Jade,6);
            float cx=x+(side?20:14),cy=y+h*.5f;
            if(w>=61)
            {
                Line(cx-6,cy-1,cx-6,cy+6,ink,1.6f);
                Line(cx+6,cy-1,cx+6,cy+6,ink,1.6f);
                Line(cx-6,cy+6,cx+6,cy+6,ink,1.6f);
                if(RoofsVisible)
                {
                    Line(cx-9,cy,cx,cy-8,Gold,2);
                    Line(cx,cy-8,cx+9,cy,Gold,2);
                }
                else
                {
                    Line(cx-6,cy-1,cx+6,cy-1,Mint,1.6f);
                    Line(cx-8,cy-2,cx-5,cy-5,Mint,1.5f);
                    Line(cx-2,cy-7,cx,cy-9,Mint,1.5f);
                    Line(cx,cy-9,cx+2,cy-7,Mint,1.5f);
                    Line(cx+5,cy-5,cx+8,cy-2,Mint,1.5f);
                }
            }
            string state=RoofsVisible?"表示中":"非表示";
            if(side)
            {
                Text("屋根",x+38,y,40,h,14,ink,0,1);
                Text(state,x+83,y,52,h,13,RoofsVisible?Gold:Mint,1);
                Text("O",x+w-33,y,23,h,13,Paper,1,1);
            }
            else
            {
                float margin=w>=61?23:0;
                Text("屋根",x+margin,y+2,w-margin,h/2,13,ink,1,1);
                Text(state,x+margin,y+h/2-1,w-margin,h/2,11,RoofsVisible?Gold:Mint,1);
            }
        }
        void ToggleRoofs()
        {
            RoofsVisible=!RoofsVisible;
            Message(RoofsVisible?"屋根を表示しました":"屋根と手前の壁を隠しました");
            if(roofFile==null)return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(roofFile));
                File.WriteAllText(roofFile,RoofsVisible?"on":"off");
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {
                Message("屋根を切り替えましたが、設定を保存できませんでした");
            }
        }
    }
}
