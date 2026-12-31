using System.Collections.Generic;
using UnityEngine;
using Lune.Play;

namespace Lune.Player
{
    internal sealed class HudRenderer
    {
        readonly Texture2D white=Texture2D.whiteTexture;
        readonly Font sans;
        readonly GUIStyle type;
        internal HudRenderer()
        {
            // Unity's font lookup lists Hiragino Sans but fails to open its Regular
            // face on this Mac. Use an installed Japanese-capable regular face.
            var fonts=Font.GetOSInstalledFontNames();
            foreach(var name in new[]{"Arial Unicode MS","Hiragino Kaku Gothic ProN","Yu Gothic","Noto Sans CJK JP"})
            {
                if(System.Array.IndexOf(fonts,name)<0)continue;
                sans=Font.CreateDynamicFontFromOSFont(name,24);
                if(sans && sans.HasCharacter('町'))break;
                if(sans)Object.Destroy(sans);
                sans=null;
            }
            type=new GUIStyle(GUI.skin.label){wordWrap=false,clipping=TextClipping.Clip,richText=false,padding=new RectOffset(),margin=new RectOffset()};
        }
        internal void Draw(List<UIItem> commands,float scale)
        {
            var old=GUI.color;
            foreach(UIItem c in commands)
            {
                var rc=new Rect(c.x*scale,c.y*scale,c.w*scale,c.h*scale);
                Color col=new Color(((c.rgb>>16)&255)/255f,((c.rgb>>8)&255)/255f,(c.rgb&255)/255f,c.alpha);
                if(c.kind==1)
                {
                    type.font=sans;
                    type.fontSize=Mathf.RoundToInt(c.size*scale);
                    type.fontStyle=c.radius>=1?FontStyle.Bold:FontStyle.Normal;
                    type.alignment=c.align==1?TextAnchor.MiddleCenter:c.align==2?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
                    type.normal.textColor=col;
                    GUI.Label(rc,c.text,type);
                }
                else if(c.kind==3)
                {
                    Matrix4x4 m=GUI.matrix;
                    var a=rc.position;var b=rc.size;float w=c.radius*scale;
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);
                    GUI.DrawTexture(new Rect(a.x,a.y-w*.5f,Vector2.Distance(a,b),w),white,
                                 ScaleMode.StretchToFill,true,0,col,0,w*.5f);
                    GUI.matrix=m;
                }
                else
                {
                    GUI.DrawTexture(rc,white,ScaleMode.StretchToFill,true,0,col,0,
                        c.kind==2?Mathf.Min(rc.width,rc.height)*.5f:c.radius*scale);
                }
            }
            GUI.color=old;
        }
        internal void Dispose()
        {
            if(sans)Object.Destroy(sans);
        }
    }
}
