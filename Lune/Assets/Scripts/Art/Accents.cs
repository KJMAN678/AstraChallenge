using System;
using V=System.Numerics.Vector3;
using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Walker
    {
        void Apron(Geo g)
        {
            g.Face(P(-.159f,-.43f,.242f),P(.159f,-.43f,.242f),
                   P(.154f,.10f,.151f),P(-.154f,.10f,.151f),Chestnut,cloth);
            g.Box(P(.033f,-.153f,.208f),.184f,.117f,.044f,Leather,0,9);
        }
        void Adorn(Geo g)
        {
            for(int i=-1;i<=1;i+=2)
            {
                if(person.species==Species.Demon)
                {
                    g.Pole(P(i*.073f,.136f,.025f),P(i*.151f,.243f,-.062f),.06f,.032f,Chestnut,6);
                    g.Pole(P(i*.151f,.243f,-.062f),P(i*.116f,.319f,-.103f),.036f,0,Thread,6);
                }
                if(person.species==Species.Beastfolk)
                {
                    var a=P(i*.09f,.243f,-.05f);
                    g.Pole(P(i*.069f,.12f,-.006f),a,.077f,0,hair,6);
                    g.Tri(P(i*.037f,.154f,.052f),P(i*.129f,.151f,.042f),a+Z(.006f),0xbd805c);
                }
            }
            if(person.species==Species.Dwarf && !woman && person.Adult)
            {
                g.Pole(P(0,-.206f,.126f),P(0,-.064f,.035f),.028f,.099f,hair,9);
                g.Pole(P(0,-.181f,.116f),P(0,-.158f,.093f),.042f,.056f,Buckle,9);
                g.Pole(P(0,-.251f,.17f),P(0,-.176f,.107f),.01f,.039f,hair,6);
            }
            if(!person.Adult)return;
            if(person.job==Profession.Bard)
            {
                g.Lathe(default,0x824029,12,new Band(.08f,.196f),new Band(.124f,.178f,.19f),
                    new Band(.164f,.146f,.133f,.018f,.052f),new Band(.17f,.067f));
                g.Beam(P(-.138f,.12f,0),P(-.238f,.359f,-.095f),.015f,.015f,Buckle);
                g.Pole(P(-.158f,.182f,-.023f),P(-.238f,.359f,-.095f),.044f,0,0x478e89,6);
            }
            if(person.job==Profession.Priest)
            {
                g.Pole(Y(.124f),Y(.185f),.121f,.106f,Linen,10);
                g.Pole(Y(.118f),Y(.133f),.129f,.127f,Buckle,12);
                g.Beam(P(0,.142f,.126f),P(0,.174f,.119f),.018f,.015f,Buckle);
            }
        }
    }
}
