using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        // The court rig and the furniture use the same contact surfaces.
        const float RugY=.01f,RugThickness=.008f,CushionY=.54f,CushionThickness=.151f;
        internal const float RugTop=RugY+RugThickness/2;
        internal const float ThroneCushionTop=CushionY+CushionThickness/2;
        internal const float ArmrestX=.502f;
        void Rug(Geo g,V p,float w,float d,int color,int trim)
        {
            g.Box(p+Y(.004f),w,.011f,d,Shade(color,.64f));
            g.Box(p+Y(RugY),w-.07f,RugThickness,d-.07f,color);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<2;i++)
                {
                    float edge=.097f+.105f*i;
                    g.Box(p+P((w*.5f-edge)*side,.016f,0),i==0?.047f:.016f,.005f,d-edge*2,trim);
                    g.Box(p+P(0,.016f,(d*.5f-edge)*side),w-edge*2,.004f,i==0?.047f:.016f,trim);
                }
                for(float z=-d*.5f+.355f;z<d*.5f-.21f;z+=.265f)
                    g.Box(p+P((w*.5f-.15f)*side,.02f,z),.056f,.008f,.056f,trim,45);
                for(float x=-w*.5f+.105f;x<w*.5f;x+=.102f)
                    g.Box(p+P(x,.006f,side*(d*.5f+.03f)),.046f,.009f,.081f,trim);
            }
        }
        void CouncilTable(CourtView v,Heraldry c)
        {
            var a=v.plan;var g=v.table.mesh;var p=P(a.table);
            int rim=a.dark?0xbc7e4d:0xe5ac59;
            int wood=a.dark?0x50343b:0x754329;
            Rug(g,p,4.89f,4.40f,a.dark?0x782536:0x315b7c,0xd8b169);
            foreach(int x in new[]{-1,1})
            foreach(int z in new[]{-1,1})
            {
                V col=p+P(x*.896f,0,z*.55f);
                g.Pole(col,col+Y(.86f),.105f,.076f,wood);
                foreach(float y in new[]{.133f,.246f,.678f})
                    g.Pole(col+Y(y),col+Y(y+.059f),.118f,.118f,rim);
                g.Box(col+Y(.07f),.235f,.109f,.226f,wood);
                g.Beam(col+Y(.304f),col+P(-x*.36f,.726f,0),.083f,.089f,wood);
            }
            g.Box(p+Y(.732f),2.068f,.195f,1.251f,Shade(wood,.77f));
            g.Box(p+Y(.825f),2.287f,.048f,1.49f,rim);
            g.Box(p+Y(.882f),2.363f,.091f,1.54f,wood);
            for(int j=0;j<9;j++)g.Box(p+P(0,.93f,(j-4)*.17f),2.337f,.027f,.165f,r.Tone(wood,.161f));
            foreach(int side in new[]{-1,1})
            {
                g.Box(p+P(0,.937f,.756f*side),2.37f,.056f,.043f,rim);
                g.Box(p+P(side*1.163f,.933f,0),.04f,.06f,1.48f,rim);
                foreach(int sz in new[]{-1,1})
                {
                    var q=p+P(side*1.114f,.95f,sz*.704f);
                    g.Box(q,.13f,.038f,.123f,rim);g.Ball(q+Y(.018f),.035f,.018f,.035f,Dark,6,2);
                }
            }
            // Painted vellum with an inlaid river, a pass, two standards and troop markers.
            V map=p+Y(.96f);
            g.Box(map,1.964f,.03f,1.249f,0xd6ae6a);
            g.Box(map+Y(.016f),1.827f,.008f,1.141f,0xf4da99);
            g.Box(map+Y(.022f),1.794f,.006f,1.104f,0xe2c38a);
            for(int i=0;i<14;i++)
            {
                float z=(i-6.5f)*.077f;
                var river=map+P(-.13f+.108f*Sin(z*7.3f),.027f,z);
                g.Box(river,.085f,.005f,.133f,0x32858c,29*Cos(z*7.3f));
            }
            for(int i=0;i<16;i++)
            {
                float x=(i-7.5f)*.087f;
                g.Box(map+P(x,.032f,.153f*Sin(x*2.5f)+.03f*Cos(x*6)),.063f,.006f,.019f,0x945535,-16);
            }
            for(int i=0;i<10;i++)
            {
                var s=map+P(.17f+i*.061f,.025f,-.362f+.061f*Sin(i*1.61f));
                g.Pole(s,s+Y(.055f+(i%4)*.018f),.066f,.005f,0x8d8064,5);
            }
            for(int i=0;i<13;i++)
            {
                var s=map+P(-.79f+i%5*.095f,.025f,.398f-(i/5)*.085f);
                g.Pole(s,s+Y(.117f-.015f*(i%3)),.048f,.002f,0x548253,6);
            }
            for(int side=-1;side<=1;side+=2)
            {
                g.Pole(map+P(-.984f*side,.04f,-.656f),map+P(-.984f*side,.04f,.656f),.052f,.052f,0xffdda3,9);
                int cloth=side<0?0x255d91:0xa82836;
                var baseAt=map+P(.68f*side,.026f,.202f*side);
                g.Box(baseAt+Y(.041f),.216f,.072f,.16f,0xb6966a);
                for(int j=-1;j<=1;j+=2)
                {
                    g.Pole(baseAt+X(j*.073f),baseAt+P(j*.073f,.102f,0),.048f,.048f,0x806856);
                    g.Pole(baseAt+P(j*.073f,.102f,0),baseAt+P(j*.073f,.164f,0),.055f,.003f,cloth);
                }
                g.Pole(baseAt,baseAt+Y(.357f),.01f,.01f,brass,6);
                g.Ball(baseAt+Y(.356f),.021f,.021f,.021f,Gold,6,3);
                g.Tri(baseAt+Y(.344f),baseAt+Y(.207f),baseAt+P(-side*.203f,.273f,.047f),cloth);
                for(int i=0;i<3;i++)
                {
                    V pawn=map+P(side*(.287f+.089f*i),.027f,side*(.043f+.06f*Sin(i*3.9f)));
                    g.Pole(pawn,pawn+Y(.067f),.04f,.023f,cloth);
                    g.Ball(pawn+Y(.073f),.034f,.031f,.034f,cloth,7,3);
                }
            }
            for(int j=0;j<3;j++)
            {
                var wax=map+P(-1.065f,0,.591f-.123f*j);
                g.Pole(wax,wax+Y(.045f),.064f,.045f,brass);
                g.Pole(wax+Y(.042f),wax+Y(.221f-j*.044f),.035f,.034f,Pearl);
                v.light.mesh.Pole(wax+Y(.22f-j*.044f),wax+Y(.311f-j*.044f),.024f,.003f,0xffad46);
            }
            ArchiveShelf(g,P(a.table.x-.23f,0,a.bounds.z1-.56f),1.86f,c);
        }
        void ArchiveShelf(Geo g,V p,float width,Heraldry c)
        {
            g.Box(p+Y(.633f),width,1.254f,.309f,Dark);
            for(int q=0;q<3;q++)
            {
                var shelf=p+P(0,.1f+q*.39f,-.048f);
                g.Box(shelf,width+.038f,.069f,.431f,Cedar);
                for(float x=-width*.5f+.113f;x<width*.5f-.096f;x+=.115f)
                {
                    int col=r.Next(5) switch{0=>c.cloth,1=>Oxblood,2=>0x997141,3=>0x46685e,_=>0x633a2c};
                    float h=r.Range(.207f,.33f);
                    var book=shelf+P(x,.04f+h*.5f,-.12f);
                    g.Box(book,.109f,h,.216f,r.Tone(col,.16f));
                    g.Box(book+P(0,h*.29f,-.111f),.099f,.017f,.008f,brass);
                }
            }
            g.Box(p+Y(1.282f),width+.11f,.094f,.53f,Planks);
        }
        void Cot(Geo g,V p,int fabric,bool royal)
        {
            float width=royal?.974f:.84f;
            g.Box(p+Y(.203f),width,.205f,1.78f,Cedar);
            g.Box(p+Y(.342f),width-.069f,.106f,1.7f,0xe2c8a0);
            g.Box(p+P(0,.397f,-.2f),width+.019f,.083f,1.244f,fabric);
            for(int j=-1;j<=1;j+=2)
            {
                g.Box(p+P(0,.439f,j*.43f-.21f),width,.009f,.066f,royal?Gold:Stone);
                foreach(int s in new[]{-1,1})
                {
                    var foot=p+P(s*(width*.5f-.05f),0,j*.854f);
                    g.Box(foot+Y(.285f),.09f,.57f,.089f,Oak);
                    if(royal)g.Ball(foot+Y(.618f),.086f,.098f,.086f,Gold);
                }
            }
            g.Box(p+P(0,.44f,.872f),width,.479f,.071f,Cedar);
            g.Ball(p+P(0,.437f,.548f),width*.405f,.097f,.226f,Pearl,8,4);
        }
        void Bedrooms(CourtView v,Heraldry c)
        {
            var g=v.courtyard.mesh;var a=v.plan;
            for(int i=0;i<(a.dark?1:4);i++)Cot(g,P(a.FamilyBed(i)),i<2?c.cloth:0x53746c,true);
            for(int i=0;i<8;i++)Cot(g,P(a.Bed(i)),a.dark?0x722e46:i%2==0?0x43546f:0x326369,false);
            ArchiveShelf(g,P(a.quarters.x+.47f,0,a.bounds.z1-.584f),1.61f,c);
            Rug(g,P(a.quarters+new Spot(0,-1.24f)),3.21f,1.54f,a.dark?0x4a314e:0x7f3533,0xd19857);
            var toy=P(a.quarters+new Spot(-1.08f,-.974f),.049f);
            for(int i=0;i<5;i++)
                g.Box(toy+Rad(i*2.63f)*.212f,.143f,.129f,.127f,i%2==0?Gold:c.cloth,31*i);
            g.Ball(toy+X(.22f),.124f,.136f,.124f,Brick);
        }
        void FurnishHall(CourtView v,Heraldry c)
        {
            var a=v.plan;var g=v.garden.mesh;
            var p=P(a.throne);
            Rug(g,p-Z(1.73f),2.63f,5.21f,c.cloth,0xe3aa54);
            var seat=p+Z(.55f);
            g.Box(seat+Y(.091f),1.69f,.157f,1.11f,c.edge);
            g.Box(seat+Y(.329f),1.08f,.372f,.839f,Dark);
            g.Box(seat+Y(CushionY),.92f,CushionThickness,.821f,c.cloth);
            g.Box(seat+P(0,1.27f,.406f),1.114f,1.923f,.198f,brass);
            g.Box(seat+P(0,1.33f,.344f),.932f,1.62f,.173f,c.cloth);
            for(int side=-1;side<=1;side+=2)
            {
                var arm=seat+X(side*ArmrestX);
                g.Box(arm+Y(.727f),.134f,.452f,.841f,Oak);
                g.Box(arm+Y(.975f),.165f,.087f,.891f,brass);
                g.Box(arm+P(0,1.24f,.374f),.148f,2.02f,.161f,Gold);
                g.Pole(arm+P(0,2.19f,.374f),arm+P(0,2.631f,.374f),.133f,.001f,brass,5);
                g.Ball(arm+P(0,.96f,-.433f),.122f,.112f,.141f,Gold);
                g.Beam(arm+P(0,2.18f,.41f),seat+P(0,2.63f,.41f),.133f,.148f,brass);
            }
            for(int j=-1;j<2;j++)g.Box(seat+P(j*.18f,1.756f-Math.Abs(j)*.124f,.255f),.137f,.137f,.031f,Gold,0,0,45);
            p=P(a.dining);
            Rug(g,p,4.54f,3.15f,a.dark?0x54414a:0x5f5540,0xb69067);
            for(int side=-1;side<=1;side+=2)
            {
                foreach(int end in new[]{-1,1})
                    g.Box(p+P(side*1.26f,.409f,end*.46f),.182f,.78f,.182f,Oak);
                g.Box(p+P(side*1.26f,.187f,0),.21f,.134f,1.33f,Oak);
            }
            g.Box(p+Y(.782f),3.117f,.127f,1.21f,Cedar);
            for(int i=0;i<6;i++)g.Box(p+P(0,.85f,(i-2.5f)*.204f),3.19f,.051f,.201f,r.Tone(Planks,.18f));
            g.Box(p+Y(.879f),3.237f,.019f,.394f,c.cloth);
            for(int i=0;i<6;i++)
            {
                float u=(i%3-1)*1.12f,f=i<3?1:-1;
                var dish=p+P(u,.884f,f*.367f);
                g.Pole(dish,dish+Y(.032f),.139f,.192f,Pearl,11);
                g.Disc(dish+Y(.034f),.131f,0x934326,11);
                g.Ball(dish+Y(.079f),.115f,.069f,.089f,0xc47529);
                g.Ball(dish+P(.077f,.092f,-.079f),.066f,.062f,.068f,i%2==0?Pine:Brick);
                var mug=dish+X(.283f);
                g.Pole(mug,mug+Y(.213f),.063f,.08f,SilverCup);
                g.Disc(mug+Y(.214f),.065f,Dark);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var pitcher=p+P(side*.533f,.886f,0);
                g.Pole(pitcher,pitcher+Y(.211f),.152f,.108f,Clay);
                g.Pole(pitcher+Y(.21f),pitcher+Y(.337f),.074f,.089f,Clay);
                g.Pole(pitcher+Y(.32f),pitcher+Y(.363f),.084f,.105f,Gold);
            }
            if(a.dark)g=v.courtyard.mesh;
            var yard=P(a.training);
            for(int i=0;i<24;i++)
            {
                var direction=Rad(Tau*i/24);
                g.Box(yard+direction*1.6f,.378f,.014f,.083f,c.edge,i*15);
            }
            var target=yard+Z(1.214f);
            g.Box(target+Y(.11f),.82f,.156f,.647f,Oak);
            v.target=Add(a.dark?"Fort practice target":"Royal practice target");
            g=v.target.mesh;
            v.target.position=target;
            g.Pole(default,Y(1.65f),.086f,.085f,Cedar);
            for(int i=0;i<4;i++)
            {
                var n=Y(1.25f)-Z(i*.043f);
                float radius=.5f-i*.122f;
                g.Pole(n,n-Z(.047f),radius,radius,i%2==0?Oxblood:Pearl,14);
            }
            for(int i=0;i<v.chips.Length;i++)
            {
                var chip=v.chips[i]=Add("Practice splinter");
                chip.mesh.Pole(-Y(.046f),Y(.043f),.014f,.004f,i%2==0?0xf7ca83:0xb87b3c,4);
                chip.visible=chip.casts=false;
            }
        }
        const int SilverCup=0x989691;
        void PalaceGarden(CourtView v,Heraldry c)
        {
            var g=v.courtyard.mesh;var a=v.plan;
            var p=P(a.centre);
            g.Pole(p,p+Y(.144f),.918f,.91f,c.dark,12);
            g.Pole(p+Y(.144f),p+Y(.361f),.836f,.876f,c.edge,12);
            g.Disc(p+Y(.364f),.763f,0x418895,15);
            g.Pole(p+Y(.37f),p+Y(.927f),.18f,.117f,c.rock,10);
            g.Pole(p+Y(.87f),p+Y(1.13f),.178f,.461f,c.edge,12);
            g.Disc(p+Y(1.132f),.394f,0x73adab,12);
            g.Ball(p+Y(1.298f),.145f,.213f,.145f,Gold);
            for(int i=0;i<6;i++)
            {
                var d=Rad(Tau*i/6);
                g.Pole(p+d*.383f+Y(1.11f),p+d*.607f+Y(.364f),.021f,.031f,0x98d2cf,5);
            }
            for(int s=-1;s<=1;s+=2)
            {
                // Stone tubs flanking the open walk from gate to great hall.
                foreach(float z in new[]{11.13f,15.07f,16.13f,21.12f})
                {
                    var tub=P(a.gate.x+2.39f*s,0,z);
                    g.Pole(tub,tub+Y(.345f),.275f,.356f,c.rock);
                    g.Pole(tub+Y(.301f),tub+Y(.413f),.369f,.37f,c.edge);
                    g.Ball(tub+Y(.626f),.397f,.434f,.374f,r.Tone(Moss,.2f),9,5);
                    for(int j=0;j<8;j++)
                    {
                        var d=Rad(j*2.41f);
                        var flower=tub+Y(.764f+j*.023f)+d*(.4f-j*.017f);
                        g.Ball(flower,.068f,.058f,.067f,j%3==0?Gold:j%2==0?0xd67c6b:Pearl,5,3);
                    }
                }
            }
            p=P(-28.1f,.002f,12.72f);
            Crate(g,p,.96f);Crate(g,p-X(.82f),.86f);
            Barrel(g,p+X(.91f),.95f);
            Barrel(g,p+P(-.47f,0,.58f),.8f);
        }
    }
}
