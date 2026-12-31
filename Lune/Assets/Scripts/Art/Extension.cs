using static Lune.Art.Draw;

namespace Lune.Art
{
    public sealed partial class Village
    {
        readonly Piece[] additions=new Piece[Town.Houses.Length-Town.OriginalBuildings];
        readonly Piece[] loftWindows=new Piece[Town.Houses.Length];
        void FurnishLofts()
        {
            foreach(int id in Town.Homes)
            {
                if(id==(int)Place.Mill || id==(int)Place.Weapon)continue;
                var h=Town.Houses[id];
                var part=loftWindows[id]=Add("Attic • "+h.name,Surface.House);
                var g=part.mesh;
                var p=P(h.x,h.wall+h.width*.131f,h.z-h.depth*.5f-.195f);
                g.Box(p,1.347f,1.15f,.236f,Plaster);
                foreach(int side in new[]{-1,1})
                {
                    g.Box(p+X(side*.618f),.107f,1.20f,.32f,Cedar);
                    g.Box(p+P(side*.349f,.635f,0),.88f,.103f,.47f,Oak,0,0,-side*23);
                    g.Box(p+P(side*.349f,.716f,0),.92f,.09f,.52f,h.style==4?Slate:Brick,0,0,-side*23);
                }
                g.Box(p+Y(-.565f),1.57f,.14f,.43f,Cedar);
                Window(g,p+Z(-.132f),h.style,true);
                // Two brass plates beside the shared entrance.
                for(int n=0;n<2;n++)
                    g.Box(P(h.x+.62f,1.15f+n*.176f,h.z-h.depth*.5f-.095f),.209f,.109f,.05f,Gold);
                part.visible=false;
            }
        }
        void BuildExtension()
        {
            for(int i=Town.OriginalBuildings;i<Town.Houses.Length;i++)
            {
                var home=Town.Houses[i];HouseRow(home);Room(home);
                var lot=additions[i-Town.OriginalBuildings]=Add("Garden of "+home.name);
                var m=lot.mesh;
                var gate=P(home.Door);
                m.Box(gate+P(0,-.074f,-.37f),5.18f,.065f,1.13f,0xaf956e);
                float side=home.x<0?1:-1;
                if(i!=Town.OriginalBuildings)
                    m.Box(gate+P(side*2.47f,-.081f,2.47f),.86f,.073f,6.22f,0xae956d);
                for(int j=0;j<17;j++)
                {
                    var p=gate+P(r.Range(-2.4f,2.45f),-.042f,r.Range(-1.1f,.13f));
                    m.Box(p,.19f,.033f,.122f,r.Tone(0xd6b386),r.Range(-24,24));
                }
                for(int k=0;k<5;k++)
                {
                    var p=gate+P(-side*2.24f,.23f,.06f+k);
                    m.Box(p,.114f,.66f,.1f,Cedar);
                    if(k<4)for(int j=0;j<2;j++)m.Box(p+P(0,.045f+j*.181f,.49f),.099f,.078f,1.03f,Oak);
                    if(k%2==0)m.Ball(p+P(side*.185f,.053f,.15f),.25f,.36f,.365f,r.Tone(0x627733,.14f),6,4);
                }
                for(int j=0;j<3;j++)
                {
                    var p=gate+P((j-1)*.414f,-.011f,.07f);
                    m.Box(p,.398f,.095f,.59f,r.Tone(Stone));
                }
            }
        }
    }
}
