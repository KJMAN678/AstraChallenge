using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    // Parts share the same metre-scale shoulder, elbow, hip and knee anchors.
    public sealed partial class Walker : Actor
    {
        const int Iron=0x627181, Edge=0xb8bdba, Chain=0x40495a, Leather=0x6e3724,
            Chestnut=0x49231c, Black=0x342429, Buckle=0xdd9d43, Thread=0xe6c38d, Linen=0xefe1bf;
        readonly int cloth,cloth2,hair,skin,lip,boot;
        readonly bool woman,armour,robe,apron,wizard;
        readonly Piece body,head,wrap,book,sword,shield,shade,tool,stowedHilt;
        readonly Piece[] thighs=new Piece[2], calves=new Piece[2], feet=new Piece[2],
            sleeves=new Piece[2],bracers=new Piece[2],hands=new Piece[2];
        readonly float size;
        public readonly Person person;

        public static float Stature(Person p)=>p.Stature;
        public Walker(Person p,bool ruler=false,bool captain=false)
        {
            person=p;
            woman=p.female;
            var job=p.job;
            wizard=p.Adult && job==Profession.Mage;
            armour=p.Adult && (job==Profession.Warrior||job==Profession.Guard||job==Profession.Hero);
            apron=p.form==BeastKind.Hearth || p.Adult && (job==Profession.Merchant||job==Profession.Smith);
            robe=wizard||p.Adult && job==Profession.Priest||apron;
            cloth=job switch{
                Profession.Hero=>0xf7ebac,Profession.Warrior=>0xad2723,Profession.Guard=>0x315d89,Profession.Priest=>0xeae1cc,
                Profession.Merchant=>0x3b6353,Profession.Smith=>0x693329,Profession.Bard=>0xc77728,
                Profession.Mage=>0x674482,_=>0x39494c};
            if(p.Child)cloth=(p.id%5) switch {0=>0x447a76,1=>0xbc6739,2=>0x6684a3,3=>0xa46b81,_=>0xb68b41};
            if(p.royal)cloth=p.Child?0x256d80:0x274e7a;
            if(p.foreigner)cloth=0x08746d;
            if(captain)cloth=0x204969;
            if(ruler)cloth=p.army?0x782344:0x1e4773;
            if(p.id>2)cloth=Shade(cloth,.83f+(p.id%4)*.116f);
            cloth2=Shade(cloth,.69f);
            skin=p.skinTone!=0?p.skinTone:p.species==Species.Demon?0xb17478:p.id==0?0xcd895c:p.id==1?0xe0a273:p.id==2?0xf3c099:
                p.id%5==0?0x9d5a40:p.id%3==1?0xbf7753:0xe8ac81;
            if(p.form==BeastKind.Hearth)skin=0x749559;
            lip=Mix(skin,0x6d2422,.59f);
            hair=p.age>=64?0xc4b4a3:p.hair!=0?p.hair:p.id==0?0x683021:p.id==1?0x543022:p.id==2?0x83412a:
                p.id%3==0?0x42251e:p.id%3==1?0xb27732:0x564039;
            boot=p.id==0?0x462d24:0x52372e;
            size=p.form==BeastKind.Hearth?.79f:Stature(p);
            body=Add(p.name+" torso");head=Add("Head");
            shade=Add("Contact",Surface.Shade);
            wrap=Add("Cloth");sword=Add("Sword");shield=Add("Scabbard");book=Add("Book");tool=Add("Trade");
            if(p.age<3)
            {
                Swaddle(body.mesh,wrap.mesh);
                FaceAndHair(head.mesh,false);
                Contact(shade.mesh);
                yaw=p.heading;return;
            }
            Torso(body.mesh);FaceAndHair(head.mesh,ruler);
            if(p.foreigner && p.hasArmour)
            {
                // A forked sea-green standard travels with the Nord captain.
                var g=body.mesh;
                var mast=P(-.27f,1.49f,-.27f);
                g.Pole(mast-Y(1.41f),mast,.023f,.023f,Leather);
                g.Pole(mast,mast+Y(.142f),.051f,0,Buckle);
                for(int j=0;j<2;j++)
                {
                    V a=mast-Y(.054f+j*.165f),b=a-Y(.165f);
                    V tip=a-X(.5f)-Y(j*.165f)+Z(.067f),fold=a-X(.29f)-Z(.052f);
                    g.Face(a,b,fold-Y(.165f),fold,0x08776d);
                    g.Tri(fold,fold-Y(.165f),tip,0x0e8b86);
                }
                g.Box(mast+P(-.15f,-.217f,-.023f),.105f,.105f,.041f,0xffdb76,0,0,45);
            }
            if(p.Champion)
            {
                var c=P(0,.344f,.18f);
                body.mesh.Box(c,.1f,.1f,.017f,0x9a622c,0,0,45);
                body.mesh.Box(c+Z(.014f),.045f,.165f,.018f,0xffcf55);
                body.mesh.Box(c+Z(.015f),.114f,.036f,.02f,0xffed9c);
            }
            if(ruler)
            {
                crown=Add("Sovereign crown");
                Regalia.Crown(crown.mesh,default,1.02f);
            }
            if(armour||wizard || p.royal)Cloak(wrap.mesh);else if(apron && woman)Skirt(wrap.mesh);else if(apron)Apron(wrap.mesh);
            Grimoire(book.mesh);
            if(p.Adult)
            {
                Forge.Sword(sword.mesh,p.swordTier);
                Sheath(shield.mesh);
                stowedHilt=Add("Sheathed hilt");
                Forge.SwordGrip(stowedHilt.mesh);
                if(p.swordTier>0)
                {
                    int inlay=p.swordTier==1?0xd8b467:0x76ecff;
                    for(int i=0;i<3;i++)shield.mesh.Pole(Y(-.12f-.066f*i),Y(-.14f-.066f*i),.062f,.062f,inlay,8);
                }
            }
            if(p.Adult && p.job==Profession.Warrior)
            {
                greatsword=Add("Practice greatsword");
                TrainingBlade.Build(greatsword.mesh);
                greatsword.visible=false;
            }
            Contact(shade.mesh);
            for(int i=0;i<2;i++)
            {
                int side=i==0?-1:1;
                thighs[i]=Add("Thigh");calves[i]=Add("Shin");feet[i]=Add("Foot");
                sleeves[i]=Add("Upper arm");bracers[i]=Add("Forearm");hands[i]=Add("Fingers");
                Leg(thighs[i].mesh,calves[i].mesh,feet[i].mesh,side);
                Arm(sleeves[i].mesh,bracers[i].mesh,hands[i].mesh,side);
            }
            if(p.Adult && p.job==Profession.Bard)MakeRings();
            else if(p.Adult)Accessory(tool.mesh);
            if(p.Adult){MakeBaton();WorkProps();}
            if(p.form==BeastKind.Hearth || captain || p.royal || ruler)CourtDress(p,ruler,captain);
            yaw=p.heading;
        }

        void Torso(Geo g)
        {
            float width=woman?.92f:1;
            // Waist is local Y=.136, clavicle .490, neck .569
            int coat=armour?Chain:apron?Linen:cloth;
            g.Lathe(default,coat,12,new Band(-.113f,.199f,.14f),new Band(.024f,.181f,.125f),
                new Band(.154f,.139f*width,.109f),new Band(.292f,.177f*width,.123f),
                new Band(.397f,.199f*width,.139f,.017f),new Band(.477f,.201f*width,.119f,.003f),new Band(.532f,.089f,.071f));
            g.Pole(Y(.47f),Y(.624f),.064f,.062f,skin,10);
            if(armour)
            {
                for(int j=0;j<4;j++)
                {
                    float y=j*.054f;
                    g.Lathe(default,j==1?Shade(Iron,.8f):Iron,10,
                        new Band(.041f+y,.186f-.008f*j,.151f-.007f*j),
                        new Band(.092f+y,.163f-.007f*j,.129f-.006f*j));
                }
                g.Lathe(default,Iron,10,new Band(.186f,.157f,.14f),new Band(.293f,.196f,.14f),
                    new Band(.39f,.217f,.158f,.019f),new Band(.475f,.208f,.125f),new Band(.501f,.118f,.10f));
                foreach(int j in new[]{-1,1})
                {
                    g.Beam(P(.11f*j,.451f,.131f),P(.012f*j,.326f,.171f),.019f,.012f,Buckle);
                    for(int q=0;q<3;q++)g.Ball(P(j*.129f,.29f+q*.04f,.111f),.01f,.01f,.015f,Buckle,5,2);
                }
            }
            if(person.armourTier>0)
            {
                int plate=person.armourTier==1?0x52697f:0x204668;
                int crest=person.armourTier==1?0xebbd77:0x86ecfc;
                g.Lathe(default,plate,12,new Band(.20f,.178f,.153f),new Band(.302f,.21f,.159f),
                    new Band(.39f,.23f,.174f,.016f),new Band(.471f,.215f,.146f),new Band(.491f,.133f,.132f));
                for(int side=-1;side<=1;side+=2)
                    g.Beam(P(.165f*side,.434f,.144f),P(0,.304f,.186f),.027f,.026f,crest);
                g.Box(P(0,.39f,.203f),.074f,.074f,.027f,crest,0,0,45);
                g.Box(P(0,.39f,.221f),.041f,.041f,.013f,plate,0,0,45);
            }
            if(apron)
            {
                g.Lathe(default,cloth,10,new Band(-.156f,.207f,.17f),new Band(.135f,.153f,.128f),new Band(.197f,.156f,.13f));
                g.Box(P(0,.293f,.134f),.245f,.294f,.036f,cloth,0,6);
                foreach(int side in new[]{1,-1})
                    g.Beam(P(.113f*side,.424f,.146f),P(.103f*side,.519f,.011f),.035f,.029f,cloth2);
            }
            if(!armour && !apron)
            {
                g.Beam(P(.15f,.47f,.088f),P(-.109f,.16f,.11f),.04f,.042f,Leather);
                g.Box(P(.053f,.351f,.15f),.055f,.052f,.01f,Buckle,0,0,41);
            }
            if(!apron)
            {
                g.Lathe(default,cloth2,12,new Band(.456f,.241f,.164f),new Band(.527f,.185f,.14f),new Band(.558f,.093f,.077f));
                g.Lathe(default,cloth,10,new Band(.45f,.119f,.139f,.036f),new Band(.525f,.192f,.162f),
                    new Band(.565f,.124f,.101f));
                g.Ball(P(-.108f,.474f,.129f),.04f,.041f,.019f,Buckle);
                g.Ball(P(-.108f,.474f,.147f),.025f,.025f,.014f,wizard?0x379ba4:0x69413a);
            }
            g.Lathe(default,Chestnut,12,new Band(.096f,.178f,.147f),new Band(.152f,.17f,.137f));
            g.Box(P(0,.124f,.147f),.082f,.063f,.027f,Buckle);
            g.Box(P(0,.124f,.164f),.047f,.039f,.01f,Leather);
            g.Box(P(-.168f,.027f,.058f),.099f,.161f,.139f,Leather,17);
            g.Box(P(-.183f,.071f,.065f),.102f,.064f,.149f,0x91563a,17);
            g.Ball(P(-.169f,.058f,.143f),.016f,.014f,.011f,Buckle);
        }

        void FaceAndHair(Geo g,bool ruler)
        {
            // Adult head 0.244 m high with a narrow jaw and a projecting brow.
            int shadow=Shade(skin,.76f);
            float width=woman?.088f:.094f;
            g.Lathe(default,skin,12,
                new Band(-.106f,.037f,.048f,.046f),
                new Band(-.084f,width*.73f,.081f,.023f),
                new Band(-.026f,width*.95f,.096f,.014f),
                new Band(.026f,width,.102f,.006f),
                new Band(.082f,width*.97f,.099f,.001f),
                new Band(.122f,width*.68f,.076f,-.002f),
                new Band(.142f,.027f,.035f));
            g.Lathe(default,Mix(skin,0xffddc6,.12f),6,new Band(-.045f,.017f,.014f,.111f),
                new Band(-.035f,.018f,.023f,.111f),new Band(.023f,.009f,.009f,.099f));
            g.Box(P(0,-.063f,.107f),.042f,.006f,.005f,lip);
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                g.Ball(P(.091f*s,-.008f,.001f),.021f,.036f,.025f,Shade(skin,.94f));
                if(person.species==Species.Elf)g.Pole(P(.081f*s,-.016f,.005f),P(.177f*s,.068f,-.06f),.028f,0,skin,6);
                var eye=P(.036f*s,-.005f,.103f);
                g.Box(eye,.035f,.013f,.007f,0xffe2bd,22*s);
                g.Box(eye+P(-.002f*s,.002f,.005f),.015f,.016f,.007f,0x2e1c1a,22*s);
                g.Box(eye+Y(.008f),.041f,.005f,.01f,Chestnut,22*s);
                g.Box(eye+P(.003f*s,.023f,-.002f),.048f,.01f,.012f,hair,23*s,0,s*9);
                g.Box(P(.055f*s,-.033f,.089f),.023f,.011f,.009f,Mix(skin,0xd26449,.36f),38*s);
                if(woman && person.Adult)g.Ball(P(.104f*s,-.046f,.015f),.012f,.022f,.012f,Buckle);
            }
            if(!woman && person.Adult)
            {
                g.Lathe(default,Mix(hair,skin,.23f),10,new Band(-.126f,.046f,.042f,.05f),new Band(-.089f,.072f,.079f,.026f),
                    new Band(-.073f,.074f,.067f,.015f));
                for(int s=-1;s<=1;s+=2)
                {
                    g.Beam(P(.017f*s,-.1f,.079f),P(.081f*s,-.029f,.057f),.029f,.031f,hair);
                    g.Box(P(.022f*s,-.053f,.107f),.047f,.012f,.018f,hair,15*s,0,-13*s);
                }
            }
            g.Ball(P(0,.076f,-.017f),.113f,.106f,.118f,hair,10,5);
            g.Ball(P(0,.011f,-.069f),.104f,.119f,.082f,Shade(hair,.74f),10,4);
            var rng=new Seed(person.id+234);
            for(int j=0;j<14;j++)
            {
                float angle=j*Tau/14;
                var start=Rad(angle)*.088f+Y(.118f);
                float y=.023f+.098f*Cos(angle);
                g.Pole(start,Rad(angle+.178f)*.137f+Y(y+rng.Range(-.038f,.008f)),.052f,.005f,rng.Tone(hair,.22f),6);
            }
            for(int i=0;i<5;i++)
            {
                var from=P(.052f-i*.025f,.112f,.071f);
                var end=P(.012f-i*.026f,rng.Range(.02f,.068f),.109f-Math.Max(0,i-2)*.012f);
                g.Pole(from,end,.035f,.003f,rng.Tone(hair,.17f),6);
            }
            if(!ruler && (woman || wizard))
            {
                if(wizard)
                {
                    foreach(int s in new[]{-1,1})g.Pole(P(.084f*s,.08f,-.03f),P(.099f*s,-.238f,-.052f),.054f,.033f,hair,6);
                    g.Lathe(default,cloth2,16,new Band(.067f,.313f,.327f),new Band(.092f,.315f,.329f),new Band(.135f,.154f,.164f));
                    g.Lathe(default,cloth,12,new Band(.124f,.165f),new Band(.294f,.106f,.117f,-.021f,.009f),
                        new Band(.398f,.072f,.078f,-.064f,.059f),new Band(.418f,.036f,.047f,-.1f,.155f),
                        new Band(.36f,0,0,-.132f,.225f));
                    g.Lathe(default,Leather,12,new Band(.132f,.175f),new Band(.191f,.151f,.16f,-.007f));
                    g.Box(P(.025f,.165f,.155f),.083f,.081f,.02f,Buckle,8,0,45);
                    g.Box(P(.025f,.165f,.174f),.05f,.045f,.028f,0x2c9995,8,0,45);
                    g.Ball(P(.221f,.361f,-.132f),.021f,.029f,.022f,Buckle);
                }
                else
                {
                    g.Ball(P(0,.083f,-.145f),.074f,.075f,.071f,hair);
                    if(apron)
                    {
                        g.Lathe(P(0,0,-.014f),Linen,10,new Band(.057f,.118f,.135f),new Band(.097f,.134f,.143f,-.019f),
                            new Band(.162f,.112f,.121f,-.035f),new Band(.19f,.065f,.062f,-.084f));
                        g.Pole(P(0,.047f,-.139f),P(.076f,-.128f,-.167f),.057f,.032f,Linen,5);
                    }
                }
            }
            Adorn(g);
            if(!ruler && person.Adult && person.job==Profession.Guard)
            {
                g.Lathe(default,Iron,12,new Band(.024f,.155f),new Band(.076f,.125f),
                    new Band(.163f,.096f),new Band(.221f,.024f));
                g.Pole(Y(.022f),Y(.036f),.161f,.161f,Edge,12);
            }
        }
        void Arm(Geo upper,Geo lower,Geo hand,int side)
        {
            int sleeve=apron?Linen:armour?Chain:cloth;
            upper.Lathe(default,sleeve,9,new Band(-.34f,.058f),new Band(-.263f,.069f),
                new Band(-.173f,.081f),new Band(-.059f,.093f),new Band(.006f,.069f),new Band(.042f,.018f));
            if(armour)
            {
                upper.Lathe(default,Iron,9,new Band(-.147f,.119f),new Band(-.081f,.132f),
                    new Band(.024f,.112f),new Band(.067f,.075f),new Band(.073f,.03f));
                upper.Pole(Y(-.143f),Y(-.126f),.124f,.126f,Edge,9);
                upper.Pole(Y(-.211f),Y(-.151f),.098f,.111f,Iron,9);
                upper.Ball(P(side*.122f,-.063f,0),.014f,.022f,.021f,Buckle);
            }
            upper.Ball(Y(-.309f),.061f,.06f,.062f,sleeve);
            lower.Lathe(default,apron?skin:armour?Leather:cloth2,8,new Band(-.277f,.042f),new Band(-.208f,.046f),
                        new Band(-.08f,.067f),new Band(0,.056f));
            if(!apron)
            {
                lower.Pole(Y(-.241f),Y(-.073f),.054f,wizard?.102f:.078f,armour?Iron:cloth,9);
                lower.Pole(Y(-.257f),Y(-.229f),.055f,.058f,armour?Chestnut:Buckle,9);
                lower.Pole(Y(-.095f),Y(-.068f),.077f,.08f,armour?Edge:Buckle,9);
            }
            else upper.Pole(Y(-.311f),Y(-.237f),.085f,.076f,Shade(Linen,.91f),10);
            int tint=armour?0x522f1f:skin;
            hand.Lathe(default,tint,8,new Band(-.13f,.024f,.031f,.018f),new Band(-.079f,.039f,.053f),
                      new Band(-.027f,.032f,.044f),new Band(.016f,.031f,.032f));
            hand.Ball(P(-.027f*side,-.063f,.041f),.02f,.045f,.018f,Shade(tint,.95f));
        }

        void Leg(Geo upper,Geo lower,Geo shoe,int side)
        {
            int trouser=armour?0x3f3840:robe?cloth2:0x584034;
            upper.Lathe(default,trouser,9,new Band(-.441f,.067f,.071f),new Band(-.337f,.079f,.087f),
                new Band(-.136f,.096f,.116f),new Band(.009f,.096f,.119f),new Band(.064f,.08f,.109f));
            if(robe)upper.Pole(Y(-.404f),Y(-.026f),.108f,.119f,cloth2,9);
            lower.Ball(default,.075f,.076f,.081f,trouser);
            lower.Lathe(default,boot,9,new Band(-.422f,.052f,.062f),new Band(-.363f,.06f,.078f),
                new Band(-.296f,.059f,.067f),new Band(-.124f,.088f,.098f,-.015f),new Band(-.056f,.078f,.086f));
            lower.Pole(Y(-.142f),Y(-.074f),.097f,.093f,Leather,10);
            lower.Pole(Y(-.123f),Y(-.094f),.099f,.098f,Chestnut,10);
            lower.Box(P(side*.091f,-.108f,.031f),.011f,.031f,.045f,Buckle);
            lower.Pole(Y(-.377f),Y(-.351f),.078f,.076f,Chestnut,9);
            if(armour)
            {
                lower.Ball(P(0,-.012f,.048f),.088f,.102f,.071f,Iron,8,4);
                lower.Ball(P(0,-.012f,.107f),.04f,.055f,.017f,Edge,6,3);
                lower.Pole(P(0,-.318f,.044f),P(0,-.117f,.061f),.049f,.066f,Shade(Iron,.86f),8);
            }
            shoe.Lathe(default,boot,9,new Band(-.081f,.079f,.151f,.052f),new Band(-.044f,.082f,.152f,.056f),
                        new Band(.019f,.067f,.107f,.026f),new Band(.06f,.061f,.077f));
            shoe.Lathe(default,0x291e1a,9,new Band(-.104f,.077f,.15f,.054f),new Band(-.076f,.082f,.157f,.054f));
        }
        void Cloak(Geo g)
        {
            for(int i=0;i<12;i++)
            {
                V End(int j,float t)
                {
                    float u=(j-6)/6f;
                    return P(u*(.188f+.166f*t),-.883f*t+.043f*u*u+.012f*Cos(j*3.14159f),
                             -.145f-.135f*t+.082f*u*u+.03f*Cos(j*3.14159f));
                }
                int c=Shade(cloth,i%2==0?1f:.839f);
                g.Face(End(i+1,1),End(i,1),End(i,0),End(i+1,0),cloth2,c);
                g.Face(End(i+1,.96f)-Z(.002f),End(i,.96f)-Z(.002f),End(i,.938f)-Z(.002f),
                        End(i+1,.938f)-Z(.002f),wizard?Buckle:0xd78348);
            }
        }
        void Skirt(Geo g)
        {
            g.Lathe(default,cloth,14,new Band(-.718f,.286f,.241f),new Band(-.422f,.237f,.218f),
                new Band(-.073f,.198f,.163f),new Band(.109f,.166f,.127f));
            g.Lathe(default,cloth2,14,new Band(-.679f,.291f,.246f),new Band(-.628f,.283f,.241f));
            g.Face(P(-.19f,-.599f,.243f),P(.19f,-.599f,.243f),
                P(.132f,.114f,.148f),P(-.132f,.114f,.148f),0xa88d66,Linen);
        }
        static void Grimoire(Geo g)
        {
            for(int i=-1;i<=1;i+=2)
            {
                int n=g.Count;
                g.Box(X(.10f*i),.205f,.044f,.269f,Thread);
                g.Box(X(.101f*i)-Y(.029f),.214f,.014f,.282f,Leather);
                g.Box(X(.101f*i)+Y(.022f),.194f,.007f,.256f,Linen);
                for(int j=0;j<6;j++)g.Box(P(.095f*i,.027f,.081f-.029f*j),.127f,.003f,.006f,Leather);
                g.Spin(n,default,Rotation(0,0,13*i));
            }
        }
        static void Sheath(Geo g)
        {
            g.Lathe(default,Chestnut,8,new Band(-.94f,.034f,.027f),new Band(-.84f,.044f,.028f),new Band(-.037f,.061f,.028f));
            g.Pole(Y(-.962f),Y(-.88f),.029f,.051f,Buckle,7);
            g.Pole(Y(-.076f),Y(-.021f),.066f,.064f,Buckle,8);
        }
        void Accessory(Geo g)
        {
            if(wizard || person.job==Profession.Priest)
            {
                g.Pole(Y(-.86f),Y(.77f),.018f,.035f,Leather);
                g.Pole(Y(.553f),Y(.75f),.038f,.045f,Buckle);
                g.Ball(Y(.831f),.067f,.107f,.067f,0x34d7ce,6,3);
                for(int i=0;i<2;i++)g.Pole(Y(.686f),P(.088f*(i*2-1),.883f,0),.032f,.014f,Buckle,6);
            }
            else if(person.job==Profession.Smith)
            {
                g.Pole(Y(-.149f),Y(.382f),.027f,.026f,Chestnut);
                g.Box(Y(.31f),.115f,.124f,.224f,Iron);
                g.Box(P(0,.31f,.098f),.121f,.13f,.09f,Chain);
                g.Box(Y(.303f),.119f,.138f,.037f,Buckle);
            }
            else if(person.job==Profession.Tamer)
            {
                g.Pole(Y(-.46f),Y(.53f),.023f,.028f,Chestnut);
                for(int i=0;i<13;i++)
                {
                    V End(int n)=>P(.143f*Sin(n*Tau/16),.644f-.153f*Cos(n*Tau/16),0);
                    g.Beam(End(i),End(i+1),.034f,.034f,Buckle);
                }
            }
            else if(apron)g.Pole(-Y(.012f),Y(.012f),.046f,.046f,Buckle,10);
        }
        static void Contact(Geo g)
        {
            for(int i=0;i<16;i++)
            {
                int n=g.Count;
                V a=Rad(i*Tau/16),b=Rad((i+1)*Tau/16);
                g.Tri(default,P(a.X*.534f,0,a.Z*.459f),P(b.X*.534f,0,b.Z*.459f),0xfefefe);
                g.colors[n+1]=g.colors[n+2]=0;
            }
        }
    }
}
