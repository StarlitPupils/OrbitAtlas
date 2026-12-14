using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Orbit {
// All inputs are local to one library. Keep the prerequisite gate outside the
// editable weight vector so a personal preference cannot bypass a missing skill.
public sealed class StudyRhythm {
    public static readonly ReadOnlyCollection<string> Labels=Array.AsReadOnly(new[]{
        "先修就绪度","难度适配","学习延续性","已学关联度","路径紧凑度","辅助知识","后续解锁"});
    public readonly ReadOnlyCollection<int> Defaults,Weights;
    public readonly string Name,Advice;
    public readonly int HalfLife,BaseHalfLife,ActiveDays;
    public readonly double MedianInterval;
    public readonly double Weakest,Recent,Step;
    public readonly bool BalanceTools,Personal;
    public string Title {get{return Name+(Personal?" · 自定权重":" · 默认权重");}}
    public string Timing {get{
        string source=ActiveDays<5?"本学科已有 "+ActiveDays+" 个学习日，满 5 个学习日后按实际间隔调整。":
            "最近 "+ActiveDays+" 个学习日的间隔中位数为 "+MedianInterval.ToString("0.#")+" 天。";
        return source+"近期记录半衰期 "+HalfLife+" 天，最弱直接先修占就绪度的 "+Percent(Weakest)+"。";
    }}
    public static string Percent(double value){return Math.Round(value*100).ToString("0")+"%";}
    public static bool Valid(IList<int> values){
        return values!=null&&values.Count==Labels.Count&&values.All(v=>v>=0&&v<=100)&&values.Sum()==100;
    }
    public StudyRhythm(Library data){
        int[] weights;
        if(data.Custom){
            Name="通用学习";Advice="均衡考虑先修、难度、近期学习和后续方向。";
            weights=new[]{26,16,14,14,12,8,10};BaseHalfLife=30;Weakest=.30;Recent=.20;Step=.50;
        }else if(data.IsMath){
            Name="数学";Advice="优先补齐证明所需的薄弱环节，沿较短的先修链逐步提高难度。";
            weights=new[]{34,17,10,9,17,7,6};BaseHalfLife=42;Weakest=.45;Recent=.15;Step=.30;
        }else if(data.IsPhysics){
            Name="物理学";Advice="兼顾推导、实验和计算所需的基础，检查相邻方法中较薄弱的一项。";
            weights=new[]{27,14,14,11,10,16,8};BaseHalfLife=28;Weakest=.35;Recent=.25;Step=.45;BalanceTools=true;
        }else{
            Name="计算机科学与人工智能";Advice="优先延续近期项目和练习，兼顾能解锁多个后续方向的基础。";
            weights=new[]{22,13,20,12,10,8,15};BaseHalfLife=14;Weakest=.25;Recent=.30;Step=.60;
        }
        // Several page edits or tests on one day count as a single study day.
        // Use direct activity only, so a shared course cannot set another subject's pace.
        var today=DateTime.Today;
        var days=data.Entries.Where(e=>!e.IsReadingPlan).SelectMany(e=>e.History).Where(h=>h.Utc!=default(DateTime)&&h.State!=0&&(h.Page>0||h.State==2||h.ReadCount>0))
            .Select(h=>h.Utc.ToLocalTime().Date).Concat(data.Practices.Where(p=>p.Valid).Select(p=>p.Day))
            .Where(day=>day<=today).Distinct().OrderByDescending(day=>day).Take(13).ToList();
        ActiveDays=days.Count;
        HalfLife=BaseHalfLife;
        if(ActiveDays>=5){
            var gaps=days.Zip(days.Skip(1),(a,b)=>(a-b).TotalDays).OrderBy(v=>v).ToArray();
            MedianInterval=.5*(gaps[(gaps.Length-1)/2]+gaps[gaps.Length/2]);
            double factor=Math.Max(.75,Math.Min(1.5,Math.Sqrt(MedianInterval/3)));
            HalfLife=(int)Math.Round(BaseHalfLife*factor,MidpointRounding.AwayFromZero);
        }
        Defaults=Array.AsReadOnly(weights);
        Personal=Valid(data.RecommendationWeights)&&!weights.SequenceEqual(data.RecommendationWeights);
        Weights=Personal?Array.AsReadOnly(data.RecommendationWeights.ToArray()):Defaults;
    }
}
}
