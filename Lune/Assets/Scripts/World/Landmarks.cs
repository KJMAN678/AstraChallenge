namespace Lune
{
    public enum Landmark { Belfry, Windmill, Grove, Beacon, Rotunda, Clock }
    public sealed partial class World
    {
        public static Landmark Signature(int region)=>region switch
        {
            1 or 6 or 10=>Landmark.Windmill,
            2 or 9 or 14=>Landmark.Grove,
            3 or 7 or 12 or 13=>Landmark.Beacon,
            4 or 15=>Landmark.Rotunda,
            5 or 8 or 11=>Landmark.Clock,
            _=>Landmark.Belfry
        };
        public string SquareName=>Signature(Region) switch{
            Landmark.Windmill=>"風車広場",Landmark.Grove=>"大樹の広場",
            Landmark.Beacon=>"灯台広場",Landmark.Rotunda=>"祈りの広場",Landmark.Clock=>"時計広場",
            _=>"鐘の広場"};
        public string BuildingName(int index)
        {
            if(index==(int)Place.Weapon && (Region>0 || Data.shop.owner!=1))
                return Data.shop.owner<0?"空き店舗":PersonAt(Data.shop.owner).name+"の武具店";
            if(index==(int)Place.Castle && Region>0)return "領主の館";
            if(index==(int)Place.Tower && Region>0)return Signature(Region) switch{
                Landmark.Windmill=>"粉挽きの風車",Landmark.Grove=>"祈願の大樹",Landmark.Beacon=>"水先の灯台",
                Landmark.Rotunda=>"泉の礼拝堂",_=>"町の大時計"};
            return Town.Houses[index].name;
        }
        public string LocalArea(Spot where)
        {
            if(Region==0 || MoonHalls.Inside(where))return Town.Region(where);
            if(where.x>41)return "東の関所";
            if(where.x< -16 && where.z>1)return "領主の館";
            string name=Town.Region(where);
            return name=="鐘の広場"?SquareName:name;
        }
    }
}
