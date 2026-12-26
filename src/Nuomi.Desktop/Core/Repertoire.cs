using System;
using System.Collections.Generic;

namespace Nuomi {
    // Shuffle without repeating at the boundary or after restarting.
    internal class Repertoire {
        readonly Random rng;
        readonly Queue<int> bag=new Queue<int>();
        int previous=-1;
        public const int Count=4;
        public Repertoire(Random random){rng=random;}
        public int Last {get{return previous;}}
        public int[] Remaining {get{return bag.ToArray();}}
        public void Restore(int last,int[] queued){
            if(last<0||last>=Count)return;
            previous=last;
            if(queued==null||queued.Length>=Count)return;
            var used=new HashSet<int>{last};
            foreach(int i in queued)if(i<0||i>=Count||!used.Add(i))return;
            foreach(int i in queued)bag.Enqueue(i);
        }
        public int Draw(){
            if(bag.Count==0){
                int[] values={0,1,2,3};
                for(int i=Count-1;i>0;i--){int j=rng.Next(i+1);int tmp=values[i];values[i]=values[j];values[j]=tmp;}
                if(previous==values[0]){values[0]=values[1];values[1]=previous;}
                foreach(var n in values)bag.Enqueue(n);
            }
            return previous=bag.Dequeue();
        }
        static readonly string[][] lines={
            new[]{"面团揉好啦，陪我眯一会儿吧。","我来踩奶，你去看看窗外吧。"},
            new[]{"给你留了一口，一起歇会儿吧。","面包分你一半，换你眨眨眼。"},
            new[]{"叮！你的休息时间送到啦。","可颂送到，让眼睛放个小假吧。"},
            new[]{"刚刚出炉，陪我歇一会儿吧。","趁面包放凉，抬头看看远处吧。"}
        };
        public string Line(int scene){return lines[scene][rng.Next(lines[scene].Length)];}
    }
}
