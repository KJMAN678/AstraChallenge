using System;

namespace Lune
{
    // Names are for readers. Saves, events and family connections always use IDs.
    public sealed partial class World
    {
        static readonly string[] Surnames={"サール","リート","リース","クラウ","ロウ","バルク","エール","ステラ","ランツ","フェル",
            "ロズ","モラン","ノルド","グレン","モーネ","ヴァル","ラード","ビルケ","ブルク","フォル","リンデ","オール",
            "カロン","セルマ","ヴェル","アード","ルフト","シード","リム","レイル","フォレ","マイン","メルツ","ハイム"};
        static readonly string[] Beasts={"琥珀","風花","一角","黒曜","白金","翡翠","瑠璃","朱音","雷光","霧雨","青磁","茜雲","朧月","白銀","深緑","夜明け"};
        static readonly string[] Epithets={"の翼","の尾","の瞳","の風","の爪","のたてがみ","の牙","の影","の声","の鈴","の霧","の歌","の灯","の冠","の角","の星","の鱗","の羽","の雫"};
        bool NameInUse(string name)
        {
            foreach(var p in active)if(p.Alive && p.name==name)return true;
            return false;
        }
        string HouseholdName(int id,Person parent=null)
        {
            int lineage=parent?.family??id;
            string house=Surnames[(13*Region+7*lineage+lineage%3)%Surnames.Length];
            if(parent!=null)
            {
                int sep=parent.name.IndexOf('・');
                string family=sep<0?"":parent.name.Substring(sep+1);
                if(Array.IndexOf(Surnames,family)>=0)house=family;
            }
            for(int j=0;j<GivenNames.Length;j++)
            {
                string name=GivenNames[(id+13*Region+j)%GivenNames.Length]+"・"+house;
                if(!NameInUse(name))return name;
            }
            return GivenNames[id%GivenNames.Length]+"・"+house;
        }
        string YoungBeast(int order,int group)
        {
            for(int j=0;j<Beasts.Length;j++)
            {
                int index=order+23*group+j;
                string name=Beasts[index%Beasts.Length]+Epithets[(index*7+group)%Epithets.Length];
                if(!NameInUse(name))return name;
            }
            return Beasts[order%Beasts.Length];
        }
    }
}
